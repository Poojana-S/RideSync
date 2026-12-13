using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Service;

namespace RideSync.Main
{
    public class MainModule
    {
        private readonly IRideSyncService _service;
        private readonly IRideSyncAnalytics _analytics;
        private readonly RideSyncPipeline _pipeline;
        private readonly RideSyncDaoImpl _dao;

        public MainModule()
        {
            _dao = new RideSyncDaoImpl();
            _service = new RideSyncServiceImpl();
            _analytics = new RideSyncAnalyticsImpl();
            _pipeline = new RideSyncPipeline(dao: _dao);
        }

        public void Run()
        {
            _pipeline.Start(simulatedDriverCount: 500, workerCount: 4, simulateTripTraffic: true);
            bool appRunning = true;

            while (appRunning)
            {
                Console.WriteLine("\n===== RideSyncApp =====");
                Console.WriteLine("1. Live Dashboard");
                Console.WriteLine("2. Menu");
                Console.WriteLine("0. Exit");

                Console.Write("Enter your choice: ");
                string startChoice = Console.ReadLine() ?? string.Empty;

                switch (startChoice)
                {
                    case "1":
                        bool goToMenu = ShowLiveDashboard();
                        appRunning = goToMenu && RunOperationsMenu();
                        break;

                    case "2":
                        appRunning = RunOperationsMenu();
                        break;

                    case "0":
                        appRunning = false;
                        Console.WriteLine("Thank you...");
                        break;

                    default:
                        Console.WriteLine("Invalid choice");
                        break;
                }
            }

            _pipeline.StopAsync().GetAwaiter().GetResult();
        }

        private bool RunOperationsMenu()
        {
            bool running = true;

            while (running)
            {
                Console.WriteLine("\n===== RideSync Console Application =====");
                Console.WriteLine("1. Register Driver");
                Console.WriteLine("2. Update Driver Status");
                Console.WriteLine("3. Request Ride");
                Console.WriteLine("4. Match Driver");
                Console.WriteLine("5. Confirm Match");
                Console.WriteLine("6. Start Trip");
                Console.WriteLine("7. Complete Trip");
                Console.WriteLine("8. Cancel Trip");
                Console.WriteLine("9. Demonstrate Fare Polymorphism");
                Console.WriteLine("10. Analytics");
                Console.WriteLine("11. Manually Reassign Trip (Match Rejected)");
                Console.WriteLine("12. Live Pipeline Dashboard");
                Console.WriteLine("0. Exit");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            RegisterDriver();
                            break;

                        case "2":
                            UpdateDriverStatus();
                            break;

                        case "3":
                            RequestRide();
                            break;

                        case "4":
                            MatchDriver();
                            break;

                        case "5":
                            ConfirmMatch();
                            break;

                        case "6":
                            StartTrip();
                            break;

                        case "7":
                            CompleteTrip();
                            break;

                        case "8":
                            CancelTrip();
                            break;

                        case "9":
                            DemonstrateFarePolymorphism();
                            break;

                        case "10":
                            RunAnalyticsMenu();
                            break;

                        case "11":
                            ManuallyReassignTrip();
                            break;

                        case "12":
                            if (!ShowLiveDashboard())
                            {
                                return false;
                            }
                            break;

                        case "0":
                            running = false;
                            Console.WriteLine("Thank you...");
                            return false;

                        default:
                            Console.WriteLine("Invalid choice");
                            break;
                    }
                }
                catch (DriverNotFoundException ex)
                {
                    Console.WriteLine($"Driver Error: {ex.Message}");
                }
                catch (NoDriversAvailableException ex)
                {
                    Console.WriteLine($"Matching Error: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
            }

            return false;
        }

