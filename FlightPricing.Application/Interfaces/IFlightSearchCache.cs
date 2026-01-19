using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.Interfaces
{
    public interface IFlightSearchCache
    {
        Task SetAsync(string sessionId, FlightSearchResult searchResult, TimeSpan? expiration = null);

        Task<ResultOfT<FlightSearchResult?>> GetAsync(string sessionId);

        Task RemoveAsync(string sessionId);

    }
}
