using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProductAssistant.Core;
using ProductAssistant.Services;
using ProductAssistant.Application;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration((ctx, b) =>
    {
        b.AddEnvironmentVariables();
    })
    .ConfigureServices((ctx, services) =>
    {
        services.AddHttpClient();

        // Register IConfiguration so it can be injected into other services
        services.AddSingleton<IConfiguration>(ctx.Configuration);

        // Feature flags service (registered once as a singleton)
        services.AddSingleton<IFeatureFlagService, FeatureFlagService>();

        // Optional Redis
        var redis = ctx.Configuration["REDIS_URL"];
        if (!string.IsNullOrWhiteSpace(redis))
        {
            services.AddSingleton<ICache, RedisCache>(provider => new RedisCache(redis));
        }
        else
        {
            // Register a No-Op cache to avoid null reference exceptions
            services.AddSingleton<ICache, NullCache>();
        }

        // Data
        var dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
        services.AddSingleton<IData>(sp => new DataService(dataFolder, sp.GetRequiredService<ISecurityService>()));

        // Azure OpenAI
        services.AddSingleton<IOpenAI, OpenAiService>();

        // Security Service Registration
        services.AddSingleton<ISecurityService, SecurityService>();

        // Handler
        services.AddSingleton<IQueryHandler, QueryHandler>();
    })
    .Build();

host.Run();
