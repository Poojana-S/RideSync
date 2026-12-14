using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Service;

namespace RideSync.Main
{
    public class MainModule
    {
        private readonly IRideSyncService _service;
        private readonly IRideSyncAnalytics _analytics;

        public MainModule()
        {
            _service = new RideSyncServiceImpl();
            _analytics = new RideSyncAnalyticsImpl();
        }

        public void Run()
        {
            bool running = true;

            while (running)
            {
                Console.WriteLine("\n===== RideSync Console Application =====");
                Console.WriteLine("1. Live Dashboard");
                Console.WriteLine("2. Manage Rider");
                Console.WriteLine("3. Manage Driver");
                Console.WriteLine("4. Manage Vehicle");
                Console.WriteLine("5. Ride Matching");
                Console.WriteLine("6. Analytics");
                Console.WriteLine("7. Fare");
                Console.WriteLine("0. Exit");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            DisplayLiveDashboard();
                            break;

                        case "2":
                            RunManageRiderMenu();
                            break;

                        case "3":
                            RunManageDriverMenu();
                            break;

                        case "4":
                            RunManageVehicleMenu();
                            break;

                        case "5":
                            RunCoreModuleMenu();
                            break;

                        case "6":
                            RunAnalyticsMenu();
                            break;

                        case "7":
                            DemonstrateFarePolymorphism();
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

        // MANAGE DRIVER MENU

        private void RunManageDriverMenu()
        {
            bool running = true;

            while (running)
            {
                Console.WriteLine("\n===== Manage Driver =====");
                Console.WriteLine("1. Register Driver");
                Console.WriteLine("2. Update Driver Status");
                Console.WriteLine("3. Delete Driver");
                Console.WriteLine("4. Get Driver By ID");
                Console.WriteLine("5. Get All Drivers");
                Console.WriteLine("0. Back to Main Menu");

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
                            DeleteDriver();
                            break;

                        case "4":
                            GetDriverById();
                            break;

                        case "5":
                            DisplayDrivers();
                            break;

                        case "0":
                            running = false;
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
                catch (Exception ex)
                {
                    Console.WriteLine($"Driver Error: {ex.Message}");
                }
            }
        }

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

            if (!DisplayDrivers())
            {
                return;
            }

            Console.Write("\nEnter driver ID: ");
            int driverId = ReadInt();

            Driver driver = _service.GetDriverById(driverId);
            Console.WriteLine("\n--- Current Driver Details ---");
            Console.WriteLine($"Driver ID : {driver.DriverId}");
            Console.WriteLine($"First Name: {driver.FirstName}");
            Console.WriteLine($"Last Name : {driver.LastName}");
            Console.WriteLine($"Vehicle ID: {(driver.VehicleId.HasValue ? driver.VehicleId.Value.ToString() : "N/A")}");
            Console.WriteLine($"Status    : {driver.Status}");

            Console.Write("\nEnter new status (Online / Offline / OnTrip): ");
            string status = Console.ReadLine() ?? string.Empty;

            _service.UpdateDriverStatus(driverId, status);

            Console.WriteLine("Driver status updated successfully.");
        }

        private void DeleteDriver()
        {
            Console.WriteLine("\n--- Delete Driver ---");

            if (!DisplayDrivers())
            {
                return;
            }

            Console.Write("\nEnter driver ID: ");
            int driverId = ReadInt();

            _service.DeleteDriver(driverId);

            Console.WriteLine("Driver deleted successfully.");
        }

        private void GetDriverById()
        {
            Console.WriteLine("\n--- Get Driver By ID ---");

            Console.Write("Enter driver ID: ");
            int driverId = ReadInt();

            Driver driver = _service.GetDriverById(driverId);
            Console.WriteLine("\n--- Driver Details ---");
            Console.WriteLine($"Driver ID : {driver.DriverId}");
            Console.WriteLine($"First Name: {driver.FirstName}");
            Console.WriteLine($"Last Name : {driver.LastName}");
            Console.WriteLine($"Vehicle ID: {(driver.VehicleId.HasValue ? driver.VehicleId.Value.ToString() : "N/A")}");
            Console.WriteLine($"Status    : {driver.Status}");
        }

        // MANAGE RIDER MENU

        private void RunManageRiderMenu()
        {
            bool running = true;

            while (running)
            {
                Console.WriteLine("\n===== Manage Rider =====");
                Console.WriteLine("1. Create Rider");
                Console.WriteLine("2. Update Rider");
                Console.WriteLine("3. Delete Rider");
                Console.WriteLine("4. Get Rider By ID");
                Console.WriteLine("5. Get All Riders");
                Console.WriteLine("0. Back to Main Menu");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            CreateRider();
                            break;

                        case "2":
                            UpdateRider();
                            break;

                        case "3":
                            DeleteRider();
                            break;

                        case "4":
                            GetRiderById();
                            break;

                        case "5":
                            DisplayRiders();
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
                    Console.WriteLine($"Rider Error: {ex.Message}");
                }
            }
        }

