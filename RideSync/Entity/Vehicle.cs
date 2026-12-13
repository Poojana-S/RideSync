namespace RideSync.Entity
{
    public class Vehicle
    {
        private int _vehicleId;
        private string _plateNumber = string.Empty;
        private string _model = string.Empty;

        public int VehicleId
        {
            get
            {
                return _vehicleId;
            }
            set
            {
                if (value < 0)
                {
                    throw new ArgumentException("Vehicle ID cannot be negative.");
                }
                _vehicleId = value;
            }
        }

        public string PlateNumber
        {
            get
            {
                return _plateNumber;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Plate number is required.");
                }
                _plateNumber = value;
            }
        }

        public string Model
        {
            get
            {
                return _model;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Vehicle model is required.");
                }
                _model = value;
            }
        }

        public Vehicle()
        {
            _vehicleId = 0;
            _plateNumber = string.Empty;
            _model = string.Empty;
        }

        public Vehicle(int vehicleId, string plateNumber, string model)
        {
            VehicleId = vehicleId;
            PlateNumber = plateNumber;
            Model = model;
        }
    }
}
