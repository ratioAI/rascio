using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Rascio.Domain.Calendar;
using Rascio.Domain.Sky;
using Rascio.Domain.Weather;
using Rascio.Infrastructure.Caching;
using Rascio.Infrastructure.Calendar;
using Rascio.Infrastructure.Sky;
using Rascio.Infrastructure.Weather;

namespace Rascio.Infrastructure;

/// <summary>Adressen, Timeouts und Wiederholversuche der externen Quellen, Abschnitt "Sources" in appsettings.json.</summary>
public sealed class SourceOptions
{
    public SourceEndpoint OpenMeteo { get; set; } = new() { BaseUrl = "https://api.open-meteo.com/", TimeoutSeconds = 10, MaxRetries = 2 };
    public SourceEndpoint SevenTimer { get; set; } = new() { BaseUrl = "https://www.7timer.info/", TimeoutSeconds = 8, MaxRetries = 1 };

    // Launch Library erlaubt ohne Key nur 15 Anfragen pro Stunde: hoechstens ein Wiederholversuch.
    public SourceEndpoint LaunchLibrary { get; set; } = new() { BaseUrl = "https://ll.thespacedevs.com/2.3.0/", TimeoutSeconds = 10, MaxRetries = 1 };

    public sealed class SourceEndpoint
    {
        public string BaseUrl { get; set; } = "";

        /// <summary>Timeout pro Versuch.</summary>
        public int TimeoutSeconds { get; set; } = 10;

        public int MaxRetries { get; set; } = 1;
    }
}

public static class InfrastructureSetup
{
    // Jede Rasterzelle ist ein Cache-Eintrag. Ohne Grenze könnten erfundene Koordinaten den Speicher füllen.
    public const int MaxCacheEntries = 5_000;

    public static IServiceCollection AddRascioInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Sources").Get<SourceOptions>() ?? new SourceOptions();

        services.AddMemoryCache(o => o.SizeLimit = MaxCacheEntries);
        services.AddSingleton<ISkyCalculator, SkyCalculator>();

        // Jede Quelle mit Polly: Timeout pro Versuch, Wiederholversuche mit Backoff, Circuit Breaker.
        services.AddHttpClient<OpenMeteoClient>(c => Configure(c, options.OpenMeteo))
            .AddStandardResilienceHandler(r => ConfigureResilience(r, options.OpenMeteo));
        services.AddHttpClient<SevenTimerClient>(c => Configure(c, options.SevenTimer))
            .AddStandardResilienceHandler(r => ConfigureResilience(r, options.SevenTimer));
        services.AddHttpClient<LaunchLibraryClient>(c => Configure(c, options.LaunchLibrary))
            .AddStandardResilienceHandler(r => ConfigureResilience(r, options.LaunchLibrary));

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
        client.Timeout = Timeout.InfiniteTimeSpan; // Zeitlimits regelt Polly, sonst wuerden Wiederholversuche abgeschnitten.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Rascio/1.0 (+https://github.com/ratioAI/rascio)");
    }

    private static void ConfigureResilience(HttpStandardResilienceOptions resilience, SourceOptions.SourceEndpoint endpoint)
    {
        var attempt = TimeSpan.FromSeconds(endpoint.TimeoutSeconds);

        resilience.AttemptTimeout.Timeout = attempt;
        resilience.Retry.MaxRetryAttempts = endpoint.MaxRetries;
        resilience.Retry.Delay = TimeSpan.FromSeconds(1);

        // Ein Retry-After von mehreren Minuten (typisch bei 429) wuerde die Anfrage nur blockieren.
        resilience.Retry.ShouldRetryAfterHeader = false;

        resilience.TotalRequestTimeout.Timeout = attempt * (endpoint.MaxRetries + 1) + TimeSpan.FromSeconds(3 * endpoint.MaxRetries);

        // Polly verlangt: Messfenster des Circuit Breakers mindestens doppelt so lang wie ein Versuch.
        var minimumSampling = attempt * 2;
        if (resilience.CircuitBreaker.SamplingDuration < minimumSampling)
            resilience.CircuitBreaker.SamplingDuration = minimumSampling;
    }
}
