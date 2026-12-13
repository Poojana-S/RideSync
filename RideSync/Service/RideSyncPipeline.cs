using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;

namespace RideSync.Service
{
    public class RideSyncPipeline : IDisposable
    {
        private const double SearchRadiusKm = 10.0;
        private static readonly TimeSpan StaleSweepInterval = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan StaleDriverThreshold = TimeSpan.FromSeconds(60);

        private readonly List<Zone> _zones;
        private readonly ConcurrentDictionary<int, Driver> _drivers = new ConcurrentDictionary<int, Driver>();
        private readonly ConcurrentDictionary<int, LocationPing> _latestPings = new ConcurrentDictionary<int, LocationPing>();
        private readonly ConcurrentDictionary<int, ConcurrentDictionary<int, byte>> _zoneAvailableDrivers = new ConcurrentDictionary<int, ConcurrentDictionary<int, byte>>();
        private readonly ConcurrentDictionary<int, int> _driverZoneMap = new ConcurrentDictionary<int, int>();
        private readonly ConcurrentDictionary<int, Trip> _trips = new ConcurrentDictionary<int, Trip>();
        private readonly ConcurrentDictionary<int, (decimal Latitude, decimal Longitude)> _tripPickupLocations = new ConcurrentDictionary<int, (decimal Latitude, decimal Longitude)>();
        private readonly ConcurrentDictionary<int, long> _tripStartTicks = new ConcurrentDictionary<int, long>();
        private readonly List<Trip> _recentTrips = new List<Trip>();
        private readonly object _recentTripsLock = new object();
        private readonly object _matchLock = new object();
        private readonly object _metricsLock = new object();

        private readonly Channel<LocationPing> _pingChannel;
        private readonly List<LocationPingProducer> _producers = new List<LocationPingProducer>();
        private readonly List<Task> _backgroundTasks = new List<Task>();
        private readonly RideSyncDaoImpl? _dao;
        private readonly bool _persistBatchesToDb;

        private CancellationTokenSource? _cts;
        private int _nextTripId = 1000;
        private long _matchesCompleted;
        private double _totalMatchLatencyMs;
        private double _lastMatchLatencyMs;
        private int _notificationCount;
        private bool _started;

        public RideSyncPipeline(
            List<Zone>? zones = null,
            RideSyncDaoImpl? dao = null,
            bool persistBatchesToDb = false,
            int channelCapacity = 4096)
        {
            _zones = zones ?? CreateDefaultZones();
            foreach (Zone zone in _zones)
            {
                _zoneAvailableDrivers.TryAdd(zone.ZoneId, new ConcurrentDictionary<int, byte>());
            }

            _dao = dao;
            _persistBatchesToDb = persistBatchesToDb;
            _pingChannel = Channel.CreateBounded<LocationPing>(new BoundedChannelOptions(channelCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            });
        }

        public IReadOnlyList<Zone> Zones => _zones;

        public long MatchesCompleted
        {
            get
            {
                lock (_metricsLock)
                {
                    return _matchesCompleted;
                }
            }
        }

        public double AverageMatchLatencyMs
        {
            get
            {
                lock (_metricsLock)
                {
                    return _matchesCompleted == 0 ? 0.0 : _totalMatchLatencyMs / _matchesCompleted;
                }
            }
        }

        public double LastMatchLatencyMs
        {
            get
            {
                lock (_metricsLock)
                {
                    return _lastMatchLatencyMs;
                }
            }
        }

        public int NotificationCount
        {
            get
            {
                lock (_metricsLock)
                {
                    return _notificationCount;
                }
            }
        }

        public void InitializeSimulatedDrivers(int driverCount)
        {
            if (driverCount < 0)
            {
                throw new ArgumentException("Driver count cannot be negative.", nameof(driverCount));
            }

            _producers.Clear();

            for (int i = 1; i <= driverCount; i++)
            {
                Zone zone = _zones[(i - 1) % _zones.Count];
                decimal lat = Math.Round(zone.MinLatitude + (decimal)Random.Shared.NextDouble() * (zone.MaxLatitude - zone.MinLatitude), 6);
                decimal lng = Math.Round(zone.MinLongitude + (decimal)Random.Shared.NextDouble() * (zone.MaxLongitude - zone.MinLongitude), 6);

                Driver driver = new Driver(i, $"Driver{i}", "Sim", ((i - 1) % 10) + 1, "Online");
                _drivers[i] = driver;

                LocationPing ping = new LocationPing(0, i, lat, lng, DateTime.UtcNow);
                UpdateLiveDriverLocation(ping);

                _producers.Add(new LocationPingProducer(
                    i,
                    lat,
                    lng,
                    zone.MinLatitude,
                    zone.MaxLatitude,
                    zone.MinLongitude,
                    zone.MaxLongitude));
            }
        }

