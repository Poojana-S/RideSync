using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;

namespace RideSync.Service
{
    public class RideSyncServiceImpl : IRideSyncService
    {
        private readonly IRideSyncDao _dao;
        public RideSyncServiceImpl()
        {
            _dao = new RideSyncDaoImpl();
        }

        public RideSyncServiceImpl(IRideSyncDao dao)
        {
            _dao = dao ?? throw new ArgumentNullException(nameof(dao));
        }

        public void RegisterDriver(Driver driver)
        {
            if (driver == null)
            {
                throw new ArgumentNullException(nameof(driver));
            }
            if (string.IsNullOrWhiteSpace(driver.FirstName) ||
                string.IsNullOrWhiteSpace(driver.LastName))
            {
                throw new ArgumentException("Driver first name and last name are required.");
            }
            string status = string.IsNullOrWhiteSpace(driver.Status) ? "Offline" : driver.Status;
            if (status != "Online" && status != "Offline" && status != "OnTrip")
            {
                throw new ArgumentException("Invalid driver status");
            }
            _dao.RegisterDriver(driver);
        }

        public void UpdateDriverStatus(int driverId, string status)
        {
            if (driverId <= 0)
            {
                throw new ArgumentException("Invalid Driver ID");
            }
            if (string.IsNullOrWhiteSpace(status))
            {
                throw new ArgumentException("Status cannot be empty");
            }
            if (status != "Online" && status != "Offline" && status != "OnTrip")
            {
                throw new ArgumentException("Invalid driver status");
            }
            _dao.UpdateDriverStatus(driverId, status);
        }

        public int RequestRide(int riderId, decimal lat, decimal lng)
        {
            if (riderId <= 0)
            {
                throw new ArgumentException("Invalid Rider Id.");
            }
            if (lat < -90 || lat > 90)
            {
                throw new ArgumentException("Invalid latitude");
            }
            if (lng < -180 || lng > 180)
            {
                throw new ArgumentException("Invalid longitude.");
            }
            return _dao.RequestRide(riderId, lat, lng);
        }

        public int MatchDriver(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID");
            }
            return _dao.MatchDriver(tripId);
        }

        public void MatchDriver(int tripId, int driverId)
        {
            if (tripId <= 0 || driverId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID or Driver ID.");
            }
            _dao.MatchDriver(tripId, driverId);
        }

        public List<Driver> GetAvailableDriversInRegion(decimal lat, decimal lng)
        {
            if (lat < -90 || lat > 90)
            {
                throw new ArgumentException("Invalid latitude");
            }
            if (lng < -180 || lng > 180)
            {
                throw new ArgumentException("Invalid longitude.");
            }
            return _dao.GetAvailableDriversInRegion(lat, lng);
        }

        public void ConfirmMatch(int tripId, int driverId)
        {
            if (tripId <= 0 || driverId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID or Driver ID.");
            }
            _dao.ConfirmMatch(tripId, driverId);
        }

