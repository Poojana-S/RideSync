namespace RideSync.Entity
{
    public class Zone
    {
        private int _zoneId;
        private string _zoneName = string.Empty;
        private decimal _minLatitude;
        private decimal _maxLatitude;
        private decimal _minLongitude;
        private decimal _maxLongitude;

        public int ZoneId
        {
            get
            {
                return _zoneId;
            }
            set
            {
                if (value < 0)
                {
                    throw new ArgumentException("Zone ID cannot be negative.");
                }
                _zoneId = value;
            }
        }

        public string ZoneName
        {
            get
            {
                return _zoneName;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Zone name is required.");
                }
                _zoneName = value;
            }
        }

        public decimal MinLatitude
        {
            get
            {
                return _minLatitude;
            }
            set
            {
                if (value < -90m || value > 90m)
                {
                    throw new ArgumentException("Min latitude must be between -90 and 90.");
                }
                _minLatitude = value;
            }
        }

        public decimal MaxLatitude
        {
            get
            {
                return _maxLatitude;
            }
            set
            {
                if (value < -90m || value > 90m)
                {
                    throw new ArgumentException("Max latitude must be between -90 and 90.");
                }
                _maxLatitude = value;
            }
        }

        public decimal MinLongitude
        {
            get
            {
                return _minLongitude;
            }
            set
            {
                if (value < -180m || value > 180m)
                {
                    throw new ArgumentException("Min longitude must be between -180 and 180.");
                }
                _minLongitude = value;
            }
        }

        public decimal MaxLongitude
        {
            get
            {
                return _maxLongitude;
            }
            set
            {
                if (value < -180m || value > 180m)
                {
                    throw new ArgumentException("Max longitude must be between -180 and 180.");
                }
                _maxLongitude = value;
            }
        }

        public Zone()
        {
            _zoneId = 0;
            _zoneName = string.Empty;
            _minLatitude = 0;
            _maxLatitude = 0;
            _minLongitude = 0;
            _maxLongitude = 0;
        }

        public Zone(int zoneId, string zoneName, decimal minLatitude, decimal maxLatitude, decimal minLongitude, decimal maxLongitude)
        {
            if (minLatitude > maxLatitude)
            {
                throw new ArgumentException("Min latitude cannot exceed max latitude.");
            }
            if (minLongitude > maxLongitude)
            {
                throw new ArgumentException("Min longitude cannot exceed max longitude.");
            }
            ZoneId = zoneId;
            ZoneName = zoneName;
            MinLatitude = minLatitude;
            MaxLatitude = maxLatitude;
            MinLongitude = minLongitude;
            MaxLongitude = maxLongitude;
        }

        public bool ContainsLocation(decimal latitude, decimal longitude)
        {
            return latitude >= _minLatitude &&
                latitude <= _maxLatitude &&
                longitude >= _minLongitude &&
                longitude <= _maxLongitude;
        }

    }
}
