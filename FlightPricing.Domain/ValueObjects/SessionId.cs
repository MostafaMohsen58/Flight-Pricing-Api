using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.ValueObjects
{
    public sealed class SessionId
    {
        public string Value { get; }

        private SessionId(string value)
        {
            Value = value;
        }

        public static SessionId Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Session ID cannot be empty", nameof(value));

            return new SessionId(value);
        }

        public override string ToString() => Value;

        public override bool Equals(object obj)
        {
            if (obj is SessionId other)
                return Value == other.Value;
            return false;
        }

        public override int GetHashCode() => Value.GetHashCode();
    }
}