        public void StartTrip(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip Id.");
            }
            _dao.StartTrip(tripId);
        }

        public void CompleteTrip(int tripId, decimal fare)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID.");
            }
            if (fare < 0)
            {
                throw new ArgumentException("Fare cannot be negative.");
            }
            _dao.CompleteTrip(tripId, fare);
        }

        public decimal CompleteTrip(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID.");
            }

            Trip? trip = _dao.GetAllTrips().FirstOrDefault(t => t.TripId == tripId);
            if (trip == null)
            {
                throw new InvalidOperationException("Trip not found or trip is not in progress.");
            }

            DateTime startTime = trip.MatchedAt ?? trip.RequestedAt;
            DateTime now = startTime.Kind == DateTimeKind.Utc ? DateTime.UtcNow : DateTime.Now;
            int elapsedMinutes = Math.Max(1, (int)Math.Ceiling((now - startTime).TotalMinutes));
            decimal baseFare = 50m + (elapsedMinutes * 10m);

            int onlineDrivers = _dao.GetAllDrivers()
                .Count(d => string.Equals(d.Status, "Online", StringComparison.OrdinalIgnoreCase));

            FareStrategy strategy = onlineDrivers < 3
                ? new SurgeFareStrategy()
                : new StandardFareStrategy();

            decimal finalFare = Math.Round(strategy.CalculateFare(baseFare), 2);
            _dao.CompleteTrip(tripId, finalFare);
            return finalFare;
        }

        public void CancelTrip(int tripId, string reason)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip Id");
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Cancellation reason is required.");
            }
            _dao.CancelTrip(tripId, reason);
        }

        public List<Rider> GetAllRiders()
        {
            return _dao.GetAllRiders();
        }

        public List<Driver> GetAllDrivers()
        {
            return _dao.GetAllDrivers();
        }

        public Driver GetDriverById(int driverId)
        {
            if (driverId <= 0)
            {
                throw new ArgumentException("Invalid Driver ID");
            }
            return _dao.GetDriverById(driverId);
        }

        public List<Trip> GetAllTrips()
        {
            return _dao.GetAllTrips();
        }

        public int CreateRider(Rider rider)
        {
            ValidateRiderFields(rider);
            return _dao.CreateRider(rider);
        }

        public Rider GetRiderById(int riderId)
        {
            if (riderId <= 0)
            {
                throw new ArgumentException("Invalid Rider ID.");
            }
            return _dao.GetRiderById(riderId);
        }

        public void UpdateRider(Rider rider)
        {
            ValidateRiderFields(rider);
            if (rider.RiderId <= 0)
            {
                throw new ArgumentException("Invalid Rider ID.");
            }
            _dao.UpdateRider(rider);
        }

        public void DeleteRider(int riderId)
        {
            if (riderId <= 0)
            {
                throw new ArgumentException("Invalid Rider ID.");
            }
            _dao.DeleteRider(riderId);
        }

        public void DeleteDriver(int driverId)
        {
            if (driverId <= 0)
            {
                throw new ArgumentException("Invalid Driver ID.");
            }
            _dao.DeleteDriver(driverId);
        }

        public Task<List<Rider>> GetRequestedRidersAsync()
        {
            return _dao.GetRequestedRidersAsync();
        }

        public Task<List<Driver>> GetOnlineDriversAsync()
        {
            return _dao.GetOnlineDriversAsync();
        }

        public int CreateVehicle(Vehicle vehicle)
        {
            ValidateVehicleFields(vehicle);
            return _dao.CreateVehicle(vehicle);
        }

        public List<Vehicle> GetAllVehicles()
        {
            return _dao.GetAllVehicles();
        }

        public Vehicle GetVehicleById(int vehicleId)
        {
            if (vehicleId <= 0)
            {
                throw new ArgumentException("Invalid Vehicle ID.");
            }
            return _dao.GetVehicleById(vehicleId);
        }

        public void UpdateVehicle(Vehicle vehicle)
        {
            ValidateVehicleFields(vehicle);
            if (vehicle.VehicleId <= 0)
            {
                throw new ArgumentException("Invalid Vehicle ID.");
            }
            _dao.UpdateVehicle(vehicle);
        }

        public void DeleteVehicle(int vehicleId)
        {
            if (vehicleId <= 0)
            {
                throw new ArgumentException("Invalid Vehicle ID.");
            }
            _dao.DeleteVehicle(vehicleId);
        }

        private static void ValidateRiderFields(Rider rider)
        {
            if (rider == null)
            {
                throw new ArgumentNullException(nameof(rider));
            }
            if (string.IsNullOrWhiteSpace(rider.FirstName) ||
                string.IsNullOrWhiteSpace(rider.LastName) ||
                string.IsNullOrWhiteSpace(rider.Phone))
            {
                throw new ArgumentException("Rider first name, last name, and phone are required.");
            }
        }

        private static void ValidateVehicleFields(Vehicle vehicle)
        {
            if (vehicle == null)
            {
                throw new ArgumentNullException(nameof(vehicle));
            }
            if (string.IsNullOrWhiteSpace(vehicle.PlateNumber) ||
                string.IsNullOrWhiteSpace(vehicle.Model))
            {
                throw new ArgumentException("Vehicle plate number and model are required.");
            }
        }
    }
}
