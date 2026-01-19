using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.ValueObjects
{
    public sealed class FlightId
    {
        public string Value { get; }

        private FlightId(string value)
        {
            Value = value;
        }

        public static FlightId Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Flight ID cannot be empty", nameof(value));

            return new FlightId(value);
        }

        public override string ToString() => Value;

        public override bool Equals(object obj)
        {
            if (obj is FlightId other)
                return Value == other.Value;
            return false;
        }

        public override int GetHashCode() => Value.GetHashCode();
    }
}
