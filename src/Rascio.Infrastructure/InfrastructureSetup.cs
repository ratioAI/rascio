using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rascio.Domain.Calendar;
using Rascio.Domain.Sky;
using Rascio.Domain.Weather;
using Rascio.Infrastructure.Caching;
using Rascio.Infrastructure.Calendar;
using Rascio.Infrastructure.Sky;
using Rascio.Infrastructure.Weather;

namespace Rascio.Infrastructure;

/// <summary>Adressen und Timeouts der externen Quellen, Abschnitt "Sources" in appsettings.json.</summary>
public sealed class SourceOptions
{
    public SourceEndpoint OpenMeteo { get; set; } = new() { BaseUrl = "https://api.open-meteo.com/", TimeoutSeconds = 10 };
    public SourceEndpoint SevenTimer { get; set; } = new() { BaseUrl = "http://www.7timer.info/", TimeoutSeconds = 8 };
    public SourceEndpoint LaunchLibrary { get; set; } = new() { BaseUrl = "https://ll.thespacedevs.com/2.3.0/", TimeoutSeconds = 10 };

    public sealed class SourceEndpoint
    {
        public string BaseUrl { get; set; } = "";
        public int TimeoutSeconds { get; set; } = 10;
    }
}

public static class InfrastructureSetup
{
    public static IServiceCollection AddRascioInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Sources").Get<SourceOptions>() ?? new SourceOptions();

        services.AddMemoryCache();
        services.AddSingleton<ISkyCalculator, SkyCalculator>();

        services.AddHttpClient<OpenMeteoClient>(c => Configure(c, options.OpenMeteo));
        services.AddHttpClient<SevenTimerClient>(c => Configure(c, options.SevenTimer));
        services.AddHttpClient<LaunchLibraryClient>(c => Configure(c, options.LaunchLibrary));

        // Kalender
        services.AddSingleton<IAstroEventSource, AstroEventCalculator>();
        services.AddSingleton<IMeteorShowerCatalog, MeteorShowerCatalog>();
        services.AddTransient<ILaunchSource>(sp =>
            new CachedLaunchSource(sp.GetRequiredService<LaunchLibraryClient>(), sp.GetRequiredService<IMemoryCache>()));

        // Decorator: der Cache umschliesst den echten Client. Transient, damit die
        // HttpClients aus der Factory nicht dauerhaft in einem Singleton haengen bleiben.
        services.AddTransient<IWeatherSource>(sp =>
            new CachedWeatherSource(sp.GetRequiredService<OpenMeteoClient>(), sp.GetRequiredService<IMemoryCache>()));
        services.AddTransient<ISeeingSource>(sp =>
            new CachedSeeingSource(sp.GetRequiredService<SevenTimerClient>(), sp.GetRequiredService<IMemoryCache>()));

        return services;
    }

    private static void Configure(HttpClient client, SourceOptions.SourceEndpoint endpoint)
    {
        client.BaseAddress = new Uri(endpoint.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(endpoint.TimeoutSeconds);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Rascio/1.0 (+https://github.com/ratioAI/rascio)");
    }
}
