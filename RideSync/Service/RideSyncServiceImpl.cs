using Microsoft.Data.SqlClient;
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

        public void ConfirmMatch(int tripId, int driverId)
        {
            if (tripId <= 0 || driverId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID or Driver ID.");
            }
            _dao.ConfirmMatch(tripId, driverId);
            RideSyncPipeline.FanOutMatchNotificationsAsync(tripId, 0, driverId).GetAwaiter().GetResult();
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
    }
}
