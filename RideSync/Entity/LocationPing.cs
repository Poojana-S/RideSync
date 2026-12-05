using System;
using System.Collections.Generic;
using System.Text;

namespace RideSync.Entity
{
    internal class LocationPing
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
            _pingId = pingId;
            _driverId = driverId;
            _latitude = latitude;
            _longitude = longitude;
            _recordedAt = recordedAt;
        }
    }
}
