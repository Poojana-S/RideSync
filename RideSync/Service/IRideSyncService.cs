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

        void ConfirmMatch(int tripId, int driverId);

        void StartTrip(int tripId);

        void CompleteTrip(int tripId, decimal fare);

        void CancelTrip(int tripId, string reason);
    }
}
