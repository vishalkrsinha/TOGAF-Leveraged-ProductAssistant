using ProductAssistant.Core;
using StackExchange.Redis;

namespace ProductAssistant.Services;

public sealed class RedisCache : ICache, IDisposable
{
    private readonly ConnectionMultiplexer _conn;
    private readonly IDatabase _db;

    public RedisCache(string url)
    {
        var cfg = ConfigurationOptions.Parse(url.Replace("redis://", ""));
        cfg.AbortOnConnectFail = false;

        _conn = ConnectionMultiplexer.Connect(cfg);
        _db = _conn.GetDatabase();
    }

    public async Task<string?> Get(string key) => await _db.StringGetAsync(key);
    public async Task Set(string key, string value, TimeSpan ttl) => await _db.StringSetAsync(key, value, ttl);

    public async Task<long> IncrementAsync(string key, TimeSpan ttl)
    {
        var count = await _db.StringIncrementAsync(key);
        if (count == 1) // first hit, set expiry
            await _db.KeyExpireAsync(key, ttl);
        return count;
    }

    public async Task Clear()
    {
        var server = _conn.GetServer(_conn.GetEndPoints()[0]);
        var keys = server.Keys(_db.Database, pattern: "*");

        foreach (var key in keys)
        {
            await _db.KeyDeleteAsync(key);
        }
    }

    public void Dispose() => _conn.Dispose();
}

public class NullCache : ICache
{
    public Task<string?> Get(string key) => Task.FromResult<string?>(null);
    public Task Set(string key, string value, TimeSpan ttl) => Task.CompletedTask;
    public Task<long> IncrementAsync(string key, TimeSpan ttl) => Task.FromResult(0L);
    public Task Clear() => Task.CompletedTask;
}