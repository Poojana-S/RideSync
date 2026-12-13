using RideSync.Entity;
using System.Linq;

namespace RideSync.Service
{
    public class RideSyncAnalyticsImpl : IRideSyncAnalytics
    {
        // In - Memory Analytics
        public List<Driver> GetDriversByStatus(List<Driver> drivers, string status)
        {
            List<Driver> matchingDrivers = new List<Driver>();

            if (drivers == null)
            {
                throw new ArgumentNullException(nameof(drivers));
            }

            if (string.IsNullOrWhiteSpace(status))
            {
                throw new ArgumentException("Status cannot be empty.");
            }

            foreach (Driver driver in drivers)
            {
                if (driver != null &&
                    string.Equals(driver.Status, status,
                        StringComparison.OrdinalIgnoreCase))
                {
                    matchingDrivers.Add(driver);
                }
            }

            return matchingDrivers;
        }

        public Dictionary<int, int> GetTripCountByZone(List<Trip> trips, Func<Trip, Zone> zoneLookup)
        {
            if (trips == null)
            {
                throw new ArgumentNullException(nameof(trips));
            }

            if (zoneLookup == null)
            {
                throw new ArgumentNullException(nameof(zoneLookup));
            }

            Dictionary<int, int> zoneTripCounts =
                new Dictionary<int, int>();

            foreach (Trip trip in trips)
            {
                if (trip == null)
                {
                    continue;
                }

                Zone zone = zoneLookup(trip);

                if (zone == null)
                {
                    continue;
                }

                if (zoneTripCounts.ContainsKey(zone.ZoneId))
                {
                    zoneTripCounts[zone.ZoneId]++;
                }
                else
                {
                    zoneTripCounts.Add(zone.ZoneId, 1);
                }
            }

            return zoneTripCounts;
        }

        public List<Driver> GetStaleDrivers(List<Driver> drivers, Func<int, DateTime?> lastPing, TimeSpan staleAfter)
        {
            if (drivers == null)
            {
                throw new ArgumentNullException(nameof(drivers));
            }

            if (lastPing == null)
            {
                throw new ArgumentNullException(nameof(lastPing));
            }

            if (staleAfter < TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "Stale duration cannot be negative.");
            }

            List<Driver> staleDrivers = new List<Driver>();

            foreach (Driver driver in drivers)
            {
                if (driver == null)
                {
                    continue;
                }

                DateTime? lastPingTime = lastPing(driver.DriverId);

                if (!lastPingTime.HasValue)
                {
                    staleDrivers.Add(driver);
                    continue;
                }

                DateTime currentTime = lastPingTime.Value.Kind == DateTimeKind.Utc
                    ? DateTime.UtcNow
                    : DateTime.Now;

                if (currentTime - lastPingTime.Value >= staleAfter)
                {
                    staleDrivers.Add(driver);
                }
            }

            return staleDrivers;
        }

        public List<Zone> GetLowSupplyZones(List<Zone> zones, List<Driver> drivers, Func<int, (decimal Latitude, decimal Longitude)?> lastLocation, int topN)
        {
            if (zones == null)
            {
                throw new ArgumentNullException(nameof(zones));
            }

            if (drivers == null)
            {
                throw new ArgumentNullException(nameof(drivers));
            }

            if (lastLocation == null)
            {
                throw new ArgumentNullException(nameof(lastLocation));
            }

            if (topN < 0)
            {
                throw new ArgumentException("topN cannot be negative.");
            }

            Dictionary<int, int> zoneSupply =
                new Dictionary<int, int>();

            foreach (Zone zone in zones)
            {
                if (zone != null && !zoneSupply.ContainsKey(zone.ZoneId))
                {
                    zoneSupply.Add(zone.ZoneId, 0);
                }
            }

            foreach (Driver driver in drivers)
            {
                if (driver == null ||
                    !string.Equals(
                        driver.Status,
                        "Online",
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var location = lastLocation(driver.DriverId);

                if (!location.HasValue)
                {
                    continue;
                }

                foreach (Zone zone in zones)
                {
                    if (zone != null &&
                        zone.ContainsLocation(
                            location.Value.Latitude,
                            location.Value.Longitude))
                    {
                        zoneSupply[zone.ZoneId]++;
                        break;
                    }
                }
            }

            return zones
                .Where(zone => zone != null)
                .GroupBy(zone => zone.ZoneId)
                .OrderBy(group => zoneSupply[group.Key])
                .ThenBy(group => group.Key)
                .Take(topN)
                .Select(group => group.First())
                .ToList();
        }
    }
}
