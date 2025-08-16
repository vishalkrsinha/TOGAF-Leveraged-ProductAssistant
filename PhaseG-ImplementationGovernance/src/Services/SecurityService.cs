using Microsoft.Extensions.Configuration;
using ProductAssistant.Core;

public class SecurityService : ISecurityService
{
    private readonly IConfiguration _config;

    public SecurityService(IConfiguration config)
    {
        _config = config;
    }

    public bool ValidateApiKey(string? apiKey)
    {
        var expectedKey = _config["APP_API_KEY"];
        return !string.IsNullOrWhiteSpace(expectedKey) && expectedKey == apiKey;
    }

    public bool AuthorizeFunction(string functionName)
    {
        return true;
    }
}