        public void Start(int simulatedDriverCount = 500, int workerCount = 4, bool simulateTripTraffic = true)
        {
            if (_started)
            {
                return;
            }

            if (_drivers.IsEmpty && simulatedDriverCount > 0)
            {
                InitializeSimulatedDrivers(simulatedDriverCount);
            }

            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _started = true;

            for (int w = 0; w < workerCount; w++)
            {
                _backgroundTasks.Add(Task.Run(() => ConsumeLocationPingsAsync(token), token));
            }

            foreach (LocationPingProducer producer in _producers)
            {
                _backgroundTasks.Add(Task.Run(() => producer.StartAsync(_pingChannel.Writer, token), token));
            }

            _backgroundTasks.Add(Task.Run(() => RunStaleDriverSweepLoopAsync(token), token));

            if (simulateTripTraffic)
            {
                _backgroundTasks.Add(Task.Run(() => RunSimulatedRideTrafficLoopAsync(token), token));
            }
        }

        public async Task StopAsync()
        {
            if (!_started || _cts == null)
            {
                return;
            }

            _started = false;
            _cts.Cancel();
            _pingChannel.Writer.TryComplete();

            try
            {
                await Task.WhenAll(_backgroundTasks);
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown
            }
            finally
            {
                _backgroundTasks.Clear();
            }
        }

        public int RequestRide(int riderId, decimal lat, decimal lng)
        {
            if (riderId <= 0)
            {
                throw new ArgumentException("Rider ID must be positive.", nameof(riderId));
            }
            if (lat < -90m || lat > 90m)
            {
                throw new ArgumentException("Latitude must be between -90 and 90.", nameof(lat));
            }
            if (lng < -180m || lng > 180m)
            {
                throw new ArgumentException("Longitude must be between -180 and 180.", nameof(lng));
            }

            int tripId = Interlocked.Increment(ref _nextTripId);
            Trip trip = new Trip
            {
                TripId = tripId,
                RiderId = riderId,
                DriverId = null,
                RequestedAt = DateTime.UtcNow,
                MatchedAt = null,
                Status = "Requested",
                Fare = null
            };

            _trips[tripId] = trip;
            _tripPickupLocations[tripId] = (lat, lng);
            _tripStartTicks[tripId] = Stopwatch.GetTimestamp();

            lock (_recentTripsLock)
            {
                _recentTrips.Add(trip);
                if (_recentTrips.Count > 50)
                {
                    _recentTrips.RemoveAt(0);
                }
            }

            return tripId;
        }

        public int MatchDriver(int tripId)
        {
            if (!_trips.TryGetValue(tripId, out Trip? trip))
            {
                throw new InvalidOperationException($"Trip {tripId} not found.");
            }

            if (!_tripPickupLocations.TryGetValue(tripId, out (decimal Latitude, decimal Longitude) pickup))
            {
                throw new InvalidOperationException("Pickup location is not available.");
            }

            decimal pickupLat = pickup.Latitude;
            decimal pickupLng = pickup.Longitude;
            Zone? pickupZone = FindZone(pickupLat, pickupLng);

            lock (_matchLock)
            {
                if (trip.Status != "Requested")
                {
                    throw new InvalidOperationException($"Trip {tripId} is not in Requested status.");
                }

                int? bestDriverId = FindNearestAvailableDriverInLock(pickupZone, pickupLat, pickupLng);
                if (!bestDriverId.HasValue)
                {
                    throw new NoDriversAvailableException("No available driver within the configured search radius.");
                }

                int chosenDriverId = bestDriverId.Value;
                Driver driver = _drivers[chosenDriverId];
                driver.Status = "OnTrip";
                RemoveDriverFromZonePartition(chosenDriverId);

                trip.DriverId = chosenDriverId;
                trip.MatchedAt = DateTime.UtcNow;
                trip.Status = "Matched";

                return chosenDriverId;
            }
        }

