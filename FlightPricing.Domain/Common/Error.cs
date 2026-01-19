using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.Common
{
    public record Error(string Code, string Message)
    {
        public static Error None => new(string.Empty, string.Empty);
        public static Error NullValue => new("Error.NullValue", "The specified result value is null.");
    }
}
