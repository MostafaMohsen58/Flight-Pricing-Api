using FlightPricing.Application.Interfaces;
using FlightPricing.Domain.Common;
using FlightPricing.Domain.Entities;
using FlightPricing.Infrastructure.Configurations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure.Caching
{
    public class FlightSearchCache : IFlightSearchCache
    {
        private readonly IMemoryCache _cache;
        private readonly CacheSettings _settings;
        private readonly ILogger<FlightSearchCache> _logger;

        public FlightSearchCache(
            IMemoryCache cache,
            IOptions<CacheSettings> settings,
            ILogger<FlightSearchCache> logger)
        {
            _cache = cache;
            _settings = settings.Value;
            _logger = logger;
        }

        public Task SetAsync(
            string sessionId,
            FlightSearchResult searchResult,
            TimeSpan? expiration = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sessionId))
                {
                    _logger.LogWarning("Attempted to cache with empty session ID");
                    return Task.CompletedTask;
                }

                var cacheExpiration = expiration
                    ?? TimeSpan.FromMinutes(_settings.SearchResultExpirationMinutes);

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = cacheExpiration,
                    SlidingExpiration = TimeSpan.FromMinutes(5) // Refresh if accessed
                };

                _cache.Set(GetCacheKey(sessionId), searchResult, cacheOptions);

                _logger.LogInformation(
                    "Cached search result for session: {SessionId}, Expiration: {Expiration} minutes",
                    sessionId,
                    cacheExpiration.TotalMinutes);

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching search result for session: {SessionId}", sessionId);

                return Task.CompletedTask;
            }
        }

        public Task<ResultOfT<FlightSearchResult?>> GetAsync(string sessionId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sessionId))
                {
                    _logger.LogWarning("Attempted to retrieve cache with empty session ID");
                    return Task.FromResult(ResultOfT<FlightSearchResult?>.Success(null));
                }

                var cacheKey = GetCacheKey(sessionId);

                if (_cache.TryGetValue(cacheKey, out FlightSearchResult? cachedResult))
                {
                    _logger.LogInformation(
                        "Cache hit for session: {SessionId}",
                        sessionId);

                    return Task.FromResult(ResultOfT<FlightSearchResult?>.Success(cachedResult));
                }

                _logger.LogInformation(
                    "Cache miss for session: {SessionId}",
                    sessionId);

                return Task.FromResult(ResultOfT<FlightSearchResult?>.Success(null));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving from cache for session: {SessionId}", sessionId);

                return Task.FromResult(ResultOfT<FlightSearchResult?>.Success(null));
            }
        }

        public Task RemoveAsync(string sessionId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sessionId))
                {
                    _logger.LogWarning("Attempted to remove cache with empty session ID");
                    return Task.CompletedTask;
                }

                _cache.Remove(GetCacheKey(sessionId));

                _logger.LogInformation(
                    "Removed cache entry for session: {SessionId}",
                    sessionId);

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing cache for session: {SessionId}", sessionId);
                return Task.CompletedTask;
            }
        }

        private static string GetCacheKey(string sessionId)
        {
            return $"FlightSearch:{sessionId}";
        }

    }
}