        public async Task ConfirmMatchAsync(int tripId, int driverId)
        {
            if (!_trips.TryGetValue(tripId, out Trip? trip))
            {
                throw new InvalidOperationException($"Trip {tripId} not found.");
            }

            lock (_matchLock)
            {
                if (trip.Status != "Matched" || trip.DriverId != driverId)
                {
                    throw new InvalidOperationException("Trip is not matched to the specified driver.");
                }

                trip.Status = "Confirmed";
            }

            if (_tripStartTicks.TryRemove(tripId, out long startTicks))
            {
                double elapsedMs = Stopwatch.GetElapsedTime(startTicks).TotalMilliseconds;
                lock (_metricsLock)
                {
                    _matchesCompleted++;
                    _totalMatchLatencyMs += elapsedMs;
                    _lastMatchLatencyMs = elapsedMs;
                }
            }
            else
            {
                lock (_metricsLock)
                {
                    _matchesCompleted++;
                }
            }

            await FanOutMatchNotificationsAsync(tripId, trip.RiderId, driverId);
            lock (_metricsLock)
            {
                _notificationCount += 2;
            }
        }

        public async Task<int> RequestAndConfirmRideAsync(int riderId, decimal lat, decimal lng)
        {
            int tripId = RequestRide(riderId, lat, lng);
            int driverId = MatchDriver(tripId);
            await ConfirmMatchAsync(tripId, driverId);
            return driverId;
        }

