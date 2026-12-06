using Microsoft.Data.SqlClient;
using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Util;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;


namespace RideSync.Dao
{
    public class RideSyncServiceImpl : IRideSyncService
    {
        public void RegisterDriver(Driver driver)
        {
            if (driver == null)
            {
                throw new ArgumentNullException(nameof(driver));
            }

            if (string.IsNullOrWhiteSpace(driver.FirstName) ||
                (string.IsNullOrWhiteSpace(driver.LastName)))
            {
                throw new ArgumentException("Driver first name and last name are required.");
            }

            string status = string.IsNullOrWhiteSpace(driver.Status) ? "Offline" : driver.Status;

            if (status != "Online" && status != "Offline" && status != "OnTrip")
            {
                throw new ArgumentException("Invalid driver status");
            }

            using SqlConnection connection = DBConnection.GetConnection();
            string sql = """
                Insert into Drivers(FirstName, LastName, VehicleId, Status)
                values(@FirstName, @LastName, @VehicleId, @Status)
                """;
            using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@FirstName", driver.FirstName);
            command.Parameters.AddWithValue("@LastName", driver.LastName);
            command.Parameters.AddWithValue("@VehicleId",
                driver.VehicleId.HasValue ? driver.VehicleId.Value : DBNull.Value);
            command.Parameters.AddWithValue("@Status", status);
            connection.Open();
            command.ExecuteNonQuery();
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

            using SqlConnection connection = DBConnection.GetConnection();
            string sql = """
                UPDATE Drivers SET Status = @Status WHERE DriverId = @DriverId
                """;
            using SqlCommand commmand = new SqlCommand(sql, connection);
            commmand.Parameters.AddWithValue("@Status", status);
            commmand.Parameters.AddWithValue("@DriverId", driverId);
            connection.Open();

            int rows = commmand.ExecuteNonQuery();
            if (rows == 0)
            {
                throw new DriverNotFoundException("Driver not found.");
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

            using SqlConnection connection = DBConnection.GetConnection();

            string sql = """
                INSERT INTO Trips(RiderId, PickupLatitude, PickupLongitude, Status)
                OUTPUT INSERTED.TripId
                VALUES (@RiderId, @Latitude, @Longitude, 'Requested')
                """;

            using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@RiderId", riderId);
            command.Parameters.AddWithValue("@Latitude", lat);
            command.Parameters.AddWithValue("@Longitude", lng);
            connection.Open();

            int tripId = Convert.ToInt32(command.ExecuteScalar());
            return tripId;
        }

        public int MatchDriver(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID");
            }

            using SqlConnection connection = DBConnection.GetConnection();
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

        public void ConfirmMatch(int tripId, int driverId)
        {
            if (tripId <= 0 || driverId <= 0)
            {
                throw new ArgumentException("Invalid Trip ID or Driver ID.");
            }

            using SqlConnection connection = DBConnection.GetConnection();

            string sql = """
                UPDATE Trips
                SET Status = 'Confirmed'
                WHERE TripId = @TripId
                AND DriverId = @DriverId
                AND Status = 'Matched'
                """;
            using SqlCommand command = new SqlCommand(sql, connection);

            command.Parameters.AddWithValue("@TripId", tripId);
            command.Parameters.AddWithValue("@DriverId", driverId);

            connection.Open();

            int rows = command.ExecuteNonQuery();
            if (rows == 0)
            {
                throw new InvalidOperationException("Trip not found, driver mismatch, or trip is not in Matched status.");
            }
        }

        public void StartTrip(int tripId)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip Id.");
            }

            using SqlConnection connection = DBConnection.GetConnection();
            string sql = """
                UPDATE Trips
                SET Status = 'InProgress'
                WHERE TripId = @TripId
                AND Status = 'Confirmed'
                AND DriverId IS NOT NULL
                """;
            using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@TripId", tripId);
            connection.Open();
            int rows = command.ExecuteNonQuery();
            if (rows == 0)
            {
                throw new InvalidOperationException("Trip not found, no driver assigned, or trip is not in Confirmed status.");
            }
        }

