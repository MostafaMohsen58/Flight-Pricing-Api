using FlightPricing.Infrastructure.Configurations;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace FlightPricing.Infrastructure.Authentication
{
    public class HmacAuthenticationHandler : DelegatingHandler
    {
        private readonly HmacSettings _settings;

        public HmacAuthenticationHandler(IOptions<HmacSettings> settings)
        {
            _settings = settings.Value;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var authHeader = await GenerateHmacAuthHeaderAsync(request);
            request.Headers.TryAddWithoutValidation("TRPS-Auth", authHeader);

            return await base.SendAsync(request, cancellationToken);
        }

        private async Task<string> GenerateHmacAuthHeaderAsync(HttpRequestMessage request)
        {
            var appId = _settings.AppId;
            var apiKey = _settings.ApiKey;

            var method = request.Method.Method.ToUpperInvariant();

            var requestUri = request.RequestUri!.ToString();

            var encodedRequestUri = Uri.EscapeDataString(requestUri).ToLowerInvariant();

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();

            var nonce = GenerateNonce();

            var bodyHash = string.Empty;
            if (request.Content != null)
            {
                var body = await request.Content.ReadAsStringAsync();
                if (!string.IsNullOrEmpty(body))
                {
                    bodyHash = ComputeSha512Hash(body);
                }
            }

            var rawString = $"{appId}{method}{encodedRequestUri}{timestamp}{nonce}{bodyHash}";

            var signature = ComputeHmacSignature(rawString, apiKey);

            var authHeaderValue = $"trpsamx {appId}:{signature}:{nonce}:{timestamp}";

            return authHeaderValue;
        }

        private static string GenerateNonce()
        {
            var bytes = new byte[16];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private static string ComputeSha512Hash(string input)
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            using var sha512 = SHA512.Create();
            var hashBytes = sha512.ComputeHash(bytes);
            return Convert.ToBase64String(hashBytes);
        }

        private static string ComputeHmacSignature(string data, string base64Key)
        {
            // Decode the Base64 API key to bytes
            var keyBytes = Convert.FromBase64String(base64Key);

            // Compute HMAC-SHA256
            var dataBytes = Encoding.UTF8.GetBytes(data);
            using var hmac = new HMACSHA256(keyBytes);
            var hashBytes = hmac.ComputeHash(dataBytes);

            // Return Base64 encoded signature
            return Convert.ToBase64String(hashBytes);
        }
    }
}
