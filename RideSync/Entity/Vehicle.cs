using System;
using System.Collections.Generic;
using System.Text;

namespace RideSync.Entity
{
    internal class Vehicle
    {
        private int _vehicleId;
        private string _plateNumber;
        private string _model;

        public int VehicleId
        {
            get
            {
                return _vehicleId;
            }
            set
            {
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
            _vehicleId = vehicleId;
            _plateNumber = plateNumber;
            _model = model;
        }
    }
}