        private void CreateRider()
        {
            Console.WriteLine("\n--- Create Rider ---");

            Rider rider = new Rider();

            Console.Write("Enter first name: ");
            rider.FirstName = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter last name: ");
            rider.LastName = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter phone: ");
            rider.Phone = Console.ReadLine() ?? string.Empty;

            int riderId = _service.CreateRider(rider);

            Console.WriteLine("Rider created successfully.");
            Console.WriteLine("Generated Rider ID: " + riderId);
        }

        private void UpdateRider()
        {
            Console.WriteLine("\n--- Update Rider ---");

            if (!DisplayRiders())
            {
                return;
            }

            Console.Write("\nEnter rider ID: ");
            int riderId = ReadInt();

            Rider existing = _service.GetRiderById(riderId);
            Console.WriteLine("\n--- Current Rider Details ---");
            Console.WriteLine($"Rider ID  : {existing.RiderId}");
            Console.WriteLine($"First Name: {existing.FirstName}");
            Console.WriteLine($"Last Name : {existing.LastName}");
            Console.WriteLine($"Phone     : {existing.Phone}");

            Rider updated = new Rider { RiderId = riderId };

            Console.Write("\nEnter new first name: ");
            updated.FirstName = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter new last name: ");
            updated.LastName = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter new phone: ");
            updated.Phone = Console.ReadLine() ?? string.Empty;

            _service.UpdateRider(updated);

            Console.WriteLine("Rider updated successfully.");
        }

        private void DeleteRider()
        {
            Console.WriteLine("\n--- Delete Rider ---");

            if (!DisplayRiders())
            {
                return;
            }

            Console.Write("\nEnter rider ID: ");
            int riderId = ReadInt();

            _service.DeleteRider(riderId);

            Console.WriteLine("Rider deleted successfully.");
        }

        private void GetRiderById()
        {
            Console.WriteLine("\n--- Get Rider By ID ---");

            Console.Write("Enter rider ID: ");
            int riderId = ReadInt();

            Rider rider = _service.GetRiderById(riderId);
            Console.WriteLine("\n--- Rider Details ---");
            Console.WriteLine($"Rider ID  : {rider.RiderId}");
            Console.WriteLine($"First Name: {rider.FirstName}");
            Console.WriteLine($"Last Name : {rider.LastName}");
            Console.WriteLine($"Phone     : {rider.Phone}");
        }

        // MANAGE VEHICLE MENU

        private void RunManageVehicleMenu()
        {
            bool running = true;

            while (running)
            {
                Console.WriteLine("\n===== Manage Vehicle =====");
                Console.WriteLine("1. Create Vehicle");
                Console.WriteLine("2. Update Vehicle");
                Console.WriteLine("3. Delete Vehicle");
                Console.WriteLine("4. Get Vehicle By ID");
                Console.WriteLine("5. Get All Vehicles");
                Console.WriteLine("0. Back to Main Menu");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            CreateVehicle();
                            break;

                        case "2":
                            UpdateVehicle();
                            break;

                        case "3":
                            DeleteVehicle();
                            break;

                        case "4":
                            GetVehicleById();
                            break;

                        case "5":
                            DisplayVehicles();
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
                    Console.WriteLine($"Vehicle Error: {ex.Message}");
                }
            }
        }

        private void CreateVehicle()
        {
            Console.WriteLine("\n--- Create Vehicle ---");

            Vehicle vehicle = new Vehicle();

            Console.Write("Enter plate number: ");
            vehicle.PlateNumber = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter model: ");
            vehicle.Model = Console.ReadLine() ?? string.Empty;

            int vehicleId = _service.CreateVehicle(vehicle);

            Console.WriteLine("Vehicle created successfully.");
            Console.WriteLine("Generated Vehicle ID: " + vehicleId);
        }