        private bool ShowLiveDashboard()
        {
            while (true)
            {
                Dictionary<int, int> supply = _pipeline.ComputeZoneSupplyAsync().GetAwaiter().GetResult();
                Dictionary<int, int> pending = _pipeline.ComputePendingRequestsByZoneAsync().GetAwaiter().GetResult();
                List<Trip> recentTrips = _pipeline.GetRecentTrips(5);

                if (!Console.IsOutputRedirected)
                {
                    Console.Clear();
                }

                Console.WriteLine("===== RideSync Live Dispatch Dashboard =====");
                Console.WriteLine($"Updated: {DateTime.Now:HH:mm:ss} | Matches Completed: {_pipeline.MatchesCompleted} | Avg Match Latency: {_pipeline.AverageMatchLatencyMs:F2} ms");
                Console.WriteLine("\n--- Zone Supply & Pending Requests ---");
                Console.WriteLine("Zone ID\tZone Name\t\tBounds (Lat / Lng)\t\tOnline Supply\tPending Requests");
                foreach (Zone zone in _pipeline.Zones)
                {
                    int zoneSupply = supply.TryGetValue(zone.ZoneId, out int s) ? s : 0;
                    int zonePending = pending.TryGetValue(zone.ZoneId, out int p) ? p : 0;
                    string bounds = $"[{zone.MinLatitude:F2}-{zone.MaxLatitude:F2}, {zone.MinLongitude:F2}-{zone.MaxLongitude:F2}]";
                    Console.WriteLine($"{zone.ZoneId}\t{zone.ZoneName,-20}\t{bounds,-28}\t{zoneSupply}\t\t{zonePending}");
                }

                Console.WriteLine("\n--- 5 Most Recently Requested Trips ---");
                if (recentTrips.Count == 0)
                {
                    Console.WriteLine("No trips requested yet.");
                }
                else
                {
                    Console.WriteLine("Trip ID\tRider\tDriver\tStatus\t\tElapsed Wait");
                    foreach (Trip trip in recentTrips)
                    {
                        TimeSpan waitTime = (trip.MatchedAt ?? DateTime.UtcNow) - trip.RequestedAt;
                        string driverDisplay = trip.DriverId.HasValue ? trip.DriverId.Value.ToString() : "-";
                        Console.WriteLine($"{trip.TripId}\t{trip.RiderId}\t{driverDisplay}\t{trip.Status,-12}\t{waitTime.TotalSeconds:F2}s");
                    }
                }

                Console.WriteLine("\nPress [M] for Menu or [Q] to Quit...");

                if (Console.IsInputRedirected)
                {
                    return true;
                }

                DateTime waitUntil = DateTime.UtcNow.AddSeconds(2);
                while (DateTime.UtcNow < waitUntil)
                {
                    if (Console.KeyAvailable)
                    {
                        ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                        if (key.Key == ConsoleKey.Q)
                        {
                            Console.WriteLine("Thank you...");
                            return false;
                        }
                        return true;
                    }
                    Thread.Sleep(100);
                }
            }
        }

        private void ManuallyReassignTrip()
        {
            Console.WriteLine("\n--- Manually Reassign Trip (Match Rejected) ---");
            Console.WriteLine("1. Reassign Live Pipeline Trip");
            Console.WriteLine("2. Reassign Database Trip");
            Console.Write("Select target: ");
            string mode = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();

            if (mode == "2")
            {
                Console.Write("Enter new driver ID: ");
                int newDriverId = ReadInt();
                _dao.ReassignTrip(tripId, newDriverId);
                Console.WriteLine($"Database trip {tripId} reassigned to Driver {newDriverId}.");
                return;
            }

            Console.Write("Enter new driver ID (or 0 for nearest available driver): ");
            int preferredDriverId = ReadInt();
            int assignedDriverId = _pipeline
                .ReassignTripAsync(tripId, preferredDriverId == 0 ? (int?)null : preferredDriverId)
                .GetAwaiter()
                .GetResult();
            Console.WriteLine($"Trip {tripId} reassigned successfully to Driver {assignedDriverId}.");
        }

        // CORE FUNCTIONALITIES

        private void RegisterDriver()
        {
            Console.WriteLine("\n--- Register Driver ---");

            Driver driver = new Driver();

            Console.Write("Enter first name: ");
            driver.FirstName = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter last name: ");
            driver.LastName = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter vehicle ID (or 0 if unavailable): ");
            int vehicleId = ReadInt();

            driver.VehicleId = vehicleId == 0 ? (int?)null : vehicleId;
            driver.Status = "Offline";

            _service.RegisterDriver(driver);

            Console.WriteLine("Driver registered successfully.");
        }

