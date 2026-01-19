using FlightPricing.Application.Common;
using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Application.Interfaces;
using FlightPricing.Application.Mappers;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.Services
{
    public class OfferPriceService : IOfferPriceService
    {
        private readonly IFlightSearchCache _cache;
        private readonly IFlightSearchClient _flightSearchClient;
        private readonly IOfferPriceClient _offerPriceClient;
        private readonly ILogger<OfferPriceService> _logger;

        public OfferPriceService(
            IFlightSearchCache cache,
            IFlightSearchClient flightSearchClient,
            IOfferPriceClient offerPriceClient,
            ILogger<OfferPriceService> logger)
        {
            _cache = cache;
            _flightSearchClient = flightSearchClient;
            _offerPriceClient = offerPriceClient;
            _logger = logger;
        }

        public async Task<ResultOfT<OfferPriceResponse>> GetOfferPriceAsync(
            FlightSearchRequest request,
            CancellationToken cancellationToken = default)
        {
            //Call Flight Search API (if cache is empty)
            _logger.LogInformation("Starting offer price workflow");

            //Try to get from cache first
            var cacheKey = GenerateCacheKey(request);
            var cacheResult = await _cache.GetAsync(cacheKey);
            
            FlightSearchResult searchResult;
            string sessionId;

            if (cacheResult.IsSuccess && cacheResult.Value != null)
            {
                _logger.LogInformation("Using cached search results");
                searchResult = cacheResult.Value;
                sessionId = searchResult.FlightRequestSessionId;
            }
            else
            {
                //Call Flight Search API
                _logger.LogInformation("Calling Flight Search API");
                
                var searchResultResponse = await _flightSearchClient.SearchFlightsAsync(request, cancellationToken);
                
                if (searchResultResponse.IsFailure)
                {
                    _logger.LogError(
                        "Flight Search API failed: {ErrorCode} - {ErrorMessage}",
                        searchResultResponse.Error?.Code,
                        searchResultResponse.Error?.Message);
                    return ResultOfT<OfferPriceResponse>.Failure(searchResultResponse.Error!);
                }

                searchResult = searchResultResponse.Value!;
                sessionId = searchResult.FlightRequestSessionId;

                _logger.LogInformation("Caching search results for session: {SessionId}", sessionId);

                await _cache.SetAsync(sessionId, searchResult);
                await _cache.SetAsync(cacheKey, searchResult);
            }


            //Identify a flight where IsNDC = true
            _logger.LogInformation("Searching for NDC-enabled flight");

            var ndcFlightResult = FindNdcFlight(searchResult);

            if (ndcFlightResult.IsFailure)
            {
                return ResultOfT<OfferPriceResponse>.Failure(ndcFlightResult.Error!);
            }

            var ndcFlight = ndcFlightResult.Value!;

            _logger.LogInformation(
                "Found NDC flight: {FlightId}, Carrier: {Carrier}",
                ndcFlight.Id,
                ndcFlight.OutboundFlight?.Carrier);

            //Use cached identifiers to call the Offer Price API
            _logger.LogInformation(
                "Calling Offer Price API for flight: {FlightId}",
                ndcFlight.Id);

            var offerPriceXmlResult = await _offerPriceClient.GetOfferPriceAsync(
                sessionId,
                ndcFlight.Id,
                cancellationToken);

            if (offerPriceXmlResult.IsFailure)
            {
                _logger.LogError(
                    "Failed to retrieve offer price: {ErrorCode} - {ErrorMessage}",
                    offerPriceXmlResult.Error?.Code,
                    offerPriceXmlResult.Error?.Message);

                return ResultOfT<OfferPriceResponse>.Failure(offerPriceXmlResult.Error!);
            }


            _logger.LogInformation("Parsing and transforming SOAP XML response");

            var transformResult = OfferPriceMapper.MapFromXml(offerPriceXmlResult.Value!, ndcFlight);

            if (transformResult.IsFailure)
            {
                _logger.LogError(
                    "Failed to transform XML response: {ErrorCode} - {ErrorMessage}",
                    transformResult.Error?.Code,
                    transformResult.Error?.Message);

                return ResultOfT<OfferPriceResponse>.Failure(transformResult.Error!);
            }

            _logger.LogInformation(
                "Successfully retrieved and transformed offer price. TotalCost: {TotalCost}, Offers: {OfferCount}",
                transformResult.Value!.TotalCost,
                transformResult.Value!.Offers.Count);

            return ResultOfT<OfferPriceResponse>.Success(transformResult.Value!);
        }


        private ResultOfT<RecommendedFlight> FindNdcFlight(FlightSearchResult searchResult)
        {
            if (searchResult.RecommendedFlights == null || !searchResult.RecommendedFlights.Any())
            {
                _logger.LogWarning("No flights found in search results");
                return ResultOfT<RecommendedFlight>.Failure(
                    Errors.FlightSearch.NoNdcFlightAvailable);
            }


            //var ndcFlight = searchResult.RecommendedFlights
            //    .FirstOrDefault(f => f.IsNdc && f.OutboundFlight?.Carrier == "AI");

            //if (ndcFlight != null)
            //{
            //    _logger.LogInformation("Found NDC flight with AI carrier");
            //    return ResultOfT<RecommendedFlight>.Success(ndcFlight);
            //}

            //Find any NDC flight
            var ndcFlight = searchResult.RecommendedFlights.OrderBy(f => Guid.NewGuid())
                .FirstOrDefault(f => f.IsNdc);

            

            if (ndcFlight != null)
            {
                _logger.LogInformation(
                    "Found NDC flight with carrier: {Carrier}",
                    ndcFlight.OutboundFlight?.Carrier);

                return ResultOfT<RecommendedFlight>.Success(ndcFlight);
            }


            _logger.LogWarning("No NDC-enabled flight found in search results");

            return ResultOfT<RecommendedFlight>.Failure(
                    Errors.FlightSearch.NoNdcFlightAvailable);
        }

        private static string GenerateCacheKey(FlightSearchRequest request)
        {
            return $"{request.OriginAirportCode}-{request.DestinationAirportCode}-{request.FlightDate}-{request.ReturnDate}-{request.AdultsCount}-{request.ChildrenCount}-{request.InfantsCount}";
        }
    }
}
