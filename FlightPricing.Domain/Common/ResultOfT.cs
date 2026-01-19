using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Domain.Common
{
    public class ResultOfT<T> : Result
    {
        public T? Value { get; }

        protected ResultOfT(T value) : base(true, null)
        {
            Value = value;
        }

        protected ResultOfT(Error error) : base(false, error)
        {
            Value = default;
        }

        public static ResultOfT<T> Success(T value) => new(value);

        public static new ResultOfT<T> Failure(Error error) => new(error);
    }
}
