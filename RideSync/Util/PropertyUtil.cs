using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace RideSync.Util
{
    public class PropertyUtil
    {
        public static string GetPropertyString()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

            string connectionString = configuration.GetConnectionString("RideSyncDB");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new Exception("Connection String is not found");
            }
            return connectionString;
        }
    }


}
