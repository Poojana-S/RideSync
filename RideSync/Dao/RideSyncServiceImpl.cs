using Microsoft.Data.SqlClient;
using RideSync.Entity;
using RideSync.Exceptions;
using RideSync.Util;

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

            if(string.IsNullOrWhiteSpace(driver.FirstName) ||
                (string.IsNullOrWhiteSpace(driver.LastName)))
            {
                throw new ArgumentException("Driver first name and last name are required.");
            }

            string status = string.IsNullOrWhiteSpace(driver.Status) ? "Offline" : driver.Status;

            if(status != "Online" && status != "Offline" && status != "OnTrip")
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
            return 0;
        }

        public int MatchDriver(int tripId)
        {
            return 0;
        }

        public void ConfirmMatch(int tripId, int driverId)
        {

        }

        public void StartTrip(int tripId)
        {

        }

        public void CompleteTrip(int tripId, decimal fare)
        {

        }

        public void CancelTrip(int tripId, string reason)
        {

        }
    }
}
