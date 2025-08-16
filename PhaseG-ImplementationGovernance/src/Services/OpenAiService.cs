using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using ProductAssistant.Core;


namespace ProductAssistant.Services;

public class OpenAiService : IOpenAI
{
    private readonly HttpClient _http;
    private readonly string _endpoint, _deployment, _apiKey, _apiVersion;

    public OpenAiService(IHttpClientFactory factory, IConfiguration cfg)
    {
        _http = factory.CreateClient();
        _endpoint = cfg["AZURE_OPENAI_ENDPOINT"] ?? throw new InvalidOperationException("AZURE_OPENAI_ENDPOINT missing");
        _deployment = cfg["AZURE_OPENAI_DEPLOYMENT"] ?? throw new InvalidOperationException("AZURE_OPENAI_DEPLOYMENT missing");
        _apiKey = cfg["AZURE_OPENAI_APIKEY"] ?? throw new InvalidOperationException("AZURE_OPENAI_APIKEY missing");
        _apiVersion = cfg["AZURE_OPENAI_API_VERSION"] ?? "2024-08-01-preview";
    }

    public async Task<(string product, string attribute)?> Parse(string query, CancellationToken ct = default)
    {
        var url = $"{_endpoint.TrimEnd('/')}/openai/deployments/{_deployment}/chat/completions?api-version={_apiVersion}";

        var payload = new
        {
            messages = new object[] {
                new { role="system", content = "Return strictly JSON: {\"product\":\"...\",\"attribute\":\"...\"}" },
                new { role="user", content = $"Query: {query}" }
            },
            temperature = 0,
            response_format = new { type = "json_object" }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Add("api-key", _apiKey);
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var resp = await _http.SendAsync(req, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) return null;

        using var doc = JsonDocument.Parse(raw);
        var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content)) return null;

        using var parsed = JsonDocument.Parse(content);
        var product = parsed.RootElement.GetProperty("product").GetString();
        var attr = parsed.RootElement.GetProperty("attribute").GetString();
        if (string.IsNullOrWhiteSpace(product) || string.IsNullOrWhiteSpace(attr)) return null;

        return (product!.Trim(), attr!.Trim());
    }
}
