using FlightPricing.Application.Interfaces;
using FlightPricing.Infrastructure.Authentication;
using FlightPricing.Infrastructure.Caching;
using FlightPricing.Infrastructure.Configurations;
using FlightPricing.Infrastructure.ExternalClients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<ExternalApiSettings>(
                configuration.GetSection(ExternalApiSettings.SectionName));

            services.Configure<HmacSettings>(
                configuration.GetSection(HmacSettings.SectionName));

            services.Configure<CacheSettings>(
                configuration.GetSection(CacheSettings.SectionName));

            services.AddMemoryCache();

            services.AddSingleton<IFlightSearchCache, FlightSearchCache>();

            services.AddTransient<HmacAuthenticationHandler>();

            services.AddHttpClient<IFlightSearchClient, FlightSearchClient>((sp, client) =>
            {
                var settings = configuration
                    .GetSection(ExternalApiSettings.SectionName)
                    .Get<ExternalApiSettings>();

                var baseUrl = ExtractBaseUrl(settings?.FlightSearchBaseUrl ?? "https://trips-api-test.azurewebsites.net");
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(settings?.TimeoutSeconds ?? 30);
            })
            .AddHttpMessageHandler<HmacAuthenticationHandler>()
            .SetHandlerLifetime(TimeSpan.FromMinutes(5));

            services.AddHttpClient<IOfferPriceClient, OfferPriceClient>((sp, client) =>
            {
                var settings = configuration
                    .GetSection(ExternalApiSettings.SectionName)
                    .Get<ExternalApiSettings>();

                var baseUrl = ExtractBaseUrl(settings?.OfferPriceBaseUrl ?? "https://trips-api-test.azurewebsites.net");
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(settings?.TimeoutSeconds ?? 30);
            })
            .AddHttpMessageHandler<HmacAuthenticationHandler>()
            .SetHandlerLifetime(TimeSpan.FromMinutes(5));

            return services;
        }

        private static string ExtractBaseUrl(string fullUrl)
        {
            if (string.IsNullOrWhiteSpace(fullUrl))
                return "https://trips-api-test.azurewebsites.net";

            try
            {
                var uri = new Uri(fullUrl);
                return $"{uri.Scheme}://{uri.Host}";
            }
            catch
            {
                return "https://trips-api-test.azurewebsites.net";
            }
        }
    }
}
