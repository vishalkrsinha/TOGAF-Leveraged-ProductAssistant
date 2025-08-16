using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using ProductAssistant.Application;
using ProductAssistant.Core;
using ProductAssistant.Services;
using System.Net;
using System.Text.Json;

namespace ProductAssistant.Functions
{
    public class ProductAssistantFunction
    {
        private readonly IQueryHandler _handler;
        private readonly ICache? _cache;
        private readonly IFeatureFlagService _flags;
        private readonly ISecurityService _security;

        public ProductAssistantFunction(IQueryHandler handler, ICache? cache, IFeatureFlagService flags, ISecurityService security)
        {
            _handler = handler;
            _cache = cache;
            _flags = flags;
            _security = security ?? throw new ArgumentNullException(nameof(security), "Security service is required");
        }

        [Function("ProductAssistant")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            // Read request body
            using var ms = new MemoryStream();
            await req.Body.CopyToAsync(ms);
            ms.Position = 0;

            var payload = await JsonSerializer.DeserializeAsync<QueryRequest>(
                ms,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );
            var query = payload?.Query?.Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("query cannot be empty");
                return bad;
            }

            // Security check using the dedicated service
            if (_flags.IsEnabled("security"))
            {
                // 1) API key check
                var apiKey = req.Headers.TryGetValues("x-api-key", out var keys) ? keys.FirstOrDefault() : null;
                if (!_security.ValidateApiKey(apiKey))
                {
                    var response = req.CreateResponse(HttpStatusCode.Unauthorized);
                    await response.WriteStringAsync("Unauthorized: Invalid or missing API key.");
                    return response;
                }

                // 2) Rate limiting (Redis)
                if (_cache != null)
                {
                    const int MAX_REQUESTS = 5;
                    var limiterKey = $"ratelimit:{apiKey}";
                    var requestCount = await _cache.IncrementAsync(limiterKey, TimeSpan.FromMinutes(1));
                    if (requestCount > MAX_REQUESTS)
                    {
                        var response = req.CreateResponse(HttpStatusCode.TooManyRequests);
                        await response.WriteStringAsync($"Rate limit exceeded. Max {MAX_REQUESTS} requests per minute allowed.");
                        return response;
                    }
                }
            }            

            // Redis check
            bool redisEnabled = _flags.IsEnabled("redis");
            string? cachedValue = null;

            if (redisEnabled && _cache != null)
            {
                cachedValue = await _cache.Get($"qa:{query.ToLowerInvariant()}");
                if (!string.IsNullOrEmpty(cachedValue))
                {
                    var resCached = req.CreateResponse(HttpStatusCode.OK);
                    await resCached.WriteStringAsync($"[CACHE HIT]\n{cachedValue}");
                    return resCached;
                }
            }
            
            // Process via OpenAI
            var (status, body) = await _handler.Handle(query);

            // Save in cache if enabled
            if (redisEnabled && _cache != null && status == 200 && !string.IsNullOrEmpty(body))
            {
                await _cache.Set($"qa:{query.ToLowerInvariant()}", body, TimeSpan.FromMinutes(30));
                body = $"[CACHE MISS]\n{body}";
            }

            var res = req.CreateResponse((HttpStatusCode)status);            
            await res.WriteStringAsync(body);
            return res;
        }
    }
}