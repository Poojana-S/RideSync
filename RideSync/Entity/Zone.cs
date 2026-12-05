using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RideSync.Entity
{
    public class Zone
    {
        private int _zoneId;
        private string _zoneName;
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
            _zoneId = zoneId;
            _zoneName = zoneName;
            _minLatitude = minLatitude;
            _maxLatitude = maxLatitude;
            _minLongitude = minLongitude;
            _maxLongitude = maxLongitude;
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
