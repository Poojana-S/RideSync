using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace RideSync.Entity
{
    internal class Rating
    {
        private int _ratingId;
        private int _tripId;
        private int _stars;
        private string _comment;

        public int RatingId
        {
            get
            {
                return _ratingId;
            }
            set
            {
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
                _comment = value;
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
            _ratingId = ratingId;
            _tripId = tripId;
            _stars = stars;
            _comment = comment;
        }
    }
}