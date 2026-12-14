using System;
using System.Collections.Generic;
using System.Text;
using RideSync.Entity;

namespace RideSync.Service
{
    public interface IRideSyncService
    {
        void RegisterDriver(Driver driver);

        void UpdateDriverStatus(int driverId, string status);

        int RequestRide(int riderId, decimal lat, decimal lng);

        int MatchDriver(int tripId);

        void MatchDriver(int tripId, int driverId);

        List<Driver> GetAvailableDriversInRegion(decimal lat, decimal lng);

        void ConfirmMatch(int tripId, int driverId);

        void StartTrip(int tripId);

        void CompleteTrip(int tripId, decimal fare);

        decimal CompleteTrip(int tripId);

        void CancelTrip(int tripId, string reason);

        List<Rider> GetAllRiders();

        List<Driver> GetAllDrivers();

        Driver GetDriverById(int driverId);

        List<Trip> GetAllTrips();

        int CreateRider(Rider rider);

        Rider GetRiderById(int riderId);

        void UpdateRider(Rider rider);

        void DeleteRider(int riderId);

        void DeleteDriver(int driverId);

        Task<List<Rider>> GetRequestedRidersAsync();

        Task<List<Driver>> GetOnlineDriversAsync();

        int CreateVehicle(Vehicle vehicle);

        List<Vehicle> GetAllVehicles();

        Vehicle GetVehicleById(int vehicleId);

        void UpdateVehicle(Vehicle vehicle);

        void DeleteVehicle(int vehicleId);
    }
}
