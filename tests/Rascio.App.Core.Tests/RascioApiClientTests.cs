using System.Net;
using System.Text.Json;
using Rascio.App.Core.Api;

namespace Rascio.App.Core.Tests;

public class RascioApiClientTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static RascioApiClient Client(FakeHttpHandler handler, FakeSettings? settings = null) =>
        new(new HttpClient(handler), settings ?? new FakeSettings());

    [Fact]
    public async Task Reads_tonight_from_the_configured_server()
    {
        var handler = FakeHttpHandler.Json(JsonSerializer.Serialize(Samples.Night(), Web));
        var settings = new FakeSettings { ApiBaseUrl = "http://192.168.0.10:8080" };

        var night = await Client(handler, settings).GetTonightAsync(51.34, 12.37, 4, CancellationToken.None);

        Assert.Equal(57, night.Score);
        Assert.Equal("http://192.168.0.10:8080/api/v1/score?lat=51.34&lon=12.37&bortle=4",
            handler.Requests.Single().ToString());
    }

    [Fact]
    public async Task Reads_the_week()
    {
        var handler = FakeHttpHandler.Json(JsonSerializer.Serialize(Samples.Week(), Web));

        var week = await Client(handler).GetWeekAsync(51.34, 12.37, 4, CancellationToken.None);

        Assert.Equal(3, week.Nights.Count);
        Assert.Contains("/api/v1/score/week?", handler.Requests.Single().ToString());
    }

    [Fact]
    public async Task Weather_outage_becomes_a_readable_message()
    {
        var client = Client(FakeHttpHandler.Json("{}", HttpStatusCode.ServiceUnavailable));

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.GetTonightAsync(51, 12, 4, CancellationToken.None));

        Assert.Equal("Wetterdaten sind gerade nicht verfügbar. Bitte später erneut versuchen.", ex.Message);
    }

    [Fact]
    public async Task Unreachable_server_points_to_the_settings()
    {
        var client = Client(new FakeHttpHandler(_ => throw new HttpRequestException("refused")));

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.GetTonightAsync(51, 12, 4, CancellationToken.None));

        Assert.Equal("Server nicht erreichbar. Stimmt die API-Adresse in den Einstellungen?", ex.Message);
    }

    [Fact]
    public async Task Missing_night_becomes_a_readable_message()
    {
        var client = Client(FakeHttpHandler.Json("{}", HttpStatusCode.NotFound));

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.GetTonightAsync(78, 15, 4, CancellationToken.None));

        Assert.Equal("Für diesen Ort gibt es gerade keine Nacht mit Vorhersage.", ex.Message);
    }

    [Fact]
    public async Task Invalid_server_address_is_reported()
    {
        var client = Client(FakeHttpHandler.Json("{}"), new FakeSettings { ApiBaseUrl = "kein server" });

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.GetTonightAsync(51, 12, 4, CancellationToken.None));

        Assert.Equal("Die API-Adresse in den Einstellungen ist ungültig.", ex.Message);
    }

    [Fact]
    public async Task Requests_events_with_utc_timestamps()
    {
        var calendar = new Rascio.Contracts.Calendar.CalendarDto([], true);
        var handler = FakeHttpHandler.Json(JsonSerializer.Serialize(calendar, Web));
        var from = new DateTimeOffset(2026, 12, 9, 13, 0, 0, TimeSpan.FromHours(1));

        await Client(handler).GetEventsAsync(from, from.AddDays(90), CancellationToken.None);

        Assert.Equal("http://192.168.0.10:8080/api/v1/events?from=2026-12-09T12:00:00Z&to=2027-03-09T12:00:00Z",
            handler.Requests.Single().ToString());
    }
}