        public async Task<int> ReassignTripAsync(int tripId, int? preferredDriverId = null)
        {
            if (!_trips.TryGetValue(tripId, out Trip? trip))
            {
                throw new InvalidOperationException($"Trip {tripId} not found.");
            }

            if (!_tripPickupLocations.TryGetValue(tripId, out (decimal Latitude, decimal Longitude) pickup))
            {
                throw new InvalidOperationException("Pickup location is not available for trip reassignment.");
            }

            int newDriverId;
            lock (_matchLock)
            {
                if (trip.Status != "Requested" && trip.Status != "Matched" && trip.Status != "Confirmed")
                {
                    throw new InvalidOperationException($"Trip {tripId} cannot be reassigned in status {trip.Status}.");
                }

                int? previousDriverId = trip.DriverId;

                if (preferredDriverId.HasValue)
                {
                    if (!_drivers.TryGetValue(preferredDriverId.Value, out Driver? candidate))
                    {
                        throw new DriverNotFoundException($"Driver {preferredDriverId.Value} not found.");
                    }
                    if (!string.Equals(candidate.Status, "Online", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new NoDriversAvailableException($"Driver {preferredDriverId.Value} is not available (Status: {candidate.Status}).");
                    }
                    newDriverId = candidate.DriverId;
                }
                else
                {
                    Zone? zone = FindZone(pickup.Latitude, pickup.Longitude);
                    int? nearest = FindNearestAvailableDriverInLock(zone, pickup.Latitude, pickup.Longitude, excludedDriverId: previousDriverId);
                    if (!nearest.HasValue)
                    {
                        throw new NoDriversAvailableException("No available driver within the configured search radius for reassignment.");
                    }
                    newDriverId = nearest.Value;
                }

                if (previousDriverId.HasValue && previousDriverId.Value != newDriverId &&
                    _drivers.TryGetValue(previousDriverId.Value, out Driver? oldDriver))
                {
                    oldDriver.Status = "Online";
                    if (_latestPings.TryGetValue(oldDriver.DriverId, out LocationPing? oldPing))
                    {
                        AssignDriverToZonePartition(oldDriver.DriverId, oldPing.Latitude, oldPing.Longitude);
                    }
                }

                Driver newDriver = _drivers[newDriverId];
                newDriver.Status = "OnTrip";
                RemoveDriverFromZonePartition(newDriverId);

                trip.DriverId = newDriverId;
                trip.MatchedAt = DateTime.UtcNow;
                trip.Status = "Matched";
            }

            await ConfirmMatchAsync(tripId, newDriverId);
            return newDriverId;
        }

        public static Task FanOutMatchNotificationsAsync(int tripId, int riderId, int driverId)
        {
            Task notifyRider = NotifyRiderAppAsync(tripId, riderId, driverId);
            Task notifyDriver = NotifyDriverAppAsync(tripId, driverId, riderId);
            return Task.WhenAll(notifyRider, notifyDriver);
        }

        public async Task<Dictionary<int, int>> ComputeZoneSupplyAsync()
        {
            Task<(int ZoneId, int Count)>[] tasks = _zones.Select(zone => Task.Run(() =>
            {
                int count = 0;
                if (_zoneAvailableDrivers.TryGetValue(zone.ZoneId, out ConcurrentDictionary<int, byte>? driverSet))
                {
                    foreach (int driverId in driverSet.Keys)
                    {
                        if (_drivers.TryGetValue(driverId, out Driver? driver) &&
                            string.Equals(driver.Status, "Online", StringComparison.OrdinalIgnoreCase))
                        {
                            count++;
                        }
                    }
                }
                return (zone.ZoneId, count);
            })).ToArray();

            (int ZoneId, int Count)[] results = await Task.WhenAll(tasks);
            return results.ToDictionary(item => item.ZoneId, item => item.Count);
        }

        public async Task<Dictionary<int, int>> ComputePendingRequestsByZoneAsync()
        {
            List<(Trip Trip, (decimal Latitude, decimal Longitude) Pickup)> pendingTrips = _trips.Values
                .Where(t => t.Status == "Requested")
                .Select(t => (Trip: t, HasPickup: _tripPickupLocations.TryGetValue(t.TripId, out var p), Pickup: p))
                .Where(x => x.HasPickup)
                .Select(x => (x.Trip, x.Pickup))
                .ToList();

            Task<(int ZoneId, int Count)>[] tasks = _zones.Select(zone => Task.Run(() =>
            {
                int count = 0;
                foreach (var item in pendingTrips)
                {
                    if (zone.ContainsLocation(item.Pickup.Latitude, item.Pickup.Longitude))
                    {
                        count++;
                    }
                }
                return (zone.ZoneId, count);
            })).ToArray();

            (int ZoneId, int Count)[] results = await Task.WhenAll(tasks);
            return results.ToDictionary(item => item.ZoneId, item => item.Count);
        }

        public List<Trip> GetRecentTrips(int count = 5)
        {
            lock (_recentTripsLock)
            {
                return _recentTrips
                    .OrderByDescending(t => t.RequestedAt)
                    .Take(count)
                    .ToList();
            }
        }

        public void UpdateDriverPingAndStatus(int driverId, decimal latitude, decimal longitude, DateTime? recordedAt = null, string? status = null)
        {
            if (!_drivers.TryGetValue(driverId, out Driver? driver))
            {
                driver = new Driver(driverId, $"Driver{driverId}", "Sim", 1, status ?? "Online");
                _drivers[driverId] = driver;
            }
            else if (!string.IsNullOrWhiteSpace(status))
            {
                driver.Status = status;
            }

            LocationPing ping = new LocationPing(0, driverId, latitude, longitude, recordedAt ?? DateTime.UtcNow);
            UpdateLiveDriverLocation(ping);
        }

        public int SweepStaleDrivers(DateTime? referenceUtc = null)
        {
            DateTime now = referenceUtc ?? DateTime.UtcNow;
            int markedOffline = 0;

            lock (_matchLock)
            {
                foreach (Driver driver in _drivers.Values)
                {
                    if (!string.Equals(driver.Status, "Online", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!_latestPings.TryGetValue(driver.DriverId, out LocationPing? ping) ||
                        now - ping.RecordedAt >= StaleDriverThreshold)
                    {
                        driver.Status = "Offline";
                        RemoveDriverFromZonePartition(driver.DriverId);
                        markedOffline++;
                    }
                }
            }

            return markedOffline;
        }

        private async Task ConsumeLocationPingsAsync(CancellationToken cancellationToken)
        {
            List<LocationPing> flushBuffer = new List<LocationPing>(64);

            try
            {
                while (await _pingChannel.Reader.WaitToReadAsync(cancellationToken))
                {
                    while (_pingChannel.Reader.TryRead(out LocationPing? ping))
                    {
                        UpdateLiveDriverLocation(ping);
                        flushBuffer.Add(ping);

                        if (flushBuffer.Count >= 50)
                        {
                            FlushBufferToDatabase(flushBuffer);
                            flushBuffer.Clear();
                        }
                    }

                    if (flushBuffer.Count > 0)
                    {
                        FlushBufferToDatabase(flushBuffer);
                        flushBuffer.Clear();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                if (flushBuffer.Count > 0)
                {
                    FlushBufferToDatabase(flushBuffer);
                    flushBuffer.Clear();
                }
            }
        }

        private void FlushBufferToDatabase(List<LocationPing> buffer)
        {
            if (!_persistBatchesToDb || _dao == null || buffer.Count == 0)
            {
                return;
            }

            try
            {
                _dao.RecordLocationPingsBatch(buffer);
            }
            catch
            {
                // Keep pipeline resilient if DB is unavailable during simulation
            }
        }

        private async Task RunStaleDriverSweepLoopAsync(CancellationToken cancellationToken)
        {
            using PeriodicTimer timer = new PeriodicTimer(StaleSweepInterval);
            try
            {
                while (await timer.WaitForNextTickAsync(cancellationToken))
                {
                    SweepStaleDrivers();
                }
            }
            catch (OperationCanceledException)
            {
                // Graceful shutdown
            }
        }

        private async Task RunSimulatedRideTrafficLoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(300, cancellationToken);

                while (!cancellationToken.IsCancellationRequested)
                {
                    Zone zone = _zones[Random.Shared.Next(_zones.Count)];
                    decimal lat = Math.Round(zone.MinLatitude + (decimal)Random.Shared.NextDouble() * (zone.MaxLatitude - zone.MinLatitude), 6);
                    decimal lng = Math.Round(zone.MinLongitude + (decimal)Random.Shared.NextDouble() * (zone.MaxLongitude - zone.MinLongitude), 6);
                    int riderId = Random.Shared.Next(1, 11);

                    try
                    {
                        int tripId = RequestRide(riderId, lat, lng);
                        int driverId = MatchDriver(tripId);
                        await ConfirmMatchAsync(tripId, driverId);
                    }
                    catch (NoDriversAvailableException)
                    {
                        // Leave trip in Requested status so pending requests appear on dashboard
                    }

                    await Task.Delay(2500, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Graceful shutdown
            }
        }

        private void UpdateLiveDriverLocation(LocationPing ping)
        {
            _latestPings[ping.DriverId] = ping;

            if (_drivers.TryGetValue(ping.DriverId, out Driver? driver) &&
                string.Equals(driver.Status, "Online", StringComparison.OrdinalIgnoreCase))
            {
                AssignDriverToZonePartition(ping.DriverId, ping.Latitude, ping.Longitude);
            }
            else
            {
                RemoveDriverFromZonePartition(ping.DriverId);
            }
        }

        private void AssignDriverToZonePartition(int driverId, decimal latitude, decimal longitude)
        {
            Zone? targetZone = FindZone(latitude, longitude);
            int? newZoneId = targetZone?.ZoneId;

            if (_driverZoneMap.TryGetValue(driverId, out int oldZoneId))
            {
                if (newZoneId.HasValue && oldZoneId == newZoneId.Value)
                {
                    if (_zoneAvailableDrivers.TryGetValue(oldZoneId, out ConcurrentDictionary<int, byte>? existing))
                    {
                        existing.TryAdd(driverId, 0);
                    }
                    return;
                }

                if (_zoneAvailableDrivers.TryGetValue(oldZoneId, out ConcurrentDictionary<int, byte>? oldSet))
                {
                    oldSet.TryRemove(driverId, out _);
                }
                _driverZoneMap.TryRemove(driverId, out _);
            }

            if (newZoneId.HasValue &&
                _zoneAvailableDrivers.TryGetValue(newZoneId.Value, out ConcurrentDictionary<int, byte>? newSet))
            {
                newSet.TryAdd(driverId, 0);
                _driverZoneMap[driverId] = newZoneId.Value;
            }
        }

        private void RemoveDriverFromZonePartition(int driverId)
        {
            if (_driverZoneMap.TryRemove(driverId, out int zoneId) &&
                _zoneAvailableDrivers.TryGetValue(zoneId, out ConcurrentDictionary<int, byte>? driverSet))
            {
                driverSet.TryRemove(driverId, out _);
            }
        }

        private int? FindNearestAvailableDriverInLock(
            Zone? preferredZone,
            decimal pickupLat,
            decimal pickupLng,
            int? excludedDriverId = null)
        {
            int? bestDriverId = null;
            double bestDistanceKm = double.MaxValue;

            if (preferredZone != null &&
                _zoneAvailableDrivers.TryGetValue(preferredZone.ZoneId, out ConcurrentDictionary<int, byte>? zoneDrivers))
            {
                EvaluateCandidatePool(zoneDrivers.Keys, pickupLat, pickupLng, excludedDriverId, ref bestDriverId, ref bestDistanceKm);
            }

            if (!bestDriverId.HasValue)
            {
                foreach (Zone zone in _zones)
                {
                    if (preferredZone != null && zone.ZoneId == preferredZone.ZoneId)
                    {
                        continue;
                    }
                    if (_zoneAvailableDrivers.TryGetValue(zone.ZoneId, out ConcurrentDictionary<int, byte>? otherDrivers))
                    {
                        EvaluateCandidatePool(otherDrivers.Keys, pickupLat, pickupLng, excludedDriverId, ref bestDriverId, ref bestDistanceKm);
                    }
                }
            }

            return bestDriverId;
        }

        private void EvaluateCandidatePool(
            IEnumerable<int> candidateIds,
            decimal pickupLat,
            decimal pickupLng,
            int? excludedDriverId,
            ref int? bestDriverId,
            ref double bestDistanceKm)
        {
            foreach (int driverId in candidateIds)
            {
                if (excludedDriverId.HasValue && driverId == excludedDriverId.Value)
                {
                    continue;
                }

                if (!_drivers.TryGetValue(driverId, out Driver? driver) ||
                    !string.Equals(driver.Status, "Online", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!_latestPings.TryGetValue(driverId, out LocationPing? ping))
                {
                    continue;
                }

                double distanceKm = CalculateDistanceKm(pickupLat, pickupLng, ping.Latitude, ping.Longitude);
                if (distanceKm <= SearchRadiusKm && distanceKm < bestDistanceKm)
                {
                    bestDistanceKm = distanceKm;
                    bestDriverId = driverId;
                }
            }
        }

        private Zone? FindZone(decimal latitude, decimal longitude)
        {
            foreach (Zone zone in _zones)
            {
                if (zone.ContainsLocation(latitude, longitude))
                {
                    return zone;
                }
            }
            return null;
        }

        private static double CalculateDistanceKm(decimal lat1, decimal lng1, decimal lat2, decimal lng2)
        {
            const double EarthRadiusKm = 6371.0;
            double dLat = DegreesToRadians((double)(lat2 - lat1));
            double dLng = DegreesToRadians((double)(lng2 - lng1));

            double a =
                Math.Pow(Math.Sin(dLat / 2.0), 2) +
                Math.Cos(DegreesToRadians((double)lat1)) *
                Math.Cos(DegreesToRadians((double)lat2)) *
                Math.Pow(Math.Sin(dLng / 2.0), 2);

            double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(Math.Max(0.0, 1.0 - a)));
            return EarthRadiusKm * c;
        }

        private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;

        private static Task NotifyRiderAppAsync(int tripId, int riderId, int driverId)
        {
            return Task.CompletedTask;
        }

        private static Task NotifyDriverAppAsync(int tripId, int driverId, int riderId)
        {
            return Task.CompletedTask;
        }

        private static List<Zone> CreateDefaultZones()
        {
            return new List<Zone>
            {
                new Zone(1, "Central-SouthWest", 10.95m, 11.05m, 75.95m, 76.05m),
                new Zone(2, "Central-SouthEast", 10.95m, 11.05m, 76.05m, 76.20m),
                new Zone(3, "North-West", 11.05m, 11.20m, 75.95m, 76.05m),
                new Zone(4, "North-East", 11.05m, 11.20m, 76.05m, 76.20m)
            };
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _pingChannel.Writer.TryComplete();
            _cts?.Dispose();
        }
    }
}
