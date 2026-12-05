using System;
using System.Collections.Generic;
using System.Text;

namespace RideSync.Entity
{
    internal class Trip
    {
        private int _tripId;
        private int _riderId;
        private int? _driverId;
        private DateTime _requestedAt;
        private DateTime? _matchedAt;
        private string _status;
        private decimal? _fare;
        private decimal? _pickupLatitude;
        private decimal? _pickupLongitude;
        private string _cancelReason;

        public int TripId
        {
            get
            {
                return _tripId;
            }
            set
            {
                _tripId = value;
            }
        }

        public int RiderId
        {
            get
            {
                return _riderId;
            }
            set
            {
                _riderId = value;
            }
        }

        public int? DriverId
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

        public DateTime RequestedAt
        {
            get
            {
                return _requestedAt;
            }
            set
            {
                _requestedAt = value;
            }
        }

        public DateTime? MatchedAt
        {
            get
            {
                return _matchedAt;
            }
            set
            {
                _matchedAt = value;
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

        public decimal? Fare
        {
            get
            {
                return _fare;
            }
            set
            {
                _fare = value;
            }
        }

        public decimal? PickupLatitude
        {
            get
            {
                return _pickupLatitude;
            }
            set
            {
                _pickupLatitude = value;
            }
        }

        public decimal? PickupLongitude
        {
            get
            {
                return _pickupLongitude;
            }
            set
            {
                _pickupLongitude = value;
            }
        }

        public string CancelReason
        {
            get
            {
                return _cancelReason;
            }
            set
            {
                _cancelReason = value;
            }
        }

        public Trip()
        {
            _tripId = 0;
            _riderId = 0;
            _driverId = 0;
            _requestedAt = DateTime.Now;
            _matchedAt = null;
            _status = "Requested";
            _fare = null;
            _pickupLatitude = null;
            _pickupLongitude = null;
            _cancelReason = string.Empty;
        }

        public Trip(int tripId, int riderId, int? driverId, DateTime requestedAt, DateTime? matchedAt, string status, decimal? fare)
        {
            _tripId = tripId;
            _riderId = riderId;
            _driverId = driverId;
            _requestedAt = requestedAt;
            _matchedAt = matchedAt;
            _status = status;
            _fare = fare;
        }
    }
}