        public void CompleteTrip(int tripId, decimal fare)
        {
            if (tripId <= 0)
            {
                throw new ArgumentException("Invalid Trip Id");
            }

            if (fare < 0)
            {
                throw new ArgumentException("Fate cannot be negative");
            }

            using SqlConnection connection = DBConnection.GetConnection();

            connection.Open();

            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                string sql = """
                    SELECT DriverId
                    FROM Trips
                    WHERE TripId = @TripId
                    AND Status = 'InProgress'
                    """;
                int driverId;
                using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@TripId", tripId);
                    object result = command.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                    {
                        throw new InvalidOperationException("Trip not found or trip is npot in progress");
                    }
                    driverId = Convert.ToInt32(result);
                }
                sql = """
                    UPDATE Trips
                    SET Status = 'Completed',
                        Fare = @Fare
                    WHERE TripId = @TripId
                    AND Status = 'InProgress'
                    """;
                using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@Fare", fare);
                    command.Parameters.AddWithValue("@TripId", tripId);
                    int rows = command.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        throw new InvalidOperationException("Trip completion failed.");
                    }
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
                        throw new InvalidOperationException("Driver status update failed");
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

            using SqlConnection connection = DBConnection.GetConnection();
            connection.Open();
            using SqlTransaction transaction = connection.BeginTransaction();
            try
            {
                string sql = """
                    SELECT DriverId
                    FROM Trips
                    WHERE TripId = @TripId
                    AND Status IN ('Requested','Matched','Confirmed')
                    """;
                int? driverId = null;
                using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@TripId", tripId);
                    object result = command.ExecuteScalar();
                    if (result == null)
                    {
                        throw new InvalidOperationException("Trip not found or trip cannot be cancelled.");
                    }

                    if (result != DBNull.Value)
                    {
                        driverId = Convert.ToInt32(result);
                    }
                }

                sql = """
                    UPDATE Trips
                    SET Status = 'Cancelled',
                        CancelReason = @Reason
                    WHERE TripId = @TripId
                    AND Status IN ('Requested','Matched','Confirmed')
                    """;
                using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@TripId", tripId);
                    command.Parameters.AddWithValue("@Reason", reason);
                    int rows = command.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        throw new InvalidOperationException("Trip cancellation failed.");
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
                        command.ExecuteNonQuery();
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

        // Get drivers filtered by their current status - Analytics
        public List<Driver> GetDriverByStatus(IEnumerable<Driver> drivers, string status)
        {
            if (drivers == null)
            {
                throw new ArgumentException(nameof(drivers));
            }

            if (string.IsNullOrWhiteSpace(status))
            {
                throw new ArgumentException("Status cannot be empty");
            }

            return drivers.Where(d => d != null &&
                                    string.Equals(d.Status, status,
                                    StringComparison.OrdinalIgnoreCase)).ToList();
        }

        // Get trip counts for each zone - Analytics
        public Dictionary<int, int> GetTripCountByZone(IEnumerable<Trip> trips, IEnumerable<Zone> zones)
        {
            if (trips == null)
            {
                throw new ArgumentNullException(nameof(trips));
            }

            if (zones == null)
            {
                throw new ArgumentNullException(nameof(zones));
            }

            var result = new Dictionary<int, int>();
            foreach (Zone zone in zones)
            {
                if (zone == null)
                {
                    continue;
                }
                int count = trips.Count(trip =>
                    trip != null &&
                    trip.PickupLatitude.HasValue &&
                    trip.PickupLongitude.HasValue &&
                    zone.ContainsLocation(
                        trip.PickupLatitude.Value,
                        trip.PickupLongitude.Value
                    ));
                result[zone.ZoneId] = count;
            }
            return result;
        }

        // Find drivers whose latest location ping is stale - Analytics
        public List<Driver> GetStaleDrivers(IEnumerable<Driver> drivers, IEnumerable<LocationPing> locationPings, TimeSpan staleAfter)
        {
            if (drivers == null)
            {
                throw new ArgumentException(nameof(drivers));
            }

            if (locationPings == null)
            {
                throw new ArgumentNullException(nameof(locationPings));
            }

            if (staleAfter < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException("Stale duration cannot be negative");
            }

            DateTime cutoffTime = DateTime.Now - staleAfter;

            var latestPings = locationPings.Where(p => p != null)
                .GroupBy(p => p.DriverId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Max(p => p.RecordedAt));

            return drivers.Where(
                driver => driver != null && (!latestPings.ContainsKey(driver.DriverId) ||
                latestPings[driver.DriverId] < cutoffTime)).ToList();
        }

        // Find zones with the lowest online driver supply - Analytics
        public List<(Zone Zone, int OnlineDriverCount)> GetLowSupplyZone(List<Zone> zones, List<Driver> drivers, IEnumerable<LocationPing> locationPings, int topN)
        {
            if (zones == null)
            {
                throw new ArgumentNullException(nameof(zones));
            }

            if (drivers == null)
            {
                throw new ArgumentNullException(nameof(drivers));
            }

            if (locationPings == null)
            {
                throw new ArgumentNullException(nameof(locationPings));
            }

            if (topN <= 0)
            {
                throw new ArgumentException("topN must be greater than 0");
            }

            var latestPings = locationPings.Where(p => p != null)
                .GroupBy(p => p.DriverId)
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderByDescending(
                        p => p.RecordedAt).First());

            var onlineDrivers = drivers
                .Where(d => d != null &&
                        string.Equals(
                            d.Status,
                            "Online",
                            StringComparison.OrdinalIgnoreCase)).ToList();

            var result = zones
                .Where(zone => zone != null)
                .Select(zone =>
                {
                    int count = onlineDrivers.Count(driver =>
                        latestPings.ContainsKey(driver.DriverId) &&
                        zone.ContainsLocation(
                                latestPings[driver.DriverId].Latitude,
                                latestPings[driver.DriverId].Longitude
                            ));
                    return (Zone: zone, OnlineDriverCount: count);
                })
                .OrderBy(item => item.OnlineDriverCount)
                .Take(topN)
                .ToList();
            return result;
        }

    }
}
