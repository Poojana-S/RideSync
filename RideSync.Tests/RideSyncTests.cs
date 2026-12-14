using NUnit.Framework;
using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Service;

namespace RideSync.Tests
{
    [TestFixture]
    public class RideSyncTests
    {
        // TC01: Matching - Request a ride with an available driver nearby
        [Test]
        public void TC01_MatchDriver_AvailableDriverNearby_MatchesSuccessfully()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Online");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);
            int tripId = service.RequestRide(101, 11.015m, 76.015m);

            // Act
            int matchedDriverId = service.MatchDriver(tripId);

            // Assert
            Assert.That(matchedDriverId, Is.EqualTo(1));
        }

        // TC02: Matching - Request a ride with no available driver inside the search radius
        [Test]
        public void TC02_MatchDriver_NoDriverInsideSearchRadius_ThrowsNoDriversAvailableException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);
            int tripId = service.RequestRide(101, 20.00m, 100.00m);

            // Act
            Action act = () => service.MatchDriver(tripId);

            // Assert
            Assert.That(act, Throws.TypeOf<NoDriversAvailableException>().With.Message.Contains("search radius"));
        }

        // Custom exception negative check: valid nearby driver does not raise NoDriversAvailableException
        [Test]
        public void MatchDriver_ValidDriverInsideRadius_DoesNotThrowNoDriversAvailableException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Online");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);
            int tripId = service.RequestRide(101, 11.021m, 76.021m);

            // Act
            Action act = () => service.MatchDriver(tripId);

            // Assert
            Assert.That(act, Throws.Nothing);
        }

        // TC04: Exceptions - Update the status of an unknown driver ID (asserts type and message together)
        [Test]
        public void TC04_UpdateDriverStatus_UnknownDriverId_ThrowsDriverNotFoundExceptionWithMessage()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.UpdateDriverStatus(999, "Online");

            // Assert
            Assert.That(act, Throws.TypeOf<DriverNotFoundException>().With.Message.EqualTo("Driver 999 not found."));
        }

        // Custom exception negative check: valid existing driver does not raise DriverNotFoundException
        [Test]
        public void UpdateDriverStatus_ExistingDriverId_DoesNotThrow()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Offline");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.UpdateDriverStatus(1, "Online");

            // Assert
            Assert.That(act, Throws.Nothing);
            Assert.That(mockDao.Drivers[1].Status, Is.EqualTo("Online"));
        }

        // TC06: Polymorphism - Price a mixed batch of trips with StandardFareStrategy and SurgeFareStrategy
        [Test]
        public void TC06_FareStrategy_MixedBatchOfTrips_ReturnsStrategyFaresWithoutTypeChecking()
        {
            // Arrange
            List<(decimal BaseFare, FareStrategy Strategy)> batch = new List<(decimal, FareStrategy)>
            {
                (100m, new StandardFareStrategy()),
                (100m, new SurgeFareStrategy(1.5m)),
                (200m, new StandardFareStrategy()),
                (200m, new SurgeFareStrategy(2.0m))
            };
            List<decimal> calculatedFares = new List<decimal>();

            // Act
            foreach (var item in batch)
            {
                calculatedFares.Add(item.Strategy.CalculateFare(item.BaseFare));
            }

            // Assert
            Assert.That(calculatedFares, Is.EqualTo(new List<decimal> { 100m, 150m, 200m, 400m }));
        }

        // TC07: Analytics - GetStaleDrivers with normal data and empty list
        [Test]
        public void TC07_GetStaleDrivers_NormalAndEmptyList_ReturnsExpectedResults()
        {
            // Arrange
            IRideSyncAnalytics analytics = new RideSyncAnalyticsImpl();
            List<Driver> drivers = new List<Driver>
            {
                new Driver(1, "Arun", "K", 1, "Online"),
                new Driver(2, "Ravi", "K", 2, "Online")
            };
            DateTime now = DateTime.UtcNow;
            Func<int, DateTime?> lastPing = id => id == 1 ? now.AddSeconds(-30) : now.AddSeconds(-90);

            // Act
            List<Driver> stale = analytics.GetStaleDrivers(drivers, lastPing, TimeSpan.FromSeconds(60));
            List<Driver> emptyResult = analytics.GetStaleDrivers(new List<Driver>(), lastPing, TimeSpan.FromSeconds(60));

            // Assert
            Assert.That(stale, Has.Count.EqualTo(1));
            Assert.That(stale[0].DriverId, Is.EqualTo(2));
            Assert.That(emptyResult, Is.Empty);
        }

        // TC07: Analytics - GetTripCountByZone with normal data and empty list
        [Test]
        public void TC07_GetTripCountByZone_NormalAndEmptyList_ReturnsExpectedCounts()
        {
            // Arrange
            IRideSyncAnalytics analytics = new RideSyncAnalyticsImpl();
            Zone zone1 = new Zone(1, "Zone A", 10m, 20m, 70m, 80m);
            Zone zone2 = new Zone(2, "Zone B", 20m, 30m, 80m, 90m);
            List<Trip> trips = new List<Trip>
            {
                new Trip { TripId = 1, RiderId = 1 },
                new Trip { TripId = 2, RiderId = 2 },
                new Trip { TripId = 3, RiderId = 3 }
            };
            Func<Trip, Zone> zoneLookup = t => t.TripId == 2 ? zone2 : zone1;

            // Act
            Dictionary<int, int> counts = analytics.GetTripCountByZone(trips, zoneLookup);
            Dictionary<int, int> emptyCounts = analytics.GetTripCountByZone(new List<Trip>(), zoneLookup);

            // Assert
            Assert.That(counts[1], Is.EqualTo(2));
            Assert.That(counts[2], Is.EqualTo(1));
            Assert.That(emptyCounts, Is.Empty);
        }

        // TC07: Analytics - GetLowSupplyZones with normal data, empty list, and ties
        [Test]
        public void TC07_GetLowSupplyZones_NormalEmptyAndTies_ReturnsExpectedZones()
        {
            // Arrange
            IRideSyncAnalytics analytics = new RideSyncAnalyticsImpl();
            List<Zone> zones = new List<Zone>
            {
                new Zone(2, "Zone B", 10.95m, 11.05m, 76.05m, 76.20m),
                new Zone(1, "Zone A", 10.95m, 11.05m, 75.95m, 76.05m),
                new Zone(3, "Zone C", 11.05m, 11.20m, 75.95m, 76.05m)
            };
            List<Driver> drivers = new List<Driver>
            {
                new Driver(1, "D1", "L1", 1, "Online"),
                new Driver(2, "D2", "L2", 2, "Online")
            };
            Func<int, (decimal Latitude, decimal Longitude)?> lastLocation = id =>
                id == 1 ? (11.00m, 76.00m) : (11.00m, 76.10m);

            // Act
            List<Zone> lowestTwo = analytics.GetLowSupplyZones(zones, drivers, lastLocation, 2);
            List<Zone> emptyZones = analytics.GetLowSupplyZones(new List<Zone>(), drivers, lastLocation, 2);

            // Assert
            Assert.That(lowestTwo, Has.Count.EqualTo(2));
            Assert.That(lowestTwo[0].ZoneId, Is.EqualTo(3));
            Assert.That(lowestTwo[1].ZoneId, Is.EqualTo(1));
            Assert.That(emptyZones, Is.Empty);
        }

        // TC08: Data-driven - Check driver ping ages of 59, 60 and 61 seconds
        [TestCase(59, false)]
        [TestCase(60, true)]
        [TestCase(61, true)]
        public void TC08_GetStaleDrivers_PingAgeBoundary_MarksOnlyAtOrBeyondLimit(int ageSeconds, bool expectedStale)
        {
            // Arrange
            IRideSyncAnalytics analytics = new RideSyncAnalyticsImpl();
            List<Driver> drivers = new List<Driver>
            {
                new Driver(1, "Arun", "K", 1, "Online")
            };
            Func<int, DateTime?> lastPing = _ => DateTime.UtcNow.AddSeconds(-ageSeconds);

            // Act
            List<Driver> staleDrivers = analytics.GetStaleDrivers(drivers, lastPing, TimeSpan.FromSeconds(60));

            // Assert
            Assert.That(staleDrivers.Count == 1, Is.EqualTo(expectedStale));
        }

        // TC09: Service - Cancel a trip through the service with the dao interface mocked
        [Test]
        public void TC09_CancelTrip_WithMockedDao_CancelsTripAndReleasesClaimedDriver()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "OnTrip");
            mockDao.Trips[10] = new Trip(10, 5, 1, DateTime.UtcNow, DateTime.UtcNow, "Matched", null);
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            service.CancelTrip(10, "Rider requested cancellation");

            // Assert
            Assert.That(mockDao.Trips[10].Status, Is.EqualTo("Cancelled"));
            Assert.That(mockDao.Drivers[1].Status, Is.EqualTo("Online"));
            Assert.That(mockDao.CallLog, Does.Contain(nameof(IRideSyncService.CancelTrip)));
        }

        [Test]
        public void RegisterDriver_ValidDriver_CallsDaoAndStoresDriver()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);
            Driver driver = new Driver(1, "Manoj", "Kumar", 3, "Online");

            // Act
            service.RegisterDriver(driver);

            // Assert
            Assert.That(mockDao.Drivers.ContainsKey(1), Is.True);
            Assert.That(mockDao.CallLog, Does.Contain(nameof(IRideSyncService.RegisterDriver)));
        }

        [Test]
        public void RegisterDriver_NullDriver_ThrowsArgumentNullException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.RegisterDriver(null!);

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void UpdateDriverStatus_InvalidStatus_ThrowsArgumentException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.UpdateDriverStatus(1, "Busy");

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>().With.Message.Contains("Invalid driver status"));
        }

        [TestCase(-91, 76)]
        [TestCase(91, 76)]
        [TestCase(11, -181)]
        [TestCase(11, 181)]
        public void RequestRide_InvalidCoordinates_ThrowsArgumentException(decimal lat, decimal lng)
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.RequestRide(1, lat, lng);

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void ConfirmMatch_ValidTripAndDriver_ConfirmsMatchAndFansOutNotifications()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "OnTrip");
            mockDao.Trips[1] = new Trip(1, 2, 1, DateTime.UtcNow, DateTime.UtcNow, "Matched", null);
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            service.ConfirmMatch(1, 1);

            // Assert
            Assert.That(mockDao.Trips[1].Status, Is.EqualTo("Confirmed"));
            Assert.That(mockDao.CallLog, Does.Contain(nameof(IRideSyncService.ConfirmMatch)));
        }

        [Test]
        public void StartTrip_InvalidTripId_ThrowsArgumentException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.StartTrip(0);

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void CompleteTrip_NegativeFare_ThrowsArgumentException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.CompleteTrip(1, -10m);

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>().With.Message.Contains("negative"));
        }

        [Test]
        public void CancelTrip_EmptyReason_ThrowsArgumentException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.CancelTrip(1, "   ");

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>().With.Message.Contains("reason"));
        }

        [Test]
        public void GetDriversByStatus_ValidAndEmpty_ReturnsMatchingDrivers()
        {
            // Arrange
            IRideSyncAnalytics analytics = new RideSyncAnalyticsImpl();
            List<Driver> drivers = new List<Driver>
            {
                new Driver(1, "A", "B", 1, "Online"),
                new Driver(2, "C", "D", 2, "Offline"),
                new Driver(3, "E", "F", 3, "Online")
            };

            // Act
            List<Driver> online = analytics.GetDriversByStatus(drivers, "Online");
            List<Driver> empty = analytics.GetDriversByStatus(new List<Driver>(), "Online");

            // Assert
            Assert.That(online, Has.Count.EqualTo(2));
            Assert.That(empty, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(6)]
        public void Rating_InvalidStars_ThrowsArgumentException(int stars)
        {
            // Arrange
            Rating rating = new Rating();

            // Act
            Action act = () => rating.Stars = stars;

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>().With.Message.Contains("1 and 5"));
        }

        [TestCase(-95, 76)]
        [TestCase(11, 185)]
        public void LocationPing_InvalidCoordinates_ThrowsArgumentException(decimal lat, decimal lng)
        {
            // Arrange
            LocationPing ping = new LocationPing();

            // Act
            Action act = () => new LocationPing(1, 1, lat, lng, DateTime.UtcNow);

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void GetAllRiders_ReturnsStoredRiders()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Riders[1] = new Rider(1, "Arun", "Kumar", "9876543210");
            mockDao.Riders[2] = new Rider(2, "Priya", "Sharma", "9876543211");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            List<Rider> riders = service.GetAllRiders();

            // Assert
            Assert.That(riders, Has.Count.EqualTo(2));
            Assert.That(riders[0].FirstName, Is.EqualTo("Arun"));
            Assert.That(mockDao.CallLog, Does.Contain(nameof(IRideSyncService.GetAllRiders)));
        }

        [Test]
        public void GetAllDrivers_ReturnsStoredDrivers()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Online");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            List<Driver> drivers = service.GetAllDrivers();

            // Assert
            Assert.That(drivers, Has.Count.EqualTo(1));
            Assert.That(drivers[0].Status, Is.EqualTo("Online"));
            Assert.That(mockDao.CallLog, Does.Contain(nameof(IRideSyncService.GetAllDrivers)));
        }

        [Test]
        public void GetDriverById_ExistingDriver_ReturnsDriverDetails()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Online");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Driver driver = service.GetDriverById(1);

            // Assert
            Assert.That(driver.DriverId, Is.EqualTo(1));
            Assert.That(driver.FirstName, Is.EqualTo("Ramesh"));
            Assert.That(driver.Status, Is.EqualTo("Online"));
        }

        [Test]
        public void GetDriverById_UnknownDriver_ThrowsDriverNotFoundException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.GetDriverById(999);

            // Assert
            Assert.That(act, Throws.TypeOf<DriverNotFoundException>().With.Message.EqualTo("Driver 999 not found."));
        }

        [Test]
        public void GetDriverById_InvalidId_ThrowsArgumentException()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            Action act = () => service.GetDriverById(0);

            // Assert
            Assert.That(act, Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void GetAllTrips_ReturnsStoredTrips()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Trips[1] = new Trip(1, 10, null, DateTime.UtcNow, null, "Requested", null);
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            List<Trip> trips = service.GetAllTrips();

            // Assert
            Assert.That(trips, Has.Count.EqualTo(1));
            Assert.That(trips[0].Status, Is.EqualTo("Requested"));
            Assert.That(mockDao.CallLog, Does.Contain(nameof(IRideSyncService.GetAllTrips)));
        }

        [Test]
        public void ManageRider_CreateUpdateDelete_WorksEndToEnd()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act - Create
            int riderId = service.CreateRider(new Rider(0, "Arun", "Kumar", "9876543210"));
            Rider created = service.GetRiderById(riderId);

            // Assert - Create
            Assert.That(created.FirstName, Is.EqualTo("Arun"));
            Assert.That(created.Phone, Is.EqualTo("9876543210"));

            // Act - Update
            service.UpdateRider(new Rider(riderId, "Arun", "Prakash", "9998887776"));
            Rider updated = service.GetRiderById(riderId);

            // Assert - Update
            Assert.That(updated.LastName, Is.EqualTo("Prakash"));
            Assert.That(updated.Phone, Is.EqualTo("9998887776"));

            // Act - Delete
            service.DeleteRider(riderId);

            // Assert - Delete
            Assert.That(mockDao.Riders.ContainsKey(riderId), Is.False);
        }

        [Test]
        public void DeleteDriver_ExistingAndUnknown_BehavesAsExpected()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Offline");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            service.DeleteDriver(1);

            // Assert
            Assert.That(mockDao.Drivers.ContainsKey(1), Is.False);
            Assert.That(() => service.DeleteDriver(999), Throws.TypeOf<DriverNotFoundException>());
        }

        [Test]
        public async Task LiveDashboard_ConcurrentFetch_ReturnsOnlyRequestedRidersAndOnlineDrivers()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Riders[1] = new Rider(1, "Arun", "Kumar", "9876543210");
            mockDao.Riders[2] = new Rider(2, "Priya", "Sharma", "9876543211");
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Online");
            mockDao.Drivers[2] = new Driver(2, "Suresh", "Raj", 2, "Offline");
            mockDao.Drivers[3] = new Driver(3, "Manoj", "Kumar", 3, "OnTrip");

            IRideSyncService service = new RideSyncServiceImpl(mockDao);
            service.RequestRide(1, 11.01m, 76.01m);

            // Act
            Task<List<Rider>> ridersTask = service.GetRequestedRidersAsync();
            Task<List<Driver>> driversTask = service.GetOnlineDriversAsync();
            await Task.WhenAll(ridersTask, driversTask);

            List<Rider> requestedRiders = await ridersTask;
            List<Driver> onlineDrivers = await driversTask;

            // Assert
            Assert.That(requestedRiders, Has.Count.EqualTo(1));
            Assert.That(requestedRiders[0].RiderId, Is.EqualTo(1));
            Assert.That(onlineDrivers, Has.Count.EqualTo(1));
            Assert.That(onlineDrivers[0].DriverId, Is.EqualTo(1));
        }

        [Test]
        public void ManageVehicle_CreateUpdateDelete_WorksEndToEnd()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act - Create
            int vehicleId = service.CreateVehicle(new Vehicle(0, "TN38XY1234", "Hyundai i20"));
            Vehicle created = service.GetVehicleById(vehicleId);

            // Assert - Create
            Assert.That(created.PlateNumber, Is.EqualTo("TN38XY1234"));
            Assert.That(created.Model, Is.EqualTo("Hyundai i20"));

            // Act - GetAll & Update
            List<Vehicle> all = service.GetAllVehicles();
            service.UpdateVehicle(new Vehicle(vehicleId, "TN38XY9999", "Honda City"));
            Vehicle updated = service.GetVehicleById(vehicleId);

            // Assert - GetAll & Update
            Assert.That(all, Has.Count.EqualTo(1));
            Assert.That(updated.PlateNumber, Is.EqualTo("TN38XY9999"));
            Assert.That(updated.Model, Is.EqualTo("Honda City"));

            // Act - Delete
            service.DeleteVehicle(vehicleId);

            // Assert - Delete
            Assert.That(mockDao.Vehicles.ContainsKey(vehicleId), Is.False);
            Assert.That(() => service.GetVehicleById(vehicleId), Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void RideMatchingWorkflow_RegionLookupSelectDriverConfirmAndStart_Succeeds()
        {
            // Arrange
            MockRideSyncDao mockDao = new MockRideSyncDao();
            mockDao.Drivers[1] = new Driver(1, "Ramesh", "Kumar", 1, "Online");
            mockDao.Drivers[2] = new Driver(2, "Suresh", "Raj", 2, "Offline");
            mockDao.Drivers[3] = new Driver(3, "Manoj", "Kumar", 3, "Online");
            IRideSyncService service = new RideSyncServiceImpl(mockDao);

            // Act
            int tripId = service.RequestRide(101, 11.01m, 76.01m);
            List<Driver> available = service.GetAvailableDriversInRegion(11.01m, 76.01m);
            service.MatchDriver(tripId, available[1].DriverId);
            service.ConfirmMatch(tripId, available[1].DriverId);
            service.StartTrip(tripId);

            // Assert
            Assert.That(available.Select(d => d.DriverId), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(mockDao.Trips[tripId].DriverId, Is.EqualTo(3));
            Assert.That(mockDao.Trips[tripId].Status, Is.EqualTo("InProgress"));
            Assert.That(mockDao.Drivers[3].Status, Is.EqualTo("OnTrip"));
        }

        [Test]
        public void CompleteTrip_AutoCalculatedFare_UsesStandardAndSurgeStrategies()
        {
            // Arrange - Standard (>= 3 online drivers)
            MockRideSyncDao standardDao = new MockRideSyncDao();
            standardDao.Drivers[1] = new Driver(1, "D1", "L1", 1, "OnTrip");
            standardDao.Drivers[2] = new Driver(2, "D2", "L2", 2, "Online");
            standardDao.Drivers[3] = new Driver(3, "D3", "L3", 3, "Online");
            standardDao.Drivers[4] = new Driver(4, "D4", "L4", 4, "Online");
            standardDao.Trips[10] = new Trip(10, 1, 1, DateTime.UtcNow.AddSeconds(-30), DateTime.UtcNow.AddSeconds(-20), "InProgress", null);
            IRideSyncService standardService = new RideSyncServiceImpl(standardDao);

            // Arrange - Surge (< 3 online drivers)
            MockRideSyncDao surgeDao = new MockRideSyncDao();
            surgeDao.Drivers[1] = new Driver(1, "D1", "L1", 1, "OnTrip");
            surgeDao.Drivers[2] = new Driver(2, "D2", "L2", 2, "Online");
            surgeDao.Trips[20] = new Trip(20, 1, 1, DateTime.UtcNow.AddSeconds(-30), DateTime.UtcNow.AddSeconds(-20), "InProgress", null);
            IRideSyncService surgeService = new RideSyncServiceImpl(surgeDao);

            // Act
            decimal standardFare = standardService.CompleteTrip(10);
            decimal surgeFare = surgeService.CompleteTrip(20);

            // Assert
            Assert.That(standardFare, Is.EqualTo(60.00m));
            Assert.That(surgeFare, Is.EqualTo(90.00m));
            Assert.That(standardDao.Trips[10].Status, Is.EqualTo("Completed"));
            Assert.That(surgeDao.Trips[20].Status, Is.EqualTo("Completed"));
        }
    }
}
