using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using ProductAssistant.Core;
using ProductAssistant.Services;
using System.Net;
using System.Text.Json;

namespace ProductAssistant.Functions
{
    public class FeatureFlagsFunction
    {
        private readonly IFeatureFlagService _flags;
        private readonly ICache? _cache;

        public FeatureFlagsFunction(IFeatureFlagService flags, ICache? cache)
        {
            _flags = flags;
            _cache = cache; 
        }

        [Function("GetFlags")]
        public async Task<HttpResponseData> GetFlags(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "flags")] HttpRequestData req)
        {
            var res = req.CreateResponse(HttpStatusCode.OK);
            await res.WriteStringAsync(JsonSerializer.Serialize(_flags.GetAllFlags()));
            return res;
        }

        [Function("SetFlags")]
        public async Task<HttpResponseData> SetFlags(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "flags")] HttpRequestData req)
        {
            var payload = await JsonSerializer.DeserializeAsync<Dictionary<string, bool>>(req.Body);
            if (payload == null || payload.Count == 0)
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid payload. Send {\"featureName\": true/false}");
                return bad;
            }

            foreach (var kv in payload)
            {
                _flags.SetFlag(kv.Key, kv.Value);

                // Clear cache if Redis was just enabled
                if (kv.Key.Equals("redis", StringComparison.OrdinalIgnoreCase) && kv.Value && _cache is RedisCache redis)
                {
                    await redis.Clear();
                }
            }

            var res = req.CreateResponse(HttpStatusCode.OK);
            await res.WriteStringAsync("Flags updated.");
            return res;
        }
    }
}
