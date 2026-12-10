
using RideSync.Entity;

namespace RideSync.Dao
{
    public interface IRideSyncService
    {
        void RegisterDriver(Driver driver);

        void UpdateDriverStatus(int driverId, string status);

        int RequestRide(int riderId, decimal lat, decimal lng);

        int MatchDriver(int tripId);

        void ConfirmMatch(int tripId, int driverId);

        void StartTrip(int tripId);

        void CompleteTrip(int tripId, decimal fare);

        void CancelTrip(int tripId, string reason);

        List<Driver> GetDriversByStatus(List<Driver> drivers, string status);

        Dictionary<int, int> GetTripCountByZone(List<Trip> trips, Func<decimal, decimal, Zone> zoneLookup);

        List<Driver> GetStaleDrivers(List<Driver> drivers,Func<int, DateTime?> lastPing,TimeSpan staleAfter);

        List<Zone> GetLowSupplyZones(List<Zone> zones,List<Driver> drivers,Func<int, (decimal Latitude, decimal Longitude)?> lastLocation,int topN);

        Task RunGpsSimulationAsync(CancellationToken cancellationToken);
    }
}
