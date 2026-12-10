using Microsoft.Data.SqlClient;
using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Util;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace RideSync.Dao
{
    public class RideSyncServiceImpl : IRideSyncService
    {
        private static SqlConnection connection;

        public RideSyncServiceImpl()
        {
            connection = DBConnection.GetConnection();
        }

        public void RegisterDriver(Driver driver)
        {
            if (driver == null)
            {
                throw new ArgumentNullException(nameof(driver));
            }
            if (string.IsNullOrWhiteSpace(driver.FirstName) ||
                string.IsNullOrWhiteSpace(driver.LastName))
            {
                throw new ArgumentException("Driver first name and last name are required.");
            }
            string status = string.IsNullOrWhiteSpace(driver.Status) ? "Offline" : driver.Status;
            if (status != "Online" && status != "Offline" && status != "OnTrip")
            {
                throw new ArgumentException("Invalid driver status");
            }
            string sql = """
                INSERT INTO Drivers(FirstName, LastName, VehicleId, Status)
                VALUES(@FirstName, @LastName, @VehicleId, @Status)
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@FirstName", driver.FirstName);
                command.Parameters.AddWithValue("@LastName", driver.LastName);
                command.Parameters.AddWithValue("@VehicleId",
                    driver.VehicleId.HasValue
                        ? driver.VehicleId.Value
                        : DBNull.Value);
                command.Parameters.AddWithValue("@Status", status);
                command.ExecuteNonQuery();
            }
            finally
            {
                connection.Close();
            }
        }

        public void UpdateDriverStatus(int driverId, string status)
        {
            if (driverId <= 0)
            {
                throw new ArgumentException("Invalid Driver ID");
            }
            if (string.IsNullOrWhiteSpace(status))
            {
                throw new ArgumentException("Status cannot be empty");
            }
            if (status != "Online" && status != "Offline" && status != "OnTrip")
            {
                throw new ArgumentException("Invalid driver status");
            }
            string sql = """
                UPDATE Drivers
                SET Status = @Status
                WHERE DriverId = @DriverId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Status", status);
                command.Parameters.AddWithValue("@DriverId", driverId);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new DriverNotFoundException("Driver not found.");
                }
            }
            finally
            {
                connection.Close();
            }
        }

        public int RequestRide(int riderId, decimal lat, decimal lng)
        {
            if (riderId <= 0)
            {
                throw new ArgumentException("Invalid Rider Id.");
            }
            if (lat < -90 || lat > 90)
            {
                throw new ArgumentException("Invalid latitude");
            }
            if (lng < -180 || lng > 180)
            {
                throw new ArgumentException("Invalid longitude.");
            }
            string sql = """
                INSERT INTO Trips(RiderId, PickupLatitude, PickupLongitude, Status)
                OUTPUT INSERTED.TripId
                VALUES (@RiderId, @Latitude, @Longitude, 'Requested')
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@RiderId", riderId);
                command.Parameters.AddWithValue("@Latitude", lat);
                command.Parameters.AddWithValue("@Longitude", lng);
                int tripId = Convert.ToInt32(command.ExecuteScalar());
                return tripId;
            }
            finally
            {
                connection.Close();
            }
        }

        public int MatchDriver(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID");
            }
            try
            {
                connection.Open();
                using SqlTransaction transaction =
                    connection.BeginTransaction(System.Data.IsolationLevel.Serializable);

                try
                {
                    string sql = """
                        SELECT PickupLatitude, PickupLongitude
                        FROM Trips
                        WHERE TripId = @TripId
                        AND Status = 'Requested'
                        """;
                    decimal latitude;
                    decimal longitude;
                    int driverId;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@TripId", tripId);
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                throw new InvalidOperationException("Trip not found or trip is not in Requested status");
                            }
                            if (reader.IsDBNull(0) || reader.IsDBNull(1))
                            {
                                throw new InvalidOperationException("Pickup location is not available.");
                            }
                            latitude = reader.GetDecimal(0);
                            longitude = reader.GetDecimal(1);
                        }
                    }

                    sql = """
                        SELECT TOP 1 D.DriverId
                        FROM Drivers D
                        WHERE D.Status = 'Online'
                        AND EXISTS
                        (
                            SELECT 1
                            FROM LocationPing LP
                            WHERE LP.DriverId = D.DriverId
                        )
                        ORDER BY
                            POWER(
                                (
                                    SELECT TOP 1 LP.Latitude
                                    FROM LocationPing LP
                                    WHERE LP.DriverId = D.DriverId
                                    ORDER BY LP.RecordedAt DESC, LP.PingId DESC
                                ) - @Latitude, 2
                            )
                            +
                            POWER(
                                (
                                    SELECT TOP 1 LP.Longitude
                                    FROM LocationPing LP
                                    WHERE LP.DriverId = D.DriverId
                                    ORDER BY LP.RecordedAt DESC, LP.PingId DESC
                                ) - @Longitude, 2
                            )
                        """;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@Latitude", latitude);
                        command.Parameters.AddWithValue("@Longitude", longitude);
                        object result = command.ExecuteScalar();
                        if (result == null)
                        {
                            throw new NoDriversAvailableException();
                        }

                        driverId = Convert.ToInt32(result);
                    }
                    sql = """
                        UPDATE Drivers
                        SET Status = 'OnTrip'
                        WHERE DriverId = @DriverId
                        AND Status = 'Online'
                        """;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@DriverId", driverId);
                        int rows = command.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            throw new InvalidOperationException("Driver is no longer available.");
                        }
                    }
                    sql = """
                        UPDATE Trips
                        SET DriverId = @DriverId,
                            MatchedAt = SYSDATETIME(),
                            Status = 'Matched'
                        WHERE TripId = @TripId
                        AND Status = 'Requested'
                        """;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@DriverId", driverId);
                        command.Parameters.AddWithValue("@TripId", tripId);
                        int rows = command.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            throw new InvalidOperationException("Trip matching failed.");
                        }
                    }
                    transaction.Commit();
                    return driverId;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                connection.Close();
            }
        }

        public void ConfirmMatch(int tripId, int driverId)
        {
            if (tripId <= 0 || driverId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID or Driver ID.");
            }
            string sql = """
                UPDATE Trips
                SET Status = 'Confirmed'
                WHERE TripId = @TripId
                AND DriverId = @DriverId
                AND Status = 'Matched'
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@TripId", tripId);
                command.Parameters.AddWithValue("@DriverId", driverId);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new InvalidOperationException("Trip not found, driver mismatch, or trip is not in Matched status.");
                }
            }
            finally
            {
                    connection.Close();
            }
        }

        public void StartTrip(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip Id.");
            }
            string sql = """
                UPDATE Trips
                SET Status = 'InProgress'
                WHERE TripId = @TripId
                AND Status = 'Confirmed'
                AND DriverId IS NOT NULL
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@TripId", tripId);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new InvalidOperationException("Trip not found, no driver assigned, or trip is not in Confirmed status.");
                }
            }
            finally
            {
                connection.Close();
            }
        }

        public void CompleteTrip(int tripId, decimal fare)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID.");
            }
            if (fare < 0)
            {
                throw new ArgumentException("Fare cannot be negative.");
            }
            try
            {
                connection.Open();
                using SqlTransaction transaction = connection.BeginTransaction();
                try
                {
                    string sql = """
                        UPDATE Trips
                        SET Status = 'Completed',
                            Fare = @Fare
                        OUTPUT INSERTED.DriverId
                        WHERE TripId = @TripId
                        AND Status = 'InProgress'
                        """;
                    int driverId;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@TripId", tripId);
                        command.Parameters.AddWithValue("@Fare", fare);
                        object result = command.ExecuteScalar();
                        if (result == null || result == DBNull.Value)
                        {
                            throw new InvalidOperationException("Trip not found or trip is not in progress.");
                        }
                        driverId = Convert.ToInt32(result);
                    }
                    sql = """
                        UPDATE Drivers
                        SET Status = 'Online'
                        WHERE DriverId = @DriverId
                        AND Status = 'OnTrip'
                        """;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@DriverId", driverId);
                        int rows = command.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            throw new InvalidOperationException("Assigned driver could not be released.");
                        }
                    }
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                connection.Close();
            }
        }

        public void CancelTrip(int tripId, string reason)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip Id");
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Cancellation reason is required.");
            }
            try
            {
                connection.Open();
                using SqlTransaction transaction = connection.BeginTransaction();
                try
                {
                    string sql = """
                        UPDATE Trips
                        SET Status = 'Cancelled'
                        OUTPUT DELETED.DriverId
                        WHERE TripId = @TripId
                        AND Status IN ('Requested', 'Matched', 'Confirmed')
                        """;
                    int? driverId = null;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@TripId", tripId);
                        object result = command.ExecuteScalar();
                        if (result == null)
                        {
                            throw new InvalidOperationException(
                                "Trip not found or trip cannot be cancelled.");
                        }
                        if (result != DBNull.Value)
                        {
                            driverId = Convert.ToInt32(result);
                        }
                    }
                    if (driverId.HasValue)
                    {
                        sql = """
                            UPDATE Drivers
                            SET Status = 'Online'
                            WHERE DriverId = @DriverId
                            AND Status = 'OnTrip'
                            """;
                        using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@DriverId", driverId.Value);
                            int rows = command.ExecuteNonQuery();
                            if (rows == 0)
                            {
                                throw new InvalidOperationException(
                                    "Assigned driver could not be released.");
                            }
                        }
                    }
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                connection.Close();
            }
        }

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

        public Dictionary<int, int> GetTripCountByZone(List<Trip> trips,Func<decimal, decimal, Zone> zoneLookup)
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
                if (trip == null ||
                    !trip.PickupLatitude.HasValue ||
                    !trip.PickupLongitude.HasValue)
                {
                    continue;
                }

                Zone zone = zoneLookup(
                    trip.PickupLatitude.Value,
                    trip.PickupLongitude.Value);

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

        public List<Driver> GetStaleDrivers(List<Driver> drivers,Func<int, DateTime?> lastPing,TimeSpan staleAfter)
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

            DateTime currentTime = DateTime.Now;

            foreach (Driver driver in drivers)
            {
                if (driver == null)
                {
                    continue;
                }

                DateTime? lastPingTime = lastPing(driver.DriverId);

                if (!lastPingTime.HasValue ||
                    currentTime - lastPingTime.Value >= staleAfter)
                {
                    staleDrivers.Add(driver);
                }
            }

            return staleDrivers;
        }

        public List<Zone> GetLowSupplyZones(List<Zone> zones,List<Driver> drivers,Func<int, (decimal Latitude, decimal Longitude)?> lastLocation,int topN)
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
                .Take(topN)
                .Select(group => group.First())
                .ToList();
        }


        public async Task RunGpsSimulationAsync(
            CancellationToken cancellationToken)
        {
            Random random = Random.Shared;

            while (!cancellationToken.IsCancellationRequested)
            {
                using SqlConnection gpsConnection =
                    new SqlConnection(PropertyUtil.GetPropertyString());

                await gpsConnection.OpenAsync(cancellationToken);

                List<LocationPing> driverLocations =
                    new List<LocationPing>();

                string selectSql = """
                    SELECT D.DriverId, LP.Latitude, LP.Longitude
                    FROM Drivers D
                    OUTER APPLY
                    (
                        SELECT TOP 1 Latitude, Longitude
                        FROM LocationPing
                        WHERE DriverId = D.DriverId
                        ORDER BY RecordedAt DESC, PingId DESC
                    ) LP
                    WHERE D.Status = 'Online'
                    AND LP.Latitude IS NOT NULL
                    """;

                using (SqlCommand command =
                    new SqlCommand(selectSql, gpsConnection))
                {
                    using SqlDataReader reader =
                        await command.ExecuteReaderAsync(cancellationToken);

                    while (await reader.ReadAsync(cancellationToken))
                    {
                        driverLocations.Add(new LocationPing
                        {
                            DriverId = reader.GetInt32(0),
                            Latitude = reader.GetDecimal(1),
                            Longitude = reader.GetDecimal(2),
                            RecordedAt = DateTime.Now
                        });
                    }
                }

                foreach (LocationPing location in driverLocations)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // Generate small random movements
                    decimal latitudeChange =
                        random.Next(-5, 6) / 100000m;

                    decimal longitudeChange =
                        random.Next(-5, 6) / 100000m;

                    decimal newLatitude = Math.Clamp(
                        location.Latitude + latitudeChange,
                        -90m, 90m);

                    decimal newLongitude = Math.Clamp(
                        location.Longitude + longitudeChange,
                        -180m, 180m);

                    string insertSql = """
                        INSERT INTO LocationPing
                        (DriverId, Latitude, Longitude)
                        VALUES
                        (@DriverId, @Latitude, @Longitude)
                        """;

                    using SqlCommand insertCommand =
                        new SqlCommand(insertSql, gpsConnection);

                    insertCommand.Parameters.AddWithValue(
                        "@DriverId", location.DriverId);

                    insertCommand.Parameters.AddWithValue(
                        "@Latitude", newLatitude);

                    insertCommand.Parameters.AddWithValue(
                        "@Longitude", newLongitude);

                    await insertCommand.ExecuteNonQueryAsync(
                        cancellationToken);
                }

                // Wait for a random interval between 2 and 3 seconds
                int delay = random.Next(2000, 3001);

                await Task.Delay(delay, cancellationToken);
            }
        }

    }
}
