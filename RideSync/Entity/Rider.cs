namespace RideSync.Entity
{
    public class Rider
    {
        private int _riderId;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _phone = string.Empty;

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

        public string Phone
        {
            get
            {
                return _phone;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Phone number is required.");
                }
                _phone = value;
            }
        }

        public Rider()
        {
            _riderId = 0;
            _firstName = string.Empty;
            _lastName = string.Empty;
            _phone = string.Empty;
        }

        public Rider(int riderId, string firstName, string lastName, string phone)
        {
            RiderId = riderId;
            FirstName = firstName;
            LastName = lastName;
            Phone = phone;
        }
    }
}
