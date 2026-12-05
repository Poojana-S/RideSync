namespace RideSync.Exceptions
{
    public class DriverNotFoundException : Exception
    {
        public DriverNotFoundException() : base("Driver not found")
        {

        }

        public DriverNotFoundException(string message) : base(message)
        {

        }
    }
}
