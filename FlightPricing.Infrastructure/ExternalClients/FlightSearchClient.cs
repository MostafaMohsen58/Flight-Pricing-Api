using FlightPricing.Application.Common;
using FlightPricing.Application.DTOs.Requests;
using FlightPricing.Application.Interfaces;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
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
    public class FlightSearchClient : IFlightSearchClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<FlightSearchClient> _logger;
        private readonly ExternalApiSettings _settings;
        private readonly JsonSerializerOptions _jsonOptions;

        public FlightSearchClient(
            HttpClient httpClient,
            IOptions<ExternalApiSettings> settings,
            ILogger<FlightSearchClient> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        public async Task<ResultOfT<FlightSearchResult>> SearchFlightsAsync(
            FlightSearchRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Calling Flight Search API");


                var jsonContent = JsonSerializer.Serialize(request);
                var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                
                var endpoint = ExtractPathFromUrl(_settings.FlightSearchBaseUrl);
                if (string.IsNullOrWhiteSpace(endpoint))
                {
                    _logger.LogError("FlightSearchBaseUrl is not configured");
                    return ResultOfT<FlightSearchResult>.Failure(
                        Errors.ExternalApi.HttpRequestFailed("Flight Search API", "Configuration error: FlightSearchBaseUrl is missing"));
                }

                var response = await _httpClient.PostAsync(
                    endpoint,
                    httpContent,
                    cancellationToken);


                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Flight Search API returned error: {StatusCode}, Response: {Response}",
                        response.StatusCode,
                        responseContent);

                    return ResultOfT<FlightSearchResult>.Failure(
                        Errors.ExternalApi.HttpRequestFailed(
                            "Flight Search API",
                            $"HTTP {response.StatusCode}: {responseContent}"));
                }


                var searchResult = JsonSerializer.Deserialize<FlightSearchResult>(
                    responseContent,
                    _jsonOptions);

                if (searchResult == null)
                {
                    _logger.LogError("Failed to deserialize Flight Search API response");
                    return ResultOfT<FlightSearchResult>.Failure(
                        Errors.ExternalApi.InvalidResponse("Response deserialization failed"));
                }

                _logger.LogInformation(
                    "Successfully retrieved search results with {Count} flights",
                    searchResult.RecommendedFlights?.Count ?? 0);

                return ResultOfT<FlightSearchResult>.Success(searchResult);
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError(ex, "Flight Search API request timed out");
                return ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.Timeout("Flight Search API"));
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request to Flight Search API failed");
                return ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Flight Search API", ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error calling Flight Search API");
                return ResultOfT<FlightSearchResult>.Failure(
                    Errors.ExternalApi.HttpRequestFailed("Flight Search API", ex.Message));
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