        private void UpdateDriverStatus()
        {
            Console.WriteLine("\n--- Update Driver Status ---");

            Console.Write("Enter driver ID: ");
            int driverId = ReadInt();

            Console.Write("Enter status (Online / Offline / OnTrip): ");
            string status = Console.ReadLine() ?? string.Empty;

            _service.UpdateDriverStatus(driverId, status);

            Console.WriteLine("Driver status updated successfully.");
        }

        private void RequestRide()
        {
            Console.WriteLine("\n--- Request Ride ---");
            Console.WriteLine("Active Zone Coordinates:");
            foreach (Zone zone in _pipeline.Zones)
            {
                Console.WriteLine($"  {zone.ZoneName}: Lat {zone.MinLatitude:F2}..{zone.MaxLatitude:F2}, Lng {zone.MinLongitude:F2}..{zone.MaxLongitude:F2}");
            }

            Console.Write("Enter rider ID: ");
            int riderId = ReadInt();

            Console.Write("Enter pickup latitude: ");
            decimal latitude = ReadDecimal();

            Console.Write("Enter pickup longitude: ");
            decimal longitude = ReadDecimal();

            int tripId = _service.RequestRide(riderId, latitude, longitude);

            Console.WriteLine("Ride requested successfully.");
            Console.WriteLine("Generated Trip ID: " + tripId);
        }

        private void MatchDriver()
        {
            Console.WriteLine("\n--- Match Driver ---");

            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();

            int driverId = _service.MatchDriver(tripId);

            Console.WriteLine("Driver matched successfully.");
            Console.WriteLine("Assigned Driver ID: " + driverId);
        }

        private void ConfirmMatch()
        {
            Console.WriteLine("\n--- Confirm Match ---");

            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();

            Console.Write("Enter driver ID: ");
            int driverId = ReadInt();

            _service.ConfirmMatch(tripId, driverId);

            Console.WriteLine("Match confirmed successfully.");
        }

        private void StartTrip()
        {
            Console.WriteLine("\n--- Start Trip ---");

            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();

            _service.StartTrip(tripId);

            Console.WriteLine("Trip started successfully.");
        }

        private void CompleteTrip()
        {
            Console.WriteLine("\n--- Complete Trip ---");

            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();

            Console.Write("Enter final fare: ");
            decimal fare = ReadDecimal();

            _service.CompleteTrip(tripId, fare);

            Console.WriteLine("Trip completed successfully.");
        }

        private void CancelTrip()
        {
            Console.WriteLine("\n--- Cancel Trip ---");

            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();

            Console.Write("Enter cancellation reason: ");
            string reason = Console.ReadLine() ?? string.Empty;

            _service.CancelTrip(tripId, reason);

            Console.WriteLine("Trip cancelled successfully.");
        }

        // FARE POLYMORPHISM

        private void DemonstrateFarePolymorphism()
        {
            Console.WriteLine("\n--- Fare Polymorphism Demonstration ---");

            List<(Trip Trip, decimal BaseFare, FareStrategy Strategy)> fareBatch =
                new List<(Trip, decimal, FareStrategy)>
                {
                    (
                        new Trip { TripId = 1, RiderId = 101 },
                        100m,
                        new StandardFareStrategy()
                    ),
                    (
                        new Trip { TripId = 2, RiderId = 102 },
                        100m,
                        new SurgeFareStrategy()
                    ),
                    (
                        new Trip { TripId = 3, RiderId = 103 },
                        200m,
                        new StandardFareStrategy()
                    ),
                    (
                        new Trip { TripId = 4, RiderId = 104 },
                        200m,
                        new SurgeFareStrategy()
                    )
                };

            Console.WriteLine("\nTrip ID\tBase Fare\tFinal Fare");

            foreach (var fareItem in fareBatch)
            {
                decimal finalFare =
                    fareItem.Strategy.CalculateFare(fareItem.BaseFare);

                fareItem.Trip.Fare = finalFare;

                Console.WriteLine(
                    $"{fareItem.Trip.TripId}\t" +
                    $"{fareItem.BaseFare:C}\t\t" +
                    $"{finalFare:C}");
            }
        }

