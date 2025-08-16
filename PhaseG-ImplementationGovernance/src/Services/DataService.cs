using System.Text.Json;
using ProductAssistant.Core;

namespace ProductAssistant.Services;

public class DataService : IData
{
    private readonly List<ProductDocument> _docs = new();
    private readonly ISecurityService _security;
    

    public DataService(string dataFolder, ISecurityService security)
    {
        _security = security;
        foreach (var f in Directory.EnumerateFiles(dataFolder, "*.json"))
        {
            var json = File.ReadAllText(f);
            var doc = JsonSerializer.Deserialize<ProductDocument>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (doc != null) _docs.Add(doc);
        }
    }

    public (bool ok,string? value) Lookup(string product, string attribute)
    {
        if (string.IsNullOrWhiteSpace(product) || string.IsNullOrWhiteSpace(attribute)) return (false, null);

        var p = product.Trim().ToLowerInvariant();
        var a = attribute.Trim().ToLowerInvariant();

        var doc = _docs.FirstOrDefault(d =>
            p.Contains(d.designation.ToLowerInvariant()) ||
            p.Contains(d.title.ToLowerInvariant()));

        if (doc == null) return (false, null);

        // dimensions
        var dim = doc.dimensions.FirstOrDefault(x =>
            x.name.Equals(attribute, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(x.symbol) && x.symbol.Equals(attribute, StringComparison.OrdinalIgnoreCase)) ||
            x.name.ToLowerInvariant().Contains(a));
        if (dim != null)
        {
            var v = dim.value?.ToString() ?? "";
            if (!string.IsNullOrEmpty(dim.unit)) v = $"{v}{(v.Length>0?" ":"")}{dim.unit}";
            return (true, v);
        }

        // performance
        var perf = doc.performance.FirstOrDefault(x => x.name.ToLowerInvariant().Contains(a));
        if (perf != null)
        {
            var v = perf.value?.ToString() ?? "";
            if (!string.IsNullOrEmpty(perf.unit)) v = $"{v}{(v.Length>0?" ":"")}{perf.unit}";
            return (true, v);
        }

        // properties
        var prop = doc.properties.FirstOrDefault(x => x.name.ToLowerInvariant().Contains(a));
        if (prop != null) return (true, prop.value?.ToString());

        // logistics (yet to be protected by RBAC)
        var log = doc.logistics.FirstOrDefault(x => x.name.ToLowerInvariant().Contains(a));
        if (log != null)
        {
            var v = log.value?.ToString() ?? "";
            if (!string.IsNullOrEmpty(log.unit)) v = $"{v}{(v.Length > 0 ? " " : "")}{log.unit}";
            return (true, v);
        }

        return (false, null);
    }
}