        private void UpdateVehicle()
        {
            Console.WriteLine("\n--- Update Vehicle ---");

            if (!DisplayVehicles())
            {
                return;
            }

            Console.Write("\nEnter vehicle ID: ");
            int vehicleId = ReadInt();

            Vehicle existing = _service.GetVehicleById(vehicleId);
            Console.WriteLine("\n--- Current Vehicle Details ---");
            Console.WriteLine($"Vehicle ID  : {existing.VehicleId}");
            Console.WriteLine($"Plate Number: {existing.PlateNumber}");
            Console.WriteLine($"Model       : {existing.Model}");

            Vehicle updated = new Vehicle { VehicleId = vehicleId };

            Console.Write("\nEnter new plate number: ");
            updated.PlateNumber = Console.ReadLine() ?? string.Empty;

            Console.Write("Enter new model: ");
            updated.Model = Console.ReadLine() ?? string.Empty;

            _service.UpdateVehicle(updated);

            Console.WriteLine("Vehicle updated successfully.");
        }

        private void DeleteVehicle()
        {
            Console.WriteLine("\n--- Delete Vehicle ---");

            if (!DisplayVehicles())
            {
                return;
            }

            Console.Write("\nEnter vehicle ID: ");
            int vehicleId = ReadInt();

            _service.DeleteVehicle(vehicleId);

            Console.WriteLine("Vehicle deleted successfully.");
        }

        private void GetVehicleById()
        {
            Console.WriteLine("\n--- Get Vehicle By ID ---");

            Console.Write("Enter vehicle ID: ");
            int vehicleId = ReadInt();

            Vehicle vehicle = _service.GetVehicleById(vehicleId);
            Console.WriteLine("\n--- Vehicle Details ---");
            Console.WriteLine($"Vehicle ID  : {vehicle.VehicleId}");
            Console.WriteLine($"Plate Number: {vehicle.PlateNumber}");
            Console.WriteLine($"Model       : {vehicle.Model}");
        }

        // LIVE DASHBOARD

        private void DisplayLiveDashboard()
        {
            DisplayLiveDashboardAsync().GetAwaiter().GetResult();
        }

        private async Task DisplayLiveDashboardAsync()
        {
            using CancellationTokenSource cts = new CancellationTokenSource();
            using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(3));

            Task keyWatcher = Console.IsInputRedirected
                ? Task.CompletedTask
                : WatchForExitKeyAsync(cts);

