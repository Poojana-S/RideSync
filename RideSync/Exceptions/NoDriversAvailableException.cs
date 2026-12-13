using System;
using System.Collections.Generic;
using System.Text;

namespace RideSync.Exceptions
{
    public class NoDriversAvailableException : Exception
    {
        public NoDriversAvailableException() : base("No drivers are currently available")
        {

        }

        public NoDriversAvailableException(string message) : base(message)
        {

        }

        public NoDriversAvailableException(string message, Exception innerException) : base(message, innerException)
        {

        }
    }
}
