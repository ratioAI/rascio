using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rascio.Domain.Calendar;
using Rascio.Domain.Geo;
using Rascio.Domain.Weather;

namespace Rascio.Api.IntegrationTests;

/// <summary>
/// Startet die echte API, ersetzt aber externe Quellen und die Uhr durch feste Testwerte.
/// Die Himmelsberechnung bleibt echt.
/// </summary>
public sealed class RascioApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    public FakeWeatherSource Weather { get; } = new();
    public FakeSeeingSource Seeing { get; } = new();
    public FakeLaunchSource Launches { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IWeatherSource>();
            services.RemoveAll<ISeeingSource>();
            services.RemoveAll<TimeProvider>();
            services.RemoveAll<ILaunchSource>();
            services.AddSingleton<ILaunchSource>(Launches);
            services.AddSingleton<IWeatherSource>(Weather);
            services.AddSingleton<ISeeingSource>(Seeing);
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        });
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

/// <summary>Klarer Himmel fuer 8 Tage, auf Wunsch mit Ausfall.</summary>
public sealed class FakeWeatherSource : IWeatherSource
{
    public bool Fail { get; set; }

    public Task<IReadOnlyList<WeatherHour>> GetHourlyAsync(GridCell cell, CancellationToken ct)
    {
        if (Fail) throw new HttpRequestException("Open-Meteo nicht erreichbar");

        var start = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);
        IReadOnlyList<WeatherHour> hours = Enumerable.Range(0, 24 * 8)
            .Select(i => new WeatherHour(start.AddHours(i), 0, 0, 0, 60, 5))
            .ToList();
        return Task.FromResult(hours);
    }
}

/// <summary>Gutes Seeing alle 3 Stunden fuer 3 Tage.</summary>
public sealed class FakeSeeingSource : ISeeingSource
{
    public Task<IReadOnlyList<SeeingPoint>> GetForecastAsync(GridCell cell, CancellationToken ct)
    {
        var start = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);
        IReadOnlyList<SeeingPoint> points = Enumerable.Range(0, 24)
            .Select(i => new SeeingPoint(start.AddHours(3 * i), 2, 2))
            .ToList();
        return Task.FromResult(points);
    }
}

/// <summary>Ein Start am 10.12.2026, auf Wunsch mit Ausfall.</summary>
public sealed class FakeLaunchSource : ILaunchSource
{
    public bool Fail { get; set; }

    public Task<LaunchFeed> GetUpcomingAsync(CancellationToken ct) => Task.FromResult(Fail
        ? LaunchFeed.Unavailable
        : new LaunchFeed(
        [
            new SkyEvent("launch-test", SkyEventType.RocketLaunch, "Falcon 9 | Test", "SpaceX",
                new DateTimeOffset(2026, 12, 10, 14, 30, 0, TimeSpan.Zero)),
        ], true));
}
