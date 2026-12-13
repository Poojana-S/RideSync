
namespace RideSync.Entity
{
    public abstract class FareStrategy
    {
        public abstract decimal CalculateFare(decimal baseFare);
    }

    public class StandardFareStrategy : FareStrategy
    {
        public override decimal CalculateFare(decimal baseFare)
        {
            if (baseFare < 0)
            {
                throw new ArgumentException("Base fare cannot be negative.");
            }
            return baseFare;
        }
    }

    public class SurgeFareStrategy : FareStrategy
    {
        private decimal _surgeMultiplier;

        public decimal SurgeMultiplier
        {
            get
            {
                return _surgeMultiplier;
            }
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentException("Surge multiplier must be positive.");
                }
                _surgeMultiplier = value;
            }
        }

        public SurgeFareStrategy()
        {
            _surgeMultiplier = 1.5m;
        }

        public SurgeFareStrategy(decimal surgeMultiplier)
        {
            SurgeMultiplier = surgeMultiplier;
        }

        public override decimal CalculateFare(decimal baseFare)
        {
            if (baseFare < 0)
            {
                throw new ArgumentException("Base fare cannot be negative.");
            }
            return baseFare * _surgeMultiplier;
        }
    }
}



// OOPS concepts used:
//Abstraction: FareStrategy is an abstract class.
//Inheritance: Both pricing strategies inherit from FareStrategy.
//Polymorphism: Both classes implement CalculateFare() differently.
//Encapsulation: SurgeMultiplier accesses a private field.