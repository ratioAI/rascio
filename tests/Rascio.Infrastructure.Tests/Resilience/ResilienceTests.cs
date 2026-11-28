using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rascio.Domain.Geo;
using Rascio.Infrastructure.Calendar;
using Rascio.Infrastructure.Weather;

namespace Rascio.Infrastructure.Tests.Resilience;

/// <summary>
/// Prueft die echte DI-Konfiguration: kurze Ausfaelle der Quellen werden mit Wiederholversuchen abgefangen,
/// Launch Library wird wegen des knappen Limits aber nur einmal erneut gefragt.
/// </summary>
public class ResilienceTests
{
    private static readonly GridCell Leipzig = GridCell.From(51.3, 12.4);

    private const string WeatherJson = """
        { "hourly": { "time": ["2026-12-09T21:00"], "cloud_cover_low": [0], "cloud_cover_mid": [0],
          "cloud_cover_high": [0], "relative_humidity_2m": [60], "wind_speed_10m": [5] } }
        """;

    private const string SeeingJson = """
        { "init": "2026120912", "dataseries": [ { "timepoint": 3, "seeing": 2, "transparency": 2 } ] }
        """;

    /// <summary>Antwortet der Reihe nach mit den vorgegebenen Statuscodes, danach immer mit dem letzten.</summary>
    private sealed class SequenceHandler(string body, params HttpStatusCode[] statuses) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var status = statuses[Math.Min(Calls, statuses.Length - 1)];
            Calls++;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static ServiceProvider Services<TClient>(HttpMessageHandler handler) where TClient : class
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRascioInfrastructure(new ConfigurationBuilder().Build());
        services.AddHttpClient<TClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Open_meteo_recovers_from_a_short_outage()
    {
        var handler = new SequenceHandler(WeatherJson, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
        using var sp = Services<OpenMeteoClient>(handler);

        var hours = await sp.GetRequiredService<OpenMeteoClient>().GetHourlyAsync(Leipzig, CancellationToken.None);

        Assert.Single(hours);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task Seven_timer_recovers_from_a_short_outage()
    {
        var handler = new SequenceHandler(SeeingJson, HttpStatusCode.BadGateway, HttpStatusCode.OK);
        using var sp = Services<SevenTimerClient>(handler);

        var points = await sp.GetRequiredService<SevenTimerClient>().GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Single(points);
    }

    [Fact]
    public async Task Launch_library_is_retried_only_once_to_respect_its_rate_limit()
    {
        var handler = new SequenceHandler("{}", HttpStatusCode.TooManyRequests);
        using var sp = Services<LaunchLibraryClient>(handler);

        var feed = await sp.GetRequiredService<LaunchLibraryClient>().GetUpcomingAsync(CancellationToken.None);

        Assert.False(feed.Available);
        Assert.Equal(2, handler.Calls);
    }
}
