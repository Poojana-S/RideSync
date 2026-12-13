namespace RideSync.Entity
{
    public class Trip
    {
        private int _tripId;
        private int _riderId;
        private int? _driverId;
        private DateTime _requestedAt;
        private DateTime? _matchedAt;
        private string _status = "Requested";
        private decimal? _fare;

        public int TripId
        {
            get
            {
                return _tripId;
            }
            set
            {
                if (value < 0)
                {
                    throw new ArgumentException("Trip ID cannot be negative.");
                }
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
                if (value < 0)
                {
                    throw new ArgumentException("Rider ID cannot be negative.");
                }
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
                if (value.HasValue && value.Value <= 0)
                {
                    throw new ArgumentException("Driver ID must be positive.");
                }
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
                if (value != "Requested" && value != "Matched" && value != "Confirmed" &&
                    value != "InProgress" && value != "Completed" && value != "Cancelled")
                {
                    throw new ArgumentException("Invalid trip status.");
                }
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
                if (value.HasValue && value.Value < 0)
                {
                    throw new ArgumentException("Fare cannot be negative.");
                }
                _fare = value;
            }
        }

        public Trip()
        {
            _tripId = 0;
            _riderId = 0;
            _driverId = null;
            _requestedAt = DateTime.Now;
            _matchedAt = null;
            _status = "Requested";
            _fare = null;
        }

        public Trip(int tripId, int riderId, int? driverId, DateTime requestedAt, DateTime? matchedAt, string status, decimal? fare)
        {
            TripId = tripId;
            RiderId = riderId;
            DriverId = driverId;
            RequestedAt = requestedAt;
            MatchedAt = matchedAt;
            Status = status;
            Fare = fare;
        }
    }
}
