using System;
using System.Collections.Generic;
using System.Text;

namespace RideSync.Entity
{
    internal class Driver
    {
        private int _driverId;
        private string _firstName;
        private string _lastName;
        private int? _vehicleId;
        private string _status;

        public int DriverId
        {
            get
            {
                return _driverId;
            }
            set
            {
                _driverId = value;
            }
        }

        public string FirstName
        {
            get
            {
                return _firstName;
            }
            set
            {
                _firstName = value;
            }
        }

        public string LastName
        {
            get
            {
                return _lastName;
            }
            set
            {
                _lastName = value;
            }
        }

        public int? VehicleId
        {
            get
            {
                return _vehicleId;
            }
            set
            {
                _vehicleId = value;
            }
        }

        public string Status
        {
            get
            {
                return _status;
            }
            set
            {
                _status = value;
            }
        }

        public Driver()
        {
            _driverId = 0;
            _firstName = string.Empty;
            _lastName = string.Empty;
            _vehicleId = null;
            _status = "Offline";
        }

        public Driver(int driverId, string firstName, string lastName, int? vehicleId, string status)
        {
            _driverId = driverId;
            _firstName = firstName;
            _lastName = lastName;
            _vehicleId = vehicleId;
            _status = status;
        }
    }
}
