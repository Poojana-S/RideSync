using System.Collections.Concurrent;
using System.Text;
using Microsoft.Data.SqlClient;
using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Util;
namespace RideSync.Dao
{
    public class RideSyncDaoImpl : IRideSyncDao
    {
        private static SqlConnection connection = null!;
        private static readonly ConcurrentDictionary<int, (decimal Latitude, decimal Longitude)> _tripPickupLocations =
            new ConcurrentDictionary<int, (decimal Latitude, decimal Longitude)>();
        private const double SearchRadiusKm = 10.0;

        public RideSyncDaoImpl()
        {
            connection = DBConnection.GetConnection();
        }

        public void RegisterDriver(Driver driver)
        {
            string status = string.IsNullOrWhiteSpace(driver.Status) ? "Offline" : driver.Status;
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while registering driver.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void UpdateDriverStatus(int driverId, string status)
        {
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while updating driver status.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public int RequestRide(int riderId, decimal lat, decimal lng)
        {
            string sql = """
                INSERT INTO Trips(RiderId, Status)
                OUTPUT INSERTED.TripId
                VALUES (@RiderId, 'Requested')
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@RiderId", riderId);
                int tripId = Convert.ToInt32(command.ExecuteScalar());
                _tripPickupLocations[tripId] = (lat, lng);
                return tripId;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while requesting ride.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public int MatchDriver(int tripId)
        {
            try
            {
                connection.Open();
                using SqlTransaction transaction =
                    connection.BeginTransaction(System.Data.IsolationLevel.Serializable);

                try
                {
                    string sql = """
                        SELECT 1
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
                        object? exists = command.ExecuteScalar();
                        if (exists == null || exists == DBNull.Value)
                        {
                            throw new InvalidOperationException("Trip not found or trip is not in Requested status");
                        }
                    }
                    if (!_tripPickupLocations.TryGetValue(tripId, out (decimal Latitude, decimal Longitude) pickup))
                    {
                        throw new InvalidOperationException("Pickup location is not available.");
                    }
                    latitude = pickup.Latitude;
                    longitude = pickup.Longitude;

                    sql = """
                        SELECT TOP 1 D.DriverId
                        FROM Drivers D WITH (UPDLOCK, ROWLOCK)
                        CROSS APPLY
                        (
                            SELECT TOP 1 LP.Latitude, LP.Longitude
                            FROM LocationPing LP
                            WHERE LP.DriverId = D.DriverId
                            ORDER BY LP.RecordedAt DESC, LP.PingId DESC
                        ) LP
                        WHERE D.Status = 'Online'
                        AND (
                            6371.0 * 2.0 * ATN2(
                                SQRT(
                                    POWER(SIN(RADIANS(CAST(LP.Latitude AS FLOAT) - CAST(@Latitude AS FLOAT)) / 2.0), 2) +
                                    COS(RADIANS(CAST(@Latitude AS FLOAT))) * COS(RADIANS(CAST(LP.Latitude AS FLOAT))) *
                                    POWER(SIN(RADIANS(CAST(LP.Longitude AS FLOAT) - CAST(@Longitude AS FLOAT)) / 2.0), 2)
                                ),
                                SQRT(
                                    CASE WHEN 1.0 - (
                                        POWER(SIN(RADIANS(CAST(LP.Latitude AS FLOAT) - CAST(@Latitude AS FLOAT)) / 2.0), 2) +
                                        COS(RADIANS(CAST(@Latitude AS FLOAT))) * COS(RADIANS(CAST(LP.Latitude AS FLOAT))) *
                                        POWER(SIN(RADIANS(CAST(LP.Longitude AS FLOAT) - CAST(@Longitude AS FLOAT)) / 2.0), 2)
                                    ) < 0.0 THEN 0.0 ELSE 1.0 - (
                                        POWER(SIN(RADIANS(CAST(LP.Latitude AS FLOAT) - CAST(@Latitude AS FLOAT)) / 2.0), 2) +
                                        COS(RADIANS(CAST(@Latitude AS FLOAT))) * COS(RADIANS(CAST(LP.Latitude AS FLOAT))) *
                                        POWER(SIN(RADIANS(CAST(LP.Longitude AS FLOAT) - CAST(@Longitude AS FLOAT)) / 2.0), 2)
                                    ) END
                                )
                            )
                        ) <= @SearchRadiusKm
                        ORDER BY
                            POWER(CAST(LP.Latitude AS FLOAT) - CAST(@Latitude AS FLOAT), 2)
                            + POWER(CAST(LP.Longitude AS FLOAT) - CAST(@Longitude AS FLOAT), 2)
                        """;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@Latitude", latitude);
                        command.Parameters.AddWithValue("@Longitude", longitude);
                        command.Parameters.AddWithValue("@SearchRadiusKm", SearchRadiusKm);
                        object? result = command.ExecuteScalar();
                        if (result == null || result == DBNull.Value)
                        {
                            throw new NoDriversAvailableException("No available driver found within the configured search radius.");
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while matching driver.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void ConfirmMatch(int tripId, int driverId)
        {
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while confirming match.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void StartTrip(int tripId)
        {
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while starting trip.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void CompleteTrip(int tripId, decimal fare)
        {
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
                        object? result = command.ExecuteScalar();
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while completing trip.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void CancelTrip(int tripId, string reason)
        {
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
                        object? result = command.ExecuteScalar();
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
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while cancelling trip.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void RecordLocationPingsBatch(List<LocationPing> pings)
        {
            if (pings == null || pings.Count == 0)
            {
                return;
            }

            const int maxBatchSize = 400;

            try
            {
                connection.Open();
                using SqlTransaction transaction = connection.BeginTransaction();
                try
                {
                    for (int offset = 0; offset < pings.Count; offset += maxBatchSize)
                    {
                        int count = Math.Min(maxBatchSize, pings.Count - offset);
                        StringBuilder sqlBuilder = new StringBuilder(
                            "INSERT INTO LocationPing (DriverId, Latitude, Longitude, RecordedAt) VALUES ");
                        using SqlCommand command = new SqlCommand();
                        command.Connection = connection;
                        command.Transaction = transaction;

                        for (int i = 0; i < count; i++)
                        {
                            LocationPing ping = pings[offset + i];
                            if (i > 0)
                            {
                                sqlBuilder.Append(", ");
                            }
                            sqlBuilder.Append($"(@DriverId{i}, @Latitude{i}, @Longitude{i}, @RecordedAt{i})");
                            command.Parameters.AddWithValue($"@DriverId{i}", ping.DriverId);
                            command.Parameters.AddWithValue($"@Latitude{i}", ping.Latitude);
                            command.Parameters.AddWithValue($"@Longitude{i}", ping.Longitude);
                            command.Parameters.AddWithValue($"@RecordedAt{i}",
                                ping.RecordedAt == DateTime.MinValue ? DateTime.Now : ping.RecordedAt);
                        }

                        command.CommandText = sqlBuilder.ToString();
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while recording location ping batch.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void ReassignTrip(int tripId, int newDriverId)
        {
            try
            {
                connection.Open();
                using SqlTransaction transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
                try
                {
                    int? previousDriverId = null;
                    string selectTripSql = """
                        SELECT DriverId
                        FROM Trips
                        WHERE TripId = @TripId
                        AND Status IN ('Requested', 'Matched', 'Confirmed')
                        """;
                    using (SqlCommand command = new SqlCommand(selectTripSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@TripId", tripId);
                        using SqlDataReader reader = command.ExecuteReader();
                        if (!reader.Read())
                        {
                            throw new InvalidOperationException("Trip not found or cannot be reassigned.");
                        }
                        if (!reader.IsDBNull(0))
                        {
                            previousDriverId = reader.GetInt32(0);
                        }
                    }

                    string? newDriverStatus = null;
                    string selectDriverSql = """
                        SELECT Status
                        FROM Drivers WITH (UPDLOCK, ROWLOCK)
                        WHERE DriverId = @DriverId
                        """;
                    using (SqlCommand command = new SqlCommand(selectDriverSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@DriverId", newDriverId);
                        object? result = command.ExecuteScalar();
                        if (result == null || result == DBNull.Value)
                        {
                            throw new DriverNotFoundException($"Driver {newDriverId} not found.");
                        }
                        newDriverStatus = Convert.ToString(result);
                    }

                    if (!string.Equals(newDriverStatus, "Online", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new NoDriversAvailableException($"Driver {newDriverId} is not available (Status: {newDriverStatus}).");
                    }

                    if (previousDriverId.HasValue && previousDriverId.Value != newDriverId)
                    {
                        string releaseSql = """
                            UPDATE Drivers
                            SET Status = 'Online'
                            WHERE DriverId = @PreviousDriverId
                            AND Status = 'OnTrip'
                            """;
                        using SqlCommand command = new SqlCommand(releaseSql, connection, transaction);
                        command.Parameters.AddWithValue("@PreviousDriverId", previousDriverId.Value);
                        command.ExecuteNonQuery();
                    }

                    string claimSql = """
                        UPDATE Drivers
                        SET Status = 'OnTrip'
                        WHERE DriverId = @NewDriverId
                        AND Status = 'Online'
                        """;
                    using (SqlCommand command = new SqlCommand(claimSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@NewDriverId", newDriverId);
                        int rows = command.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            throw new NoDriversAvailableException($"Driver {newDriverId} could not be claimed.");
                        }
                    }

                    string updateTripSql = """
                        UPDATE Trips
                        SET DriverId = @NewDriverId,
                            MatchedAt = SYSDATETIME(),
                            Status = 'Matched'
                        WHERE TripId = @TripId
                        """;
                    using (SqlCommand command = new SqlCommand(updateTripSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@NewDriverId", newDriverId);
                        command.Parameters.AddWithValue("@TripId", tripId);
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while reassigning trip.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

    }
}
