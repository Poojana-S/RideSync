namespace RideSync.Entity
{
    public class Driver
    {
        private int _driverId;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private int? _vehicleId;
        private string _status = "Offline";

        public int DriverId
        {
            get
            {
                return _driverId;
            }
            set
            {
                if (value < 0)
                {
                    throw new ArgumentException("Driver ID cannot be negative.");
                }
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
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("First name is required.");
                }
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
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Last name is required.");
                }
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
                if (value.HasValue && value.Value <= 0)
                {
                    throw new ArgumentException("Vehicle ID must be positive.");
                }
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
                if (value != "Online" && value != "Offline" && value != "OnTrip")
                {
                    throw new ArgumentException("Invalid driver status. Allowed values: Online, Offline, OnTrip.");
                }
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
            DriverId = driverId;
            FirstName = firstName;
            LastName = lastName;
            VehicleId = vehicleId;
            Status = status;
        }
    }
}
