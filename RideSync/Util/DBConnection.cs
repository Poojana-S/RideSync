using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;

namespace RideSync.Util
{
    internal class DBConnection
    {
        public static SqlConnection GetConnection()
        {
            string connectionString = PropertyUtil.GetPropertyString();

            SqlConnection connection = new SqlConnection(connectionString);

            return connection;
        }
    }
}
