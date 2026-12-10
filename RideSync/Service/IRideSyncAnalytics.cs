using System;
using System.Collections.Generic;
using System.Text;
using RideSync.Entity;

namespace RideSync.Service
{
    public interface IRideSyncAnalytics
    {
        List<Driver> GetDriversByStatus(List<Driver> drivers, string status);

        Dictionary<int, int> GetTripCountByZone(List<Trip> trips,Func<decimal, decimal, Zone> zoneLookup);

        List<Driver> GetStaleDrivers(List<Driver> drivers,Func<int, DateTime?> lastPing,TimeSpan staleAfter);

        List<Zone> GetLowSupplyZones(List<Zone> zones,List<Driver> drivers,Func<int, (decimal Latitude, decimal Longitude)?> lastLocation,int topN);
    }
}
