using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.Interfaces
{
    public interface IFlightSearchClient
    {
        Task<ResultOfT<FlightSearchResult>> SearchFlightsAsync(
            FlightSearchRequest request,
            CancellationToken cancellationToken = default);
    }
}
