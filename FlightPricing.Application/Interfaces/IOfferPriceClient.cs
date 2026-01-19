using FlightPricing.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.Interfaces
{
    public interface IOfferPriceClient
    {
        Task<ResultOfT<string>> GetOfferPriceAsync(
            string flightRequestSessionId,
            string selectedFlightId,
            CancellationToken cancellationToken = default);
    }

}
