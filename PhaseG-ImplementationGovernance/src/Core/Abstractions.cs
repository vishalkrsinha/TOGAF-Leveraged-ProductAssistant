using Microsoft.Extensions.Configuration;
namespace ProductAssistant.Core;

public interface ICache
{
    Task<string?> Get(string key);
    Task Set(string key, string value, TimeSpan ttl);
    Task<long> IncrementAsync(string key, TimeSpan ttl);
    Task Clear();
}

public interface IOpenAI { Task<(string product, string attribute)?> Parse(string query, CancellationToken ct = default); }
public interface IData { (bool ok, string? value) Lookup(string product, string attribute); }
public interface IQueryHandler
{
    Task<(int status, string body)> Handle(string query, CancellationToken ct = default);
}

public interface ISecurityService
{
    bool ValidateApiKey(string? apiKey);
    bool AuthorizeFunction(string functionName);
}

public interface IFeatureFlagService
{
    bool IsEnabled(string flag);
    void SetFlag(string flag, bool enabled);
    IReadOnlyDictionary<string, bool> GetAllFlags();
}