        // ANALYTICS MENU

        private void RunAnalyticsMenu()
        {
            bool running = true;

            // Sample in-memory data for analytics demonstration

            List<Driver> drivers = new List<Driver>
            {
                new Driver(1, "Arun", "Kumar", 101, "Online"),
                new Driver(2, "Ravi", "Kumar", 102, "Offline"),
                new Driver(3, "John", "Peter", 103, "Online"),
                new Driver(4, "David", "Raj", 104, "OnTrip"),
                new Driver(5, "Karthik", "Rajan", 105, "Online")
            };

            List<Zone> zones = new List<Zone>
            {
                new Zone(1, "Zone A", 10, 20, 70, 80),
                new Zone(2, "Zone B", 20, 30, 80, 90)
            };

            List<Trip> trips = new List<Trip>
            {
                new Trip
                {
                    TripId = 1,
                    RiderId = 101
                },
                new Trip
                {
                    TripId = 2,
                    RiderId = 102
                },
                new Trip
                {
                    TripId = 3,
                    RiderId = 103
                },
                new Trip
                {
                    TripId = 4,
                    RiderId = 104
                }
            };

            Dictionary<int, (decimal Latitude, decimal Longitude)> tripPickupLocations =
                new Dictionary<int, (decimal, decimal)>
                {
                    { 1, (11, 71) },
                    { 2, (21, 81) },
                    { 3, (12, 72) },
                    { 4, (22, 82) }
                };

            // Sample last ping information

            Dictionary<int, DateTime> lastPingTimes =
                new Dictionary<int, DateTime>
                {
                    { 1, DateTime.Now.AddMinutes(-1) },
                    { 2, DateTime.Now.AddMinutes(-10) },
                    { 3, DateTime.Now.AddMinutes(-8) },
                    { 4, DateTime.Now.AddMinutes(-2) },
                    { 5, DateTime.Now.AddMinutes(-1) }
                };

            // Sample driver location information

            Dictionary<int, (decimal Latitude, decimal Longitude)> locations =
                new Dictionary<int, (decimal, decimal)>
                {
                    { 1, (11, 71) },
                    { 3, (21, 81) },
                    { 5, (22, 82) }
                };

            // Zone lookup function

            Func<Trip, Zone> zoneLookup =
                trip =>
                {
                    if (trip == null || !tripPickupLocations.TryGetValue(trip.TripId, out var pickup))
                    {
                        return null!;
                    }

                    foreach (Zone zone in zones)
                    {
                        if (zone.ContainsLocation(pickup.Latitude, pickup.Longitude))
                        {
                            return zone;
                        }
                    }

                    return null!;
                };

            // Last ping lookup function

            Func<int, DateTime?> lastPing =
                driverId =>
                {
                    if (lastPingTimes.ContainsKey(driverId))
                    {
                        return lastPingTimes[driverId];
                    }

                    return null!;
                };

            // Last location lookup function

            Func<int, (decimal Latitude, decimal Longitude)?> lastLocation =
                driverId =>
                {
                    if (locations.ContainsKey(driverId))
                    {
                        return locations[driverId];
                    }

                    return null!;
                };

            while (running)
            {
                Console.WriteLine("\n===== RideSync Analytics =====");
                Console.WriteLine("1. Get Drivers By Status");
                Console.WriteLine("2. Get Trip Count By Zone");
                Console.WriteLine("3. Get Stale Drivers");
                Console.WriteLine("4. Get Low Supply Zones");
                Console.WriteLine("0. Back to Main Menu");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            GetDriversByStatus(drivers);
                            break;

                        case "2":
                            GetTripCountByZone(trips, zoneLookup);
                            break;

                        case "3":
                            GetStaleDrivers(drivers, lastPing);
                            break;

                        case "4":
                            GetLowSupplyZones(zones, drivers, lastLocation);
                            break;

                        case "0":
                            running = false;
                            break;

                        default:
                            Console.WriteLine("Invalid choice");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Analytics Error: {ex.Message}");
                }
            }
        }

