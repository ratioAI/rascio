using System.Net;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Rascio.Domain.Geo;
using Rascio.Infrastructure.Weather;

namespace Rascio.Infrastructure.Tests.Weather;

public class OpenMeteoClientTests
{
    private static readonly GridCell Leipzig = GridCell.From(51.34, 12.37);

    // Aufbau wie die echte Antwort von api.open-meteo.com mit timezone=UTC
    private const string Sample = """
        {
          "latitude": 51.3, "longitude": 12.4, "timezone": "UTC",
          "hourly": {
            "time": ["2026-12-09T21:00", "2026-12-09T22:00", "2026-12-09T23:00"],
            "cloud_cover_low": [10, 0, null],
            "cloud_cover_mid": [20, 5, 0],
            "cloud_cover_high": [30, 50, 0],
            "relative_humidity_2m": [80, 88, 90],
            "wind_speed_10m": [12.5, 8.1, 3.0]
          }
        }
        """;

    private static OpenMeteoClient Client(FakeHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.open-meteo.com/") });

    [Fact]
    public async Task Parses_hourly_values_as_utc()
    {
        var hours = await Client(FakeHttpHandler.Json(Sample)).GetHourlyAsync(Leipzig, CancellationToken.None);

        var first = hours[0];
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 21, 0, 0, TimeSpan.Zero), first.Time);
        Assert.Equal(10.0, first.CloudLow, 6);
        Assert.Equal(20.0, first.CloudMid, 6);
        Assert.Equal(30.0, first.CloudHigh, 6);
        Assert.Equal(80.0, first.Humidity, 6);
        Assert.Equal(12.5, first.WindKmh, 6);
    }

    [Fact]
    public async Task Skips_hours_with_missing_values()
    {
        var hours = await Client(FakeHttpHandler.Json(Sample)).GetHourlyAsync(Leipzig, CancellationToken.None);

        Assert.Equal(2, hours.Count);
    }

    [Fact]
    public async Task Requests_the_cell_center_with_invariant_number_format()
    {
        var handler = FakeHttpHandler.Json(Sample);

        await Client(handler).GetHourlyAsync(Leipzig, CancellationToken.None);

        var query = handler.Requests.Single().Query;
        Assert.Contains("latitude=51.3", query);
        Assert.Contains("longitude=12.4", query);
        Assert.Contains("cloud_cover_low", query);
        Assert.Contains("timezone=UTC", query);
    }

    [Fact]
    public async Task Server_error_is_reported_because_weather_is_required()
    {
        var client = Client(FakeHttpHandler.Json("{}", HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHourlyAsync(Leipzig, CancellationToken.None));
    }

    [Fact]
    public async Task Timeout_after_retries_is_reported_as_an_outage()
    {
        var client = Client(FakeHttpHandler.Throws(new TimeoutRejectedException()));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHourlyAsync(Leipzig, CancellationToken.None));
    }

    [Fact]
    public async Task Open_circuit_is_reported_as_an_outage()
    {
        var client = Client(FakeHttpHandler.Throws(new BrokenCircuitException()));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHourlyAsync(Leipzig, CancellationToken.None));
    }
}