            try
            {
                do
                {
                    Task<List<Rider>> requestedRidersTask = _service.GetRequestedRidersAsync();
                    Task<List<Driver>> onlineDriversTask = _service.GetOnlineDriversAsync();

                    await Task.WhenAll(requestedRidersTask, onlineDriversTask);

                    List<Rider> requestedRiders = await requestedRidersTask;
                    List<Driver> onlineDrivers = await onlineDriversTask;

                    try
                    {
                        Console.Clear();
                    }
                    catch (IOException)
                    {
                        // Ignore when console output is redirected.
                    }

                    Console.WriteLine($"--- Live Dashboard (Last Updated: {DateTime.Now:HH:mm:ss}) ---");

                    Console.WriteLine("\n[Riders Who Requested a Ride]");
                    PrintRidersTable(requestedRiders, "No requested riders.");

                    Console.WriteLine("\n[Online Drivers]");
                    PrintDriversTable(onlineDrivers, "No online drivers.");

                    if (Console.IsInputRedirected)
                    {
                        break;
                    }

                    Console.WriteLine("\nAuto-refreshing every 3 seconds. Press any key to return to Main Menu...");
                }
                while (await timer.WaitForNextTickAsync(cts.Token));
            }
            catch (OperationCanceledException)
            {
                // Expected when user presses a key to exit the dashboard.
            }
            finally
            {
                cts.Cancel();
                await keyWatcher;
            }
        }

        private static async Task WatchForExitKeyAsync(CancellationTokenSource cts)
        {
            try
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    if (Console.KeyAvailable)
                    {
                        Console.ReadKey(intercept: true);
                        cts.Cancel();
                        break;
                    }

                    await Task.Delay(100, cts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                // Dashboard stopped before a key was pressed.
            }
        }

        private static readonly (string Name, decimal Latitude, decimal Longitude)[] PresetPickupLocations =
        {
            ("Zone 1 - Central Station", 11.0100m, 76.0100m),
            ("Zone 2 - City Mall", 11.0300m, 76.0300m),
            ("Zone 3 - Tech Park", 11.0500m, 76.0500m),
            ("Zone 4 - Airport Road", 11.0700m, 76.0700m),
            ("Zone 5 - University Gate", 11.0900m, 76.0900m)
        };

        private void RequestRide()
        {
            Console.WriteLine("\n--- Request Ride ---");

            Console.Write("Enter rider ID: ");
            int riderId = ReadInt();

            (decimal latitude, decimal longitude) = ReadPickupLocation();

            int tripId = _service.RequestRide(riderId, latitude, longitude);

            Console.WriteLine("Ride requested successfully.");
            Console.WriteLine("Generated Trip ID: " + tripId);

            List<Driver> availableDrivers = _service.GetAvailableDriversInRegion(latitude, longitude);
            Console.WriteLine("\n--- Available Drivers In This Region ---");
            PrintDriversTable(availableDrivers, "No available drivers found in this region.");
            if (availableDrivers.Count == 0)
            {
                return;
            }

            int selectedDriverId;
            while (true)
            {
                Console.Write("\nEnter driver ID from the available list (or 0 to skip): ");
                selectedDriverId = ReadInt();
                if (selectedDriverId == 0)
                {
                    Console.WriteLine($"Trip {tripId} remains in Requested status.");
                    return;
                }

                if (availableDrivers.Any(d => d.DriverId == selectedDriverId))
                {
                    break;
                }

                Console.WriteLine("Selected driver ID is not in the available drivers list. Please try again.");
            }

            _service.MatchDriver(tripId, selectedDriverId);
            Console.WriteLine($"Driver {selectedDriverId} matched to Trip {tripId}.");

            Console.Write($"Confirm match for Trip {tripId} with Driver {selectedDriverId}? (Y/N): ");
            string confirmInput = (Console.ReadLine() ?? string.Empty).Trim();
            if (string.Equals(confirmInput, "Y", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(confirmInput, "Yes", StringComparison.OrdinalIgnoreCase))
            {
                _service.ConfirmMatch(tripId, selectedDriverId);
                Console.WriteLine("Match confirmed successfully.");

                _service.StartTrip(tripId);
                Console.WriteLine($"Trip {tripId} started automatically with Driver {selectedDriverId}.");
            }
            else
            {
                _service.CancelTrip(tripId, "Match not confirmed by user");
                Console.WriteLine("Match not confirmed. Trip cancelled and driver released.");
            }
        }

        private (decimal Latitude, decimal Longitude) ReadPickupLocation()
        {
            Console.WriteLine("\nSelect pickup location:");
            for (int i = 0; i < PresetPickupLocations.Length; i++)
            {
                var location = PresetPickupLocations[i];
                Console.WriteLine($"{i + 1}. {location.Name} ({location.Latitude:F4}, {location.Longitude:F4})");
            }
            int customOption = PresetPickupLocations.Length + 1;
            Console.WriteLine($"{customOption}. Enter custom latitude & longitude");

            while (true)
            {
                Console.Write($"Enter choice (1-{customOption}): ");
                int choice = ReadInt();

                if (choice >= 1 && choice <= PresetPickupLocations.Length)
                {
                    var selected = PresetPickupLocations[choice - 1];
                    Console.WriteLine($"Selected: {selected.Name}");
                    return (selected.Latitude, selected.Longitude);
                }

                if (choice == customOption)
                {
                    Console.Write("Enter pickup latitude (-90 to 90): ");
                    decimal latitude = ReadDecimal();

                    Console.Write("Enter pickup longitude (-180 to 180): ");
                    decimal longitude = ReadDecimal();

                    return (latitude, longitude);
                }

                Console.WriteLine("Invalid location choice. Please try again.");
            }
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

            _service.StartTrip(tripId);

            Console.WriteLine("Trip started automatically.");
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

            decimal fare = _service.CompleteTrip(tripId);

            Console.WriteLine("Trip completed successfully.");
            Console.WriteLine($"Calculated Fare: {fare:F2}");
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
                    $"{fareItem.BaseFare:F2}\t\t" +
                    $"{finalFare:F2}");
            }
        }

        // CORE MODULE MENU

        private void RunCoreModuleMenu()
        {
            bool running = true;

            while (running)
            {
                Console.WriteLine("\n===== Core Module =====");
                Console.WriteLine("1. Request Ride");
                Console.WriteLine("2. Match Driver");
                Console.WriteLine("3. Confirm Match");
                Console.WriteLine("4. Start Trip");
                Console.WriteLine("5. Complete Trip");
                Console.WriteLine("6. Cancel Trip");
                Console.WriteLine("7. Display Trips");
                Console.WriteLine("0. Back to Main Menu");

                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            RequestRide();
                            break;

                        case "2":
                            MatchDriver();
                            break;

                        case "3":
                            ConfirmMatch();
                            break;

                        case "4":
                            StartTrip();
                            break;

                        case "5":
                            CompleteTrip();
                            break;

                        case "6":
                            CancelTrip();
                            break;

                        case "7":
                            DisplayTrips();
                            break;

                        case "0":
                            running = false;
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

        // DISPLAY HELPERS

        private bool DisplayRiders()
        {
            Console.WriteLine("\n--- Riders ---");

            List<Rider> riders = _service.GetAllRiders();
            PrintRidersTable(riders, "No riders found.");
            return riders.Count > 0;
        }

        private bool DisplayDrivers()
        {
            Console.WriteLine("\n--- Drivers ---");

            List<Driver> drivers = _service.GetAllDrivers();
            PrintDriversTable(drivers, "No drivers found.");
            return drivers.Count > 0;
        }

        private bool DisplayVehicles()
        {
            Console.WriteLine("\n--- Vehicles ---");

            List<Vehicle> vehicles = _service.GetAllVehicles();
            PrintVehiclesTable(vehicles, "No vehicles found.");
            return vehicles.Count > 0;
        }

        private static void PrintRidersTable(List<Rider> riders, string emptyMessage)
        {
            if (riders.Count == 0)
            {
                Console.WriteLine(emptyMessage);
                return;
            }

            Console.WriteLine("\nRider ID\tFirst Name\tLast Name\tPhone");
            foreach (Rider rider in riders)
            {
                Console.WriteLine($"{rider.RiderId}\t\t{rider.FirstName}\t\t{rider.LastName}\t\t{rider.Phone}");
            }
        }

        private static void PrintDriversTable(List<Driver> drivers, string emptyMessage)
        {
            if (drivers.Count == 0)
            {
                Console.WriteLine(emptyMessage);
                return;
            }

            Console.WriteLine("\nDriver ID\tFirst Name\tLast Name\tVehicle ID\tStatus");
            foreach (Driver driver in drivers)
            {
                string vehicleDisplay = driver.VehicleId.HasValue ? driver.VehicleId.Value.ToString() : "N/A";
                Console.WriteLine($"{driver.DriverId}\t\t{driver.FirstName}\t\t{driver.LastName}\t\t{vehicleDisplay}\t\t{driver.Status}");
            }
        }

        private static void PrintVehiclesTable(List<Vehicle> vehicles, string emptyMessage)
        {
            if (vehicles.Count == 0)
            {
                Console.WriteLine(emptyMessage);
                return;
            }

            Console.WriteLine("\nVehicle ID\tPlate Number\tModel");
            foreach (Vehicle vehicle in vehicles)
            {
                Console.WriteLine($"{vehicle.VehicleId}\t\t{vehicle.PlateNumber}\t{vehicle.Model}");
            }
        }

        private void DisplayTrips()
        {
            Console.WriteLine("\n--- Trips ---");

            List<Trip> trips = _service.GetAllTrips();
            if (trips.Count == 0)
            {
                Console.WriteLine("No trips found.");
                return;
            }

            Console.WriteLine("\nTrip ID\tRider ID\tDriver ID\tStatus\t\tFare\t\tRequested At\t\tMatched At");
            foreach (Trip trip in trips)
            {
                string driverDisplay = trip.DriverId.HasValue ? trip.DriverId.Value.ToString() : "-";
                string fareDisplay = trip.Fare.HasValue ? $"{trip.Fare.Value:F2}" : "-";
                string matchedDisplay = trip.MatchedAt.HasValue ? $"{trip.MatchedAt.Value:yyyy-MM-dd HH:mm:ss}" : "-";
                Console.WriteLine(
                    $"{trip.TripId}\t{trip.RiderId}\t\t{driverDisplay}\t\t{trip.Status,-12}\t{fareDisplay,-12}\t" +
                    $"{trip.RequestedAt:yyyy-MM-dd HH:mm:ss}\t{matchedDisplay}");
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
                            GetTripCountByZone(zones, trips, zoneLookup);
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
            List<Zone> zones,
            List<Trip> trips,
            Func<Trip, Zone> zoneLookup)
        {
            Console.WriteLine("\n--- Get Trip Count By Zone ---");

            if (!PrintZonesTable(zones))
            {
                return;
            }

            Console.Write("\nEnter zone ID (or 0 for all): ");
            int zoneId = ReadInt();

            Dictionary<int, int> zoneTripCounts =
                _analytics.GetTripCountByZone(trips, zoneLookup);

            if (zoneId == 0)
            {
                if (zoneTripCounts.Count == 0)
                {
                    Console.WriteLine("No trips found in the available zones.");
                    return;
                }

                Console.WriteLine("\nZone ID\tZone Name\tTrip Count");
                foreach (Zone zone in zones)
                {
                    int count = zoneTripCounts.TryGetValue(zone.ZoneId, out int value) ? value : 0;
                    Console.WriteLine($"{zone.ZoneId}\t{zone.ZoneName}\t\t{count}");
                }
                return;
            }

            Zone? selectedZone = zones.FirstOrDefault(z => z.ZoneId == zoneId);
            if (selectedZone == null)
            {
                Console.WriteLine($"Zone {zoneId} not found.");
                return;
            }

            int tripCount = zoneTripCounts.TryGetValue(selectedZone.ZoneId, out int c) ? c : 0;
            Console.WriteLine("\nZone ID\tZone Name\tTrip Count");
            Console.WriteLine($"{selectedZone.ZoneId}\t{selectedZone.ZoneName}\t\t{tripCount}");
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
            const int lowSupplyThreshold = 5;

            Console.WriteLine("\n--- Get Low Supply Zones (< 5 Online Drivers) ---");

            if (!PrintZonesTable(zones))
            {
                return;
            }

            Console.Write("\nEnter zone ID (or 0 for all low supply zones): ");
            int zoneId = ReadInt();

            List<Zone> orderedZones =
                _analytics.GetLowSupplyZones(
                    zones,
                    drivers,
                    lastLocation,
                    zones.Count);

            if (zoneId == 0)
            {
                var lowSupplyZones = orderedZones
                    .Select(zone => new
                    {
                        Zone = zone,
                        OnlineDrivers = CountOnlineDriversInZone(zone, drivers, lastLocation)
                    })
                    .Where(item => item.OnlineDrivers < lowSupplyThreshold)
                    .ToList();

                if (lowSupplyZones.Count == 0)
                {
                    Console.WriteLine("No low supply zones found (all zones have 5 or more online drivers).");
                    return;
                }

                Console.WriteLine("\nZone ID\tZone Name\tOnline Drivers\tStatus");
                foreach (var item in lowSupplyZones)
                {
                    Console.WriteLine($"{item.Zone.ZoneId}\t{item.Zone.ZoneName}\t\t{item.OnlineDrivers}\t\tLow Supply (< {lowSupplyThreshold} drivers)");
                }
                return;
            }

            Zone? selectedZone = zones.FirstOrDefault(z => z.ZoneId == zoneId);
            if (selectedZone == null)
            {
                Console.WriteLine($"Zone {zoneId} not found.");
                return;
            }

            int onlineCount = CountOnlineDriversInZone(selectedZone, drivers, lastLocation);
            string status = onlineCount < lowSupplyThreshold
                ? $"Low Supply (< {lowSupplyThreshold} drivers)"
                : $"Normal Supply (>= {lowSupplyThreshold} drivers)";

            Console.WriteLine("\nZone ID\tZone Name\tOnline Drivers\tStatus");
            Console.WriteLine($"{selectedZone.ZoneId}\t{selectedZone.ZoneName}\t\t{onlineCount}\t\t{status}");
        }

        private static int CountOnlineDriversInZone(
            Zone zone,
            List<Driver> drivers,
            Func<int, (decimal Latitude, decimal Longitude)?> lastLocation)
        {
            int count = 0;
            foreach (Driver driver in drivers)
            {
                if (driver == null ||
                    !string.Equals(driver.Status, "Online", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var location = lastLocation(driver.DriverId);
                if (location.HasValue &&
                    zone.ContainsLocation(location.Value.Latitude, location.Value.Longitude))
                {
                    count++;
                }
            }
            return count;
        }

        private static bool PrintZonesTable(List<Zone> zones)
        {
            if (zones.Count == 0)
            {
                Console.WriteLine("No zones available.");
                return false;
            }

            Console.WriteLine("\nAvailable Zones:");
            Console.WriteLine("Zone ID\tZone Name\tLat Range\tLng Range");
            foreach (Zone zone in zones)
            {
                Console.WriteLine(
                    $"{zone.ZoneId}\t{zone.ZoneName}\t\t{zone.MinLatitude} to {zone.MaxLatitude}\t{zone.MinLongitude} to {zone.MaxLongitude}");
            }
            return true;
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
