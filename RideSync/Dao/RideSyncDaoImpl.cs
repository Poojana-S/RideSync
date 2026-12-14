using System.Collections.Concurrent;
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

        private const string HaversineRadiusCondition = """
            (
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
            """;

        public List<Driver> GetAvailableDriversInRegion(decimal lat, decimal lng)
        {
            List<Driver> drivers = new List<Driver>();
            string sql = $"""
                SELECT D.DriverId, D.FirstName, D.LastName, D.VehicleId, D.Status
                FROM Drivers D
                CROSS APPLY
                (
                    SELECT TOP 1 LP.Latitude, LP.Longitude
                    FROM LocationPing LP
                    WHERE LP.DriverId = D.DriverId
                    ORDER BY LP.RecordedAt DESC, LP.PingId DESC
                ) LP
                WHERE D.Status = 'Online'
                AND {HaversineRadiusCondition}
                ORDER BY
                    POWER(CAST(LP.Latitude AS FLOAT) - CAST(@Latitude AS FLOAT), 2)
                    + POWER(CAST(LP.Longitude AS FLOAT) - CAST(@Longitude AS FLOAT), 2)
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Latitude", lat);
                command.Parameters.AddWithValue("@Longitude", lng);
                command.Parameters.AddWithValue("@SearchRadiusKm", SearchRadiusKm);
                using SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    drivers.Add(new Driver(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        reader.GetString(4)));
                }
                return drivers;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving available drivers in region.", ex);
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
            return MatchTripCore(tripId, null);
        }

        public void MatchDriver(int tripId, int driverId)
        {
            MatchTripCore(tripId, driverId);
        }

        private int MatchTripCore(int tripId, int? requestedDriverId)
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

                    string driverFilter = requestedDriverId.HasValue ? "AND D.DriverId = @RequestedDriverId" : string.Empty;
                    sql = $"""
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
                        {driverFilter}
                        AND {HaversineRadiusCondition}
                        ORDER BY
                            POWER(CAST(LP.Latitude AS FLOAT) - CAST(@Latitude AS FLOAT), 2)
                            + POWER(CAST(LP.Longitude AS FLOAT) - CAST(@Longitude AS FLOAT), 2)
                        """;
                    int driverId;
                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@Latitude", pickup.Latitude);
                        command.Parameters.AddWithValue("@Longitude", pickup.Longitude);
                        command.Parameters.AddWithValue("@SearchRadiusKm", SearchRadiusKm);
                        if (requestedDriverId.HasValue)
                        {
                            command.Parameters.AddWithValue("@RequestedDriverId", requestedDriverId.Value);
                        }
                        object? result = command.ExecuteScalar();
                        if (result == null || result == DBNull.Value)
                        {
                            throw new NoDriversAvailableException(requestedDriverId.HasValue
                                ? $"Driver {requestedDriverId.Value} is not available within the configured search radius."
                                : "No available driver found within the configured search radius.");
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

        public List<Rider> GetAllRiders()
        {
            List<Rider> riders = new List<Rider>();
            string sql = """
                SELECT RiderId, FirstName, LastName, Phone
                FROM Riders
                ORDER BY RiderId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                using SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    riders.Add(new Rider(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3)));
                }
                return riders;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving riders.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public List<Driver> GetAllDrivers()
        {
            List<Driver> drivers = new List<Driver>();
            string sql = """
                SELECT DriverId, FirstName, LastName, VehicleId, Status
                FROM Drivers
                ORDER BY DriverId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                using SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    drivers.Add(new Driver(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        reader.GetString(4)));
                }
                return drivers;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving drivers.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public Driver GetDriverById(int driverId)
        {
            string sql = """
                SELECT DriverId, FirstName, LastName, VehicleId, Status
                FROM Drivers
                WHERE DriverId = @DriverId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@DriverId", driverId);
                using SqlDataReader reader = command.ExecuteReader();
                if (!reader.Read())
                {
                    throw new DriverNotFoundException($"Driver {driverId} not found.");
                }
                return new Driver(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    reader.GetString(4));
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving driver.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public List<Trip> GetAllTrips()
        {
            List<Trip> trips = new List<Trip>();
            string sql = """
                SELECT TripId, RiderId, DriverId, RequestedAt, MatchedAt, Status, Fare
                FROM Trips
                ORDER BY TripId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                using SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    trips.Add(new Trip(
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        reader.GetDateTime(3),
                        reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                        reader.GetString(5),
                        reader.IsDBNull(6) ? null : reader.GetDecimal(6)));
                }
                return trips;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving trips.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public int CreateRider(Rider rider)
        {
            string sql = """
                INSERT INTO Riders(FirstName, LastName, Phone)
                OUTPUT INSERTED.RiderId
                VALUES(@FirstName, @LastName, @Phone)
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@FirstName", rider.FirstName);
                command.Parameters.AddWithValue("@LastName", rider.LastName);
                command.Parameters.AddWithValue("@Phone", rider.Phone);
                return Convert.ToInt32(command.ExecuteScalar());
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while creating rider.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public Rider GetRiderById(int riderId)
        {
            string sql = """
                SELECT RiderId, FirstName, LastName, Phone
                FROM Riders
                WHERE RiderId = @RiderId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@RiderId", riderId);
                using SqlDataReader reader = command.ExecuteReader();
                if (!reader.Read())
                {
                    throw new InvalidOperationException($"Rider {riderId} not found.");
                }
                return new Rider(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3));
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving rider.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void UpdateRider(Rider rider)
        {
            string sql = """
                UPDATE Riders
                SET FirstName = @FirstName,
                    LastName = @LastName,
                    Phone = @Phone
                WHERE RiderId = @RiderId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@RiderId", rider.RiderId);
                command.Parameters.AddWithValue("@FirstName", rider.FirstName);
                command.Parameters.AddWithValue("@LastName", rider.LastName);
                command.Parameters.AddWithValue("@Phone", rider.Phone);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new InvalidOperationException($"Rider {rider.RiderId} not found.");
                }
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while updating rider.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void DeleteRider(int riderId)
        {
            string sql = """
                DELETE FROM Riders
                WHERE RiderId = @RiderId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@RiderId", riderId);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new InvalidOperationException($"Rider {riderId} not found.");
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new InvalidOperationException("Cannot delete rider because existing trips reference this rider.", ex);
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while deleting rider.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void DeleteDriver(int driverId)
        {
            string sql = """
                DELETE FROM Drivers
                WHERE DriverId = @DriverId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@DriverId", driverId);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new DriverNotFoundException($"Driver {driverId} not found.");
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new InvalidOperationException("Cannot delete driver because existing trips or location pings reference this driver.", ex);
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while deleting driver.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public async Task<List<Rider>> GetRequestedRidersAsync()
        {
            List<Rider> riders = new List<Rider>();
            string sql = """
                SELECT DISTINCT R.RiderId, R.FirstName, R.LastName, R.Phone
                FROM Riders R
                INNER JOIN Trips T ON R.RiderId = T.RiderId
                WHERE T.Status = 'Requested'
                ORDER BY R.RiderId
                """;
            try
            {
                // Use an independent connection so concurrent dashboard queries do not share the static connection.
                using SqlConnection conn = new SqlConnection(PropertyUtil.GetPropertyString());
                await conn.OpenAsync();
                using SqlCommand command = new SqlCommand(sql, conn);
                using SqlDataReader reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    riders.Add(new Rider(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3)));
                }
                return riders;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving requested riders.", ex);
            }
        }

        public async Task<List<Driver>> GetOnlineDriversAsync()
        {
            List<Driver> drivers = new List<Driver>();
            string sql = """
                SELECT DriverId, FirstName, LastName, VehicleId, Status
                FROM Drivers
                WHERE Status = 'Online'
                ORDER BY DriverId
                """;
            try
            {
                // Use an independent connection so concurrent dashboard queries do not share the static connection.
                using SqlConnection conn = new SqlConnection(PropertyUtil.GetPropertyString());
                await conn.OpenAsync();
                using SqlCommand command = new SqlCommand(sql, conn);
                using SqlDataReader reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    drivers.Add(new Driver(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        reader.GetString(4)));
                }
                return drivers;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving online drivers.", ex);
            }
        }

        public int CreateVehicle(Vehicle vehicle)
        {
            string sql = """
                INSERT INTO Vehicles(PlateNumber, Model)
                OUTPUT INSERTED.VehicleId
                VALUES(@PlateNumber, @Model)
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@PlateNumber", vehicle.PlateNumber);
                command.Parameters.AddWithValue("@Model", vehicle.Model);
                return Convert.ToInt32(command.ExecuteScalar());
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new InvalidOperationException($"A vehicle with plate number '{vehicle.PlateNumber}' already exists.", ex);
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while creating vehicle.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public List<Vehicle> GetAllVehicles()
        {
            List<Vehicle> vehicles = new List<Vehicle>();
            string sql = """
                SELECT VehicleId, PlateNumber, Model
                FROM Vehicles
                ORDER BY VehicleId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                using SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    vehicles.Add(new Vehicle(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2)));
                }
                return vehicles;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving vehicles.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public Vehicle GetVehicleById(int vehicleId)
        {
            string sql = """
                SELECT VehicleId, PlateNumber, Model
                FROM Vehicles
                WHERE VehicleId = @VehicleId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@VehicleId", vehicleId);
                using SqlDataReader reader = command.ExecuteReader();
                if (!reader.Read())
                {
                    throw new InvalidOperationException($"Vehicle {vehicleId} not found.");
                }
                return new Vehicle(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2));
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while retrieving vehicle.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void UpdateVehicle(Vehicle vehicle)
        {
            string sql = """
                UPDATE Vehicles
                SET PlateNumber = @PlateNumber,
                    Model = @Model
                WHERE VehicleId = @VehicleId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@VehicleId", vehicle.VehicleId);
                command.Parameters.AddWithValue("@PlateNumber", vehicle.PlateNumber);
                command.Parameters.AddWithValue("@Model", vehicle.Model);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new InvalidOperationException($"Vehicle {vehicle.VehicleId} not found.");
                }
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new InvalidOperationException($"A vehicle with plate number '{vehicle.PlateNumber}' already exists.", ex);
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while updating vehicle.", ex);
            }
            finally
            {
                if (connection.State != System.Data.ConnectionState.Closed)
                {
                    connection.Close();
                }
            }
        }

        public void DeleteVehicle(int vehicleId)
        {
            string sql = """
                DELETE FROM Vehicles
                WHERE VehicleId = @VehicleId
                """;
            try
            {
                connection.Open();
                using SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@VehicleId", vehicleId);
                int rows = command.ExecuteNonQuery();
                if (rows == 0)
                {
                    throw new InvalidOperationException($"Vehicle {vehicleId} not found.");
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new InvalidOperationException("Cannot delete vehicle because a driver is assigned to this vehicle.", ex);
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException("Database error while deleting vehicle.", ex);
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
