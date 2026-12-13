using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;

namespace RideSync.Tests
{
    public class MockRideSyncDao : IRideSyncDao
    {
        private int _nextTripId = 1;
        public Dictionary<int, Driver> Drivers { get; } = new Dictionary<int, Driver>();
        public Dictionary<int, Trip> Trips { get; } = new Dictionary<int, Trip>();
        public Dictionary<int, (decimal Latitude, decimal Longitude)> TripLocations { get; } =
            new Dictionary<int, (decimal Latitude, decimal Longitude)>();
        public List<string> CallLog { get; } = new List<string>();
        public string? LastCancelReason { get; private set; }

        public void RegisterDriver(Driver driver)
        {
            CallLog.Add(nameof(RegisterDriver));
            int newId = driver.DriverId > 0 ? driver.DriverId : Drivers.Count + 1;
            Driver stored = new Driver(newId, driver.FirstName, driver.LastName, driver.VehicleId, driver.Status);
            Drivers[newId] = stored;
        }

        public void UpdateDriverStatus(int driverId, string status)
        {
            CallLog.Add(nameof(UpdateDriverStatus));
            if (!Drivers.TryGetValue(driverId, out Driver? driver))
            {
                throw new DriverNotFoundException($"Driver {driverId} not found.");
            }
            driver.Status = status;
        }

        public int RequestRide(int riderId, decimal lat, decimal lng)
        {
            CallLog.Add(nameof(RequestRide));
            int tripId = _nextTripId++;
            Trips[tripId] = new Trip
            {
                TripId = tripId,
                RiderId = riderId,
                DriverId = null,
                RequestedAt = DateTime.UtcNow,
                Status = "Requested"
            };
            TripLocations[tripId] = (lat, lng);
            return tripId;
        }

        public int MatchDriver(int tripId)
        {
            CallLog.Add(nameof(MatchDriver));
            if (!Trips.TryGetValue(tripId, out Trip? trip) || trip.Status != "Requested")
            {
                throw new InvalidOperationException("Trip not found or not in Requested status.");
            }

            Driver? available = Drivers.Values.FirstOrDefault(d => d.Status == "Online");
            if (available == null)
            {
                throw new NoDriversAvailableException("No available driver found within the configured search radius.");
            }

            available.Status = "OnTrip";
            trip.DriverId = available.DriverId;
            trip.MatchedAt = DateTime.UtcNow;
            trip.Status = "Matched";
            return available.DriverId;
        }

        public void ConfirmMatch(int tripId, int driverId)
        {
            CallLog.Add(nameof(ConfirmMatch));
            if (!Trips.TryGetValue(tripId, out Trip? trip) || trip.DriverId != driverId || trip.Status != "Matched")
            {
                throw new InvalidOperationException("Trip not found, driver mismatch, or trip is not in Matched status.");
            }
            trip.Status = "Confirmed";
        }

        public void StartTrip(int tripId)
        {
            CallLog.Add(nameof(StartTrip));
            if (!Trips.TryGetValue(tripId, out Trip? trip) || trip.Status != "Confirmed" || !trip.DriverId.HasValue)
            {
                throw new InvalidOperationException("Trip cannot be started.");
            }
            trip.Status = "InProgress";
        }

        public void CompleteTrip(int tripId, decimal fare)
        {
            CallLog.Add(nameof(CompleteTrip));
            if (!Trips.TryGetValue(tripId, out Trip? trip) || trip.Status != "InProgress" || !trip.DriverId.HasValue)
            {
                throw new InvalidOperationException("Trip cannot be completed.");
            }
            trip.Status = "Completed";
            trip.Fare = fare;
            if (Drivers.TryGetValue(trip.DriverId.Value, out Driver? driver))
            {
                driver.Status = "Online";
            }
        }

        public void CancelTrip(int tripId, string reason)
        {
            CallLog.Add(nameof(CancelTrip));
            if (!Trips.TryGetValue(tripId, out Trip? trip) ||
                (trip.Status != "Requested" && trip.Status != "Matched" && trip.Status != "Confirmed"))
            {
                throw new InvalidOperationException("Trip not found or trip cannot be cancelled.");
            }

            LastCancelReason = reason;
            trip.Status = "Cancelled";

            if (trip.DriverId.HasValue && Drivers.TryGetValue(trip.DriverId.Value, out Driver? driver))
            {
                driver.Status = "Online";
            }
        }
    }
}
