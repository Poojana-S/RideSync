
using System;
using System.Collections.Generic;
using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;

namespace RideSync.Main
{
    public class MainModule
    {
        private readonly IRideSyncService _service;
        private readonly IRideSyncAnalytics _analytics;

        public MainModule()
        {
            _service = new RideSyncServiceImpl();
            _analytics = new RideSyncAnalytics();
        }

        public void Run()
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
                Console.WriteLine("0. Exit");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine();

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

                        case "0":
                            running = false;
                            Console.WriteLine("Thank you...");
                            break;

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
        }

        // CORE FUNCTIONALITIES

        private void RegisterDriver()
        {
            Console.WriteLine("\n--- Register Driver ---");

            Driver driver = new Driver();

            Console.Write("Enter first name: ");
            driver.FirstName = Console.ReadLine();

            Console.Write("Enter last name: ");
            driver.LastName = Console.ReadLine();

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
            string status = Console.ReadLine();

            _service.UpdateDriverStatus(driverId, status);

            Console.WriteLine("Driver status updated successfully.");
        }

        private void RequestRide()
        {
            Console.WriteLine("\n--- Request Ride ---");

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
            string reason = Console.ReadLine();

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
                    RiderId = 101,
                    PickupLatitude = 11,
                    PickupLongitude = 71
                },
                new Trip
                {
                    TripId = 2,
                    RiderId = 102,
                    PickupLatitude = 21,
                    PickupLongitude = 81
                },
                new Trip
                {
                    TripId = 3,
                    RiderId = 103,
                    PickupLatitude = 12,
                    PickupLongitude = 72
                },
                new Trip
                {
                    TripId = 4,
                    RiderId = 104,
                    PickupLatitude = 22,
                    PickupLongitude = 82
                }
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

            Func<decimal, decimal, Zone> zoneLookup =
                (latitude, longitude) =>
                {
                    foreach (Zone zone in zones)
                    {
                        if (zone.ContainsLocation(latitude, longitude))
                        {
                            return zone;
                        }
                    }

                    return null;
                };

            // Last ping lookup function

            Func<int, DateTime?> lastPing =
                driverId =>
                {
                    if (lastPingTimes.ContainsKey(driverId))
                    {
                        return lastPingTimes[driverId];
                    }

                    return null;
                };

            // Last location lookup function

            Func<int, (decimal Latitude, decimal Longitude)?> lastLocation =
                driverId =>
                {
                    if (locations.ContainsKey(driverId))
                    {
                        return locations[driverId];
                    }

                    return null;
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
                string choice = Console.ReadLine();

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
            string status = Console.ReadLine();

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
            Func<decimal, decimal, Zone> zoneLookup)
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
