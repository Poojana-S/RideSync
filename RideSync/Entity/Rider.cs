using System;
using System.Collections.Generic;
using System.Text;

namespace RideSync.Entity
{
    internal class Rider
    {
        private int _riderId;
        private string _firstName;
        private string _lastName;
        private string _phone;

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

        public string FirstName
        {
            get
            {
                return _firstName;
            }
            set
            {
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
            _riderId = riderId;
            _firstName = firstName;
            _lastName = lastName;
            _phone = phone;
        }
    }
}
