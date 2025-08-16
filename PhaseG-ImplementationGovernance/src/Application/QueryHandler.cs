using System.Text.RegularExpressions;
using ProductAssistant.Core;

namespace ProductAssistant.Application;

public class QueryHandler : IQueryHandler
{
    private readonly IOpenAI _ai;
    private readonly IData _data;
    private readonly ICache? _cache;
    private readonly ISecurityService _security;

    private static readonly TimeSpan ANSWER_TTL = TimeSpan.FromMinutes(30);

    public QueryHandler(IOpenAI ai, IData data, ICache? cache, ISecurityService security)
    {
        _ai = ai; _data = data; _cache = cache; _security = security;
    }

    public async Task<(int status, string body)> Handle(string query, CancellationToken ct = default)
    {
        var key = $"qa:{query.ToLowerInvariant()}";
        if (_cache != null)
        {
            var cached = await _cache.Get(key);
            if (!string.IsNullOrEmpty(cached)) return (200, cached!);
        }

        var parse = await _ai.Parse(query, ct);
        if (parse is null) return (200, "I’m sorry, I couldn’t identify the product or attribute in your question.");

        var (ok, value) = _data.Lookup(parse.Value.product, parse.Value.attribute);
        if (!ok || string.IsNullOrWhiteSpace(value))
        {
            // If the value is "Access Denied...", return a 403 Forbidden status
            if (value?.Contains("Access Denied") == true)
            {
                return (403, value);
            }
            return (404, "I’m sorry, I can’t find that information.");
        }

        var answer = $"The {parse.Value.attribute} of the {parse.Value.product} bearing is {value}.";
        if (_cache != null) await _cache.Set(key, answer, ANSWER_TTL);

        return (200, answer);
    }
}