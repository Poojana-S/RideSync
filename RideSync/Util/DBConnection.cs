
using Microsoft.Data.SqlClient;

namespace RideSync.Util
{
    internal class DBConnection
    {
        private static SqlConnection? connection;

        public static SqlConnection GetConnection()
        {
            if (connection == null)
            {
                string connectionString = PropertyUtil.GetPropertyString();
                connection = new SqlConnection(connectionString);
            }

            return connection;
        }
    }
}
