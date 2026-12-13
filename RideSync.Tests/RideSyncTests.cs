using System.Diagnostics;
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
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.01m, 76.01m, DateTime.UtcNow, "Online");
            int tripId = pipeline.RequestRide(101, 11.015m, 76.015m);

            // Act
            int matchedDriverId = pipeline.MatchDriver(tripId);

            // Assert
            Assert.That(matchedDriverId, Is.EqualTo(1));
        }

        // TC02: Matching - Request a ride with no available driver inside the search radius
        [Test]
        public void TC02_MatchDriver_NoDriverInsideSearchRadius_ThrowsNoDriversAvailableException()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.01m, 76.01m, DateTime.UtcNow, "Online");
            int tripId = pipeline.RequestRide(101, 20.00m, 100.00m);

            // Act
            Action act = () => pipeline.MatchDriver(tripId);

            // Assert
            Assert.That(act, Throws.TypeOf<NoDriversAvailableException>().With.Message.Contains("search radius"));
        }

        // Custom exception negative check: valid nearby driver does not raise NoDriversAvailableException
        [Test]
        public void MatchDriver_ValidDriverInsideRadius_DoesNotThrowNoDriversAvailableException()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.02m, 76.02m, DateTime.UtcNow, "Online");
            int tripId = pipeline.RequestRide(101, 11.021m, 76.021m);

            // Act
            Action act = () => pipeline.MatchDriver(tripId);

            // Assert
            Assert.That(act, Throws.Nothing);
        }

        // TC03: Staleness - A driver sends no ping for 60 seconds
        [Test]
        public void TC03_SweepStaleDrivers_DriverNoPingFor60Seconds_MarksDriverOffline()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            DateTime now = DateTime.UtcNow;
            pipeline.UpdateDriverPingAndStatus(1, 11.01m, 76.01m, now.AddSeconds(-60), "Online");

            // Act
            int markedOffline = pipeline.SweepStaleDrivers(now);
            int tripId = pipeline.RequestRide(101, 11.01m, 76.01m);
            Action matchAct = () => pipeline.MatchDriver(tripId);

            // Assert
            Assert.That(markedOffline, Is.EqualTo(1));
            Assert.That(matchAct, Throws.TypeOf<NoDriversAvailableException>());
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

        // TC05: Concurrency - Two simultaneous match requests for the same last nearby driver
        [Test]
        public async Task TC05_MatchDriver_TwoSimultaneousRequestsForLastDriver_OnlyOneClaimSucceeds()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.01m, 76.01m, DateTime.UtcNow, "Online");
            int trip1 = pipeline.RequestRide(101, 11.01m, 76.01m);
            int trip2 = pipeline.RequestRide(102, 11.01m, 76.01m);
            int successes = 0;
            int noDriverFailures = 0;

            // Act
            Task t1 = Task.Run(() =>
            {
                try
                {
                    pipeline.MatchDriver(trip1);
                    Interlocked.Increment(ref successes);
                }
                catch (NoDriversAvailableException)
                {
                    Interlocked.Increment(ref noDriverFailures);
                }
            });
            Task t2 = Task.Run(() =>
            {
                try
                {
                    pipeline.MatchDriver(trip2);
                    Interlocked.Increment(ref successes);
                }
                catch (NoDriversAvailableException)
                {
                    Interlocked.Increment(ref noDriverFailures);
                }
            });
            await Task.WhenAll(t1, t2);

            // Assert
            Assert.That(successes, Is.EqualTo(1));
            Assert.That(noDriverFailures, Is.EqualTo(1));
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

        // TC10: Latency - Run 200 concurrent ride requests against 500 simulated online drivers
        [Test]
        public async Task TC10_Pipeline_200ConcurrentRequestsAgainst500Drivers_ConfirmsAllWithin3Seconds()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.InitializeSimulatedDrivers(500);
            List<Task<int>> matchTasks = new List<Task<int>>(200);
            Stopwatch stopwatch = Stopwatch.StartNew();

            // Act
            for (int i = 1; i <= 200; i++)
            {
                decimal lat = 11.00m + (i % 4) * 0.03m;
                decimal lng = 76.00m + (i % 4) * 0.03m;
                int riderId = i;
                matchTasks.Add(pipeline.RequestAndConfirmRideAsync(riderId, lat, lng));
            }
            int[] assignedDriverIds = await Task.WhenAll(matchTasks);
            stopwatch.Stop();

            // Assert
            Assert.That(assignedDriverIds.Length, Is.EqualTo(200));
            Assert.That(assignedDriverIds.Distinct().Count(), Is.EqualTo(200));
            Assert.That(pipeline.MatchesCompleted, Is.EqualTo(200));
            Assert.That(stopwatch.Elapsed.TotalSeconds, Is.LessThan(3.0));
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

        [Test]
        public async Task ComputeZoneSupplyAsync_MultipleZones_AggregatesConcurrently()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.00m, 76.00m, DateTime.UtcNow, "Online");
            pipeline.UpdateDriverPingAndStatus(2, 11.00m, 76.10m, DateTime.UtcNow, "Online");
            pipeline.UpdateDriverPingAndStatus(3, 11.10m, 76.00m, DateTime.UtcNow, "Offline");

            // Act
            Dictionary<int, int> supply = await pipeline.ComputeZoneSupplyAsync();

            // Assert
            Assert.That(supply[1], Is.EqualTo(1));
            Assert.That(supply[2], Is.EqualTo(1));
            Assert.That(supply[3], Is.EqualTo(0));
            Assert.That(supply[4], Is.EqualTo(0));
        }

        [Test]
        public async Task ConfirmMatchAsync_ValidMatch_RecordsMetricsAndFanOutNotifications()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.00m, 76.00m, DateTime.UtcNow, "Online");
            int tripId = pipeline.RequestRide(10, 11.00m, 76.00m);
            int driverId = pipeline.MatchDriver(tripId);

            // Act
            await pipeline.ConfirmMatchAsync(tripId, driverId);

            // Assert
            Assert.That(pipeline.MatchesCompleted, Is.EqualTo(1));
            Assert.That(pipeline.NotificationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task ReassignTripAsync_MatchRejected_ReleasesPreviousDriverAndClaimsNewDriver()
        {
            // Arrange
            using RideSyncPipeline pipeline = new RideSyncPipeline();
            pipeline.UpdateDriverPingAndStatus(1, 11.00m, 76.00m, DateTime.UtcNow, "Online");
            pipeline.UpdateDriverPingAndStatus(2, 11.01m, 76.01m, DateTime.UtcNow, "Online");
            int tripId = pipeline.RequestRide(10, 11.00m, 76.00m);
            int firstDriverId = pipeline.MatchDriver(tripId);

            // Act
            int reassignedDriverId = await pipeline.ReassignTripAsync(tripId);

            // Assert
            Assert.That(firstDriverId, Is.EqualTo(1));
            Assert.That(reassignedDriverId, Is.EqualTo(2));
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
    }
}
