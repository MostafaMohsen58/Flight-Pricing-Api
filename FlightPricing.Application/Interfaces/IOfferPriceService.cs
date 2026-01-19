using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.Interfaces
{
    public interface IOfferPriceService
    {
        Task<ResultOfT<OfferPriceResponse>> GetOfferPriceAsync(
            FlightSearchRequest request,
            CancellationToken cancellationToken = default);
    }
}