        // ANALYTICS 1: DRIVERS BY STATUS

        private void GetDriversByStatus(List<Driver> drivers)
        {
            Console.WriteLine("\n--- Get Drivers By Status ---");

            Console.Write("Enter driver status (Online / Offline / OnTrip): ");
            string status = Console.ReadLine() ?? string.Empty;

            List<Driver> matchingDrivers =
                _analytics.GetDriversByStatus(drivers, status);

            if (matchingDrivers.Count == 0)
            {
                Console.WriteLine("No drivers found for this status.");
                return;
            }

            Console.WriteLine("\nDriver ID\tFirst Name\tLast Name\tStatus");

            foreach (Driver driver in matchingDrivers)
            {
                Console.WriteLine(
                    $"{driver.DriverId}\t\t" +
                    $"{driver.FirstName}\t\t" +
                    $"{driver.LastName}\t\t" +
                    $"{driver.Status}");
            }
        }

        // ANALYTICS 2: TRIP COUNT BY ZONE

        private void GetTripCountByZone(
            List<Trip> trips,
            Func<Trip, Zone> zoneLookup)
        {
            Console.WriteLine("\n--- Get Trip Count By Zone ---");

            Dictionary<int, int> zoneTripCounts =
                _analytics.GetTripCountByZone(trips, zoneLookup);

            if (zoneTripCounts.Count == 0)
            {
                Console.WriteLine("No trips found in the available zones.");
                return;
            }

            Console.WriteLine("\nZone ID\tTrip Count");

            foreach (KeyValuePair<int, int> item in zoneTripCounts)
            {
                Console.WriteLine($"{item.Key}\t{item.Value}");
            }
        }

        // ANALYTICS 3: STALE DRIVERS

        private void GetStaleDrivers(
            List<Driver> drivers,
            Func<int, DateTime?> lastPing)
        {
            Console.WriteLine("\n--- Get Stale Drivers ---");

            Console.Write("Enter stale duration in minutes: ");
            int minutes = ReadInt();

            List<Driver> staleDrivers =
                _analytics.GetStaleDrivers(
                    drivers,
                    lastPing,
                    TimeSpan.FromMinutes(minutes));

            if (staleDrivers.Count == 0)
            {
                Console.WriteLine("No stale drivers found.");
                return;
            }

            Console.WriteLine("\nDriver ID\tFirst Name\tLast Name");

            foreach (Driver driver in staleDrivers)
            {
                Console.WriteLine(
                    $"{driver.DriverId}\t\t" +
                    $"{driver.FirstName}\t\t" +
                    $"{driver.LastName}");
            }
        }

        // ANALYTICS 4: LOW SUPPLY ZONES

        private void GetLowSupplyZones(
            List<Zone> zones,
            List<Driver> drivers,
            Func<int, (decimal Latitude, decimal Longitude)?> lastLocation)
        {
            Console.WriteLine("\n--- Get Low Supply Zones ---");

            Console.Write("Enter number of zones to display: ");
            int topN = ReadInt();

            List<Zone> lowSupplyZones =
                _analytics.GetLowSupplyZones(
                    zones,
                    drivers,
                    lastLocation,
                    topN);

            if (lowSupplyZones.Count == 0)
            {
                Console.WriteLine("No zones found.");
                return;
            }

            Console.WriteLine("\nZone ID\tZone Name");

            foreach (Zone zone in lowSupplyZones)
            {
                Console.WriteLine($"{zone.ZoneId}\t{zone.ZoneName}");
            }
        }

        // INPUT METHODS

        private int ReadInt()
        {
            int value;

            while (!int.TryParse(Console.ReadLine(), out value))
            {
                Console.Write("Invalid input. Enter a valid number: ");
            }

            return value;
        }

        private decimal ReadDecimal()
        {
            decimal value;

            while (!decimal.TryParse(Console.ReadLine(), out value))
            {
                Console.Write("Invalid input. Enter a valid decimal number: ");
            }

            return value;
        }
    }
}
