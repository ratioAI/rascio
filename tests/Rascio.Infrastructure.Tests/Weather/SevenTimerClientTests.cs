using System.Net;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Microsoft.Extensions.Logging.Abstractions;
using Rascio.Domain.Geo;
using Rascio.Infrastructure.Weather;

namespace Rascio.Infrastructure.Tests.Weather;

public class SevenTimerClientTests
{
    private static readonly GridCell Leipzig = GridCell.From(51.34, 12.37);

    // Aufbau wie die echte ASTRO-Antwort von 7timer.info: Startzeit "init" (UTC) plus "timepoint" in Stunden
    private const string Sample = """
        {
          "product": "astro",
          "init": "2026120912",
          "dataseries": [
            { "timepoint": 3, "cloudcover": 2, "seeing": 3, "transparency": 2, "lifted_index": 10, "rh2m": 9 },
            { "timepoint": 6, "cloudcover": 1, "seeing": -9999, "transparency": 8, "lifted_index": 10, "rh2m": 10 }
          ]
        }
        """;

    private static SevenTimerClient Client(FakeHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://www.7timer.info/") },
            NullLogger<SevenTimerClient>.Instance);

    [Fact]
    public async Task Parses_time_from_init_plus_timepoint()
    {
        var points = await Client(FakeHttpHandler.Json(Sample)).GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Equal(new DateTimeOffset(2026, 12, 9, 15, 0, 0, TimeSpan.Zero), points[0].Time);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 18, 0, 0, TimeSpan.Zero), points[1].Time);
        Assert.Equal(3, points[0].Seeing);
        Assert.Equal(2, points[0].Transparency);
    }

    [Fact]
    public async Task Treats_missing_marker_as_unknown()
    {
        var points = await Client(FakeHttpHandler.Json(Sample)).GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Null(points[1].Seeing);
        Assert.Equal(8, points[1].Transparency);
    }

    [Fact]
    public async Task Server_error_falls_back_to_empty_list()
    {
        var points = await Client(FakeHttpHandler.Json("oops", HttpStatusCode.ServiceUnavailable))
            .GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Empty(points);
    }

    [Fact]
    public async Task Network_failure_falls_back_to_empty_list()
    {
        var points = await Client(FakeHttpHandler.Throws(new HttpRequestException("down")))
            .GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Empty(points);
    }

    [Fact]
    public async Task Invalid_json_falls_back_to_empty_list()
    {
        var points = await Client(FakeHttpHandler.Json("<html>busy</html>"))
            .GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Empty(points);
    }

    [Fact]
    public async Task Requests_astro_product_for_the_cell()
    {
        var handler = FakeHttpHandler.Json(Sample);

        await Client(handler).GetForecastAsync(Leipzig, CancellationToken.None);

        var query = handler.Requests.Single().Query;
        Assert.Contains("lat=51.3", query);
        Assert.Contains("lon=12.4", query);
        Assert.Contains("output=json", query);
    }

    [Fact]
    public async Task Timeout_after_retries_falls_back_to_empty_list()
    {
        var points = await Client(FakeHttpHandler.Throws(new TimeoutRejectedException()))
            .GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Empty(points);
    }

    [Fact]
    public async Task Open_circuit_falls_back_to_empty_list()
    {
        var points = await Client(FakeHttpHandler.Throws(new BrokenCircuitException()))
            .GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Empty(points);
    }
}
