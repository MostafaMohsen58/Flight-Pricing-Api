using FlightPricing.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Application.Common
{
    public static class Errors
    {
        public static class FlightSearch
        {
            public static Error NotFoundInCache(string sessionId) => new(
                "FlightSearch.NotFoundInCache",
                $"Search result not found in cache for session: {sessionId}. Please perform a flight search first.");

            public static Error NoNdcFlightAvailable => new(
                "FlightSearch.NoNdcFlightAvailable",
                "No NDC-enabled flight available in search results");

        }

        public static class OfferPrice
        {
            public static Error ApiCallFailed(string message) => new(
                "OfferPrice.ApiCallFailed",
                $"Failed to retrieve offer price from external API: {message}");

            public static Error XmlParsingFailed(string message) => new(
                "OfferPrice.XmlParsingFailed",
                $"Failed to parse XML response: {message}");

            public static Error NoOfferFound => new(
                "OfferPrice.NoOfferFound",
                "No offer found in XML response");

            public static Error ApiError(string code, string description) => new(
                $"OfferPrice.ApiError.{code}",
                $"API Error {code}: {description}");
        }

        public static class ExternalApi
        {
            public static Error HttpRequestFailed(string endpoint, string message) => new(
                "ExternalApi.HttpRequestFailed",
                $"HTTP request to {endpoint} failed: {message}");

            public static Error AuthenticationFailed => new(
                "ExternalApi.AuthenticationFailed",
                "HMAC authentication failed");

            public static Error Timeout(string endpoint) => new(
                "ExternalApi.Timeout",
                $"Request to {endpoint} timed out");

            public static Error InvalidResponse(string message) => new(
                "ExternalApi.InvalidResponse",
                $"Invalid response received: {message}");
        }

        public static class Cache
        {
            public static Error OperationFailed(string operation) => new(
                "Cache.OperationFailed",
                $"Cache operation '{operation}' failed");
        }
    }
}
