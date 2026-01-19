using FlightPricing.Application.Common;
using FlightPricing.Application.Interfaces;
using FlightPricing.Domain.Common;
using FlightPricing.Infrastructure.Configurations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure.ExternalClients
{
    public class OfferPriceClient : IOfferPriceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OfferPriceClient> _logger;
        private readonly ExternalApiSettings _settings;

        public OfferPriceClient(
            HttpClient httpClient,
            IOptions<ExternalApiSettings> settings,
            ILogger<OfferPriceClient> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<ResultOfT<string>> GetOfferPriceAsync(
            string flightRequestSessionId,
            string selectedFlightId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation(
                    "Calling Offer Price API for session: {SessionId}, flight: {FlightId}",
                    flightRequestSessionId,
                    selectedFlightId);


                var requestBody = new
                {
                    FlightRequestSessionId = flightRequestSessionId,
                    SelectedFlightId = selectedFlightId
                };

                var jsonContent = JsonSerializer.Serialize(requestBody);
                var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");


                var endpoint = ExtractPathFromUrl(_settings.OfferPriceBaseUrl);
                if (string.IsNullOrWhiteSpace(endpoint))
                {
                    _logger.LogError("OfferPriceBaseUrl is not configured");
                    return ResultOfT<string>.Failure(
                        Errors.ExternalApi.HttpRequestFailed("Offer Price API", "Configuration error: OfferPriceBaseUrl is missing"));
                }

                var response = await _httpClient.PostAsync(
                    endpoint,
                    httpContent,
                    cancellationToken);


                 var xmlContent = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Offer Price API returned error: {StatusCode}, Response: {Response}",
                        response.StatusCode,
                        xmlContent);

                    return ResultOfT<string>.Failure(
                        Errors.ExternalApi.HttpRequestFailed(
                            "Offer Price API",
                            $"HTTP {response.StatusCode}"));
                }

                if (string.IsNullOrWhiteSpace(xmlContent))
                {
                    _logger.LogError("Offer Price API returned empty response");
                    return ResultOfT<string>.Failure(
                        Errors.ExternalApi.InvalidResponse("Empty response received"));
                }

                _logger.LogInformation("Successfully retrieved offer price XML response");

                return ResultOfT<string>.Success(xmlContent);
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError(ex, "Offer Price API request timed out");
                return ResultOfT<string>.Failure(
                    Errors.ExternalApi.Timeout("Offer Price API"));
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request to Offer Price API failed");
                return ResultOfT<string>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Offer Price API", ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error calling Offer Price API");
                return ResultOfT<string>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Offer Price API", ex.Message));
            }
        }

        private static string ExtractPathFromUrl(string fullUrl)
        {
            if (string.IsNullOrWhiteSpace(fullUrl))
                return string.Empty;

            try
            {
                var uri = new Uri(fullUrl);
                return uri.PathAndQuery;
            }
            catch
            {
                return fullUrl;
            }
        }
    }
}
