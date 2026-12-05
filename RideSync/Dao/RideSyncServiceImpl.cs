using RideSync.Entity;

namespace RideSync.Dao
{
    public class RideSyncServiceImpl
    {
        void RegisterDriver(Driver driver)
        {

        }

        void UpdateDriverStatus(int driverId, string status)
        {

        }

        int RequestRide(int riderId, decimal lat, decimal lng)
        {
            return 0;
        }

        int MatchDriver(int tripId)
        {
            return 0;
        }

        void ConfirmMatch(int tripId, int driverId)
        {

        }

        void StartTrip(int tripId)
        {

        }

        void CompleteTrip(int tripId, decimal fare)
        {

        }

        void CancelTrip(int tripId, string reason)
        {

        }
    }
}
