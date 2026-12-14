using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;

namespace RideSync.Tests
{
    public class MockRideSyncDao : IRideSyncDao
    {
        private int _nextTripId = 1;
        public Dictionary<int, Rider> Riders { get; } = new Dictionary<int, Rider>();
        public Dictionary<int, Driver> Drivers { get; } = new Dictionary<int, Driver>();
        public Dictionary<int, Vehicle> Vehicles { get; } = new Dictionary<int, Vehicle>();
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

        public void MatchDriver(int tripId, int driverId)
        {
            CallLog.Add(nameof(MatchDriver));
            if (!Trips.TryGetValue(tripId, out Trip? trip) || trip.Status != "Requested")
            {
                throw new InvalidOperationException("Trip not found or not in Requested status.");
            }

            if (!Drivers.TryGetValue(driverId, out Driver? driver) || driver.Status != "Online")
            {
                throw new NoDriversAvailableException($"Driver {driverId} is not available within the configured search radius.");
            }

            driver.Status = "OnTrip";
            trip.DriverId = driver.DriverId;
            trip.MatchedAt = DateTime.UtcNow;
            trip.Status = "Matched";
        }

        public List<Driver> GetAvailableDriversInRegion(decimal lat, decimal lng)
        {
            CallLog.Add(nameof(GetAvailableDriversInRegion));
            return Drivers.Values
                .Where(d => d.Status == "Online")
                .OrderBy(d => d.DriverId)
                .ToList();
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

        public List<Rider> GetAllRiders()
        {
            CallLog.Add(nameof(GetAllRiders));
            return Riders.Values.OrderBy(r => r.RiderId).ToList();
        }

        public List<Driver> GetAllDrivers()
        {
            CallLog.Add(nameof(GetAllDrivers));
            return Drivers.Values.OrderBy(d => d.DriverId).ToList();
        }

        public Driver GetDriverById(int driverId)
        {
            CallLog.Add(nameof(GetDriverById));
            if (!Drivers.TryGetValue(driverId, out Driver? driver))
            {
                throw new DriverNotFoundException($"Driver {driverId} not found.");
            }
            return driver;
        }

        public List<Trip> GetAllTrips()
        {
            CallLog.Add(nameof(GetAllTrips));
            return Trips.Values.OrderBy(t => t.TripId).ToList();
        }

        public int CreateRider(Rider rider)
        {
            CallLog.Add(nameof(CreateRider));
            int newId = rider.RiderId > 0 ? rider.RiderId : (Riders.Count == 0 ? 1 : Riders.Keys.Max() + 1);
            Riders[newId] = new Rider(newId, rider.FirstName, rider.LastName, rider.Phone);
            return newId;
        }

        public Rider GetRiderById(int riderId)
        {
            CallLog.Add(nameof(GetRiderById));
            if (!Riders.TryGetValue(riderId, out Rider? rider))
            {
                throw new InvalidOperationException($"Rider {riderId} not found.");
            }
            return rider;
        }

        public void UpdateRider(Rider rider)
        {
            CallLog.Add(nameof(UpdateRider));
            if (!Riders.ContainsKey(rider.RiderId))
            {
                throw new InvalidOperationException($"Rider {rider.RiderId} not found.");
            }
            Riders[rider.RiderId] = new Rider(rider.RiderId, rider.FirstName, rider.LastName, rider.Phone);
        }

        public void DeleteRider(int riderId)
        {
            CallLog.Add(nameof(DeleteRider));
            if (!Riders.Remove(riderId))
            {
                throw new InvalidOperationException($"Rider {riderId} not found.");
            }
        }

        public void DeleteDriver(int driverId)
        {
            CallLog.Add(nameof(DeleteDriver));
            if (!Drivers.Remove(driverId))
            {
                throw new DriverNotFoundException($"Driver {driverId} not found.");
            }
        }

        public Task<List<Rider>> GetRequestedRidersAsync()
        {
            CallLog.Add(nameof(GetRequestedRidersAsync));
            HashSet<int> requestedRiderIds = Trips.Values
                .Where(t => t.Status == "Requested")
                .Select(t => t.RiderId)
                .ToHashSet();

            List<Rider> result = Riders.Values
                .Where(r => requestedRiderIds.Contains(r.RiderId))
                .OrderBy(r => r.RiderId)
                .ToList();

            return Task.FromResult(result);
        }

        public Task<List<Driver>> GetOnlineDriversAsync()
        {
            CallLog.Add(nameof(GetOnlineDriversAsync));
            List<Driver> result = Drivers.Values
                .Where(d => d.Status == "Online")
                .OrderBy(d => d.DriverId)
                .ToList();

            return Task.FromResult(result);
        }

        public int CreateVehicle(Vehicle vehicle)
        {
            CallLog.Add(nameof(CreateVehicle));
            if (Vehicles.Values.Any(v => string.Equals(v.PlateNumber, vehicle.PlateNumber, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"A vehicle with plate number '{vehicle.PlateNumber}' already exists.");
            }
            int newId = vehicle.VehicleId > 0 ? vehicle.VehicleId : (Vehicles.Count == 0 ? 1 : Vehicles.Keys.Max() + 1);
            Vehicles[newId] = new Vehicle(newId, vehicle.PlateNumber, vehicle.Model);
            return newId;
        }

        public List<Vehicle> GetAllVehicles()
        {
            CallLog.Add(nameof(GetAllVehicles));
            return Vehicles.Values.OrderBy(v => v.VehicleId).ToList();
        }

        public Vehicle GetVehicleById(int vehicleId)
        {
            CallLog.Add(nameof(GetVehicleById));
            if (!Vehicles.TryGetValue(vehicleId, out Vehicle? vehicle))
            {
                throw new InvalidOperationException($"Vehicle {vehicleId} not found.");
            }
            return vehicle;
        }

        public void UpdateVehicle(Vehicle vehicle)
        {
            CallLog.Add(nameof(UpdateVehicle));
            if (!Vehicles.ContainsKey(vehicle.VehicleId))
            {
                throw new InvalidOperationException($"Vehicle {vehicle.VehicleId} not found.");
            }
            if (Vehicles.Values.Any(v => v.VehicleId != vehicle.VehicleId &&
                string.Equals(v.PlateNumber, vehicle.PlateNumber, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"A vehicle with plate number '{vehicle.PlateNumber}' already exists.");
            }
            Vehicles[vehicle.VehicleId] = new Vehicle(vehicle.VehicleId, vehicle.PlateNumber, vehicle.Model);
        }

        public void DeleteVehicle(int vehicleId)
        {
            CallLog.Add(nameof(DeleteVehicle));
            if (!Vehicles.Remove(vehicleId))
            {
                throw new InvalidOperationException($"Vehicle {vehicleId} not found.");
            }
        }
    }
}
