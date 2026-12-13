namespace RideSync.Entity
{
    public class Rating
    {
        private int _ratingId;
        private int _tripId;
        private int _stars;
        private string _comment = string.Empty;

        public int RatingId
        {
            get
            {
                return _ratingId;
            }
            set
            {
                if (value < 0)
                {
                    throw new ArgumentException("Rating ID cannot be negative.");
                }
                _ratingId = value;
            }
        }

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

        public int Stars
        {
            get
            {
                return _stars;
            }
            set
            {
                if (value < 1 || value > 5)
                {
                    throw new ArgumentException("Stars must be between 1 and 5.");
                }
                _stars = value;
            }
        }

        public string Comment
        {
            get
            {
                return _comment;
            }
            set
            {
                if (value != null && value.Length > 200)
                {
                    throw new ArgumentException("Comment cannot exceed 200 characters.");
                }
                _comment = value ?? string.Empty;
            }
        }

        public Rating()
        {
            _ratingId = 0;
            _tripId = 0;
            _stars = 0;
            _comment = string.Empty;
        }

        public Rating(int ratingId, int tripId, int stars, string comment)
        {
            RatingId = ratingId;
            TripId = tripId;
            Stars = stars;
            Comment = comment;
        }
    }
}