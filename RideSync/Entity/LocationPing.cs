namespace RideSync.Entity
{
    public class LocationPing
    {
        private long _pingId;
        private int _driverId;
        private decimal _latitude;
        private decimal _longitude;
        private DateTime _recordedAt;

        public long PingId
        {
            get
            {
                return _pingId;
            }
            set
            {
                if (value < 0)
                {
                    throw new ArgumentException("Ping ID cannot be negative.");
                }
                _pingId = value;
            }
        }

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

        public decimal Latitude
        {
            get
            {
                return _latitude;
            }
            set
            {
                if (value < -90m || value > 90m)
                {
                    throw new ArgumentException("Latitude must be between -90 and 90.");
                }
                _latitude = value;
            }
        }

        public decimal Longitude
        {
            get
            {
                return _longitude;
            }
            set
            {
                if (value < -180m || value > 180m)
                {
                    throw new ArgumentException("Longitude must be between -180 and 180.");
                }
                _longitude = value;
            }
        }

        public DateTime RecordedAt
        {
            get
            {
                return _recordedAt;
            }
            set
            {
                _recordedAt = value;
            }
        }

        public LocationPing()
        {
            _pingId = 0;
            _driverId = 0;
            _latitude = 0;
            _longitude = 0;
            _recordedAt = DateTime.MinValue;
        }

        public LocationPing(long pingId, int driverId, decimal latitude, decimal longitude, DateTime recordedAt)
        {
            PingId = pingId;
            DriverId = driverId;
            Latitude = latitude;
            Longitude = longitude;
            RecordedAt = recordedAt;
        }
    }
}
