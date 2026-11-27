using System.Net;
using System.Net.Http.Json;
using Rascio.Contracts.Scores;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Rascio.Api.IntegrationTests;

public class ScorePreviewEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();
    private static readonly DateTimeOffset Midnight = new(2026, 12, 9, 23, 0, 0, TimeSpan.Zero);

    private static HourConditionsDto PerfectHour(int offset) => new(
        Midnight.AddHours(offset), SunAltitude: -30, MoonAltitude: -10, MoonIllumination: 0,
        CloudLow: 0, CloudMid: 0, CloudHigh: 0, Humidity: 50, WindKmh: 5, Seeing: 1, Transparency: 1);

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Preview_scores_a_perfect_night_with_100()
    {
        var request = new ScorePreviewRequest(Bortle: 1, Hours: [PerfectHour(0), PerfectHour(1)]);

        var response = await _client.PostAsJsonAsync("/api/v1/score/preview", request);
        var night = await response.Content.ReadFromJsonAsync<NightScoreDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(night);
        Assert.Equal(100, night.Score);
        Assert.Equal(2, night.Hours.Count);
        Assert.Equal("Nahezu perfekte Bedingungen", night.Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public async Task Preview_rejects_invalid_bortle(int bortle)
    {
        var request = new ScorePreviewRequest(Bortle: bortle, Hours: [PerfectHour(0)]);

        var response = await _client.PostAsJsonAsync("/api/v1/score/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Preview_rejects_empty_night()
    {
        var request = new ScorePreviewRequest(Bortle: 4, Hours: []);

        var response = await _client.PostAsJsonAsync("/api/v1/score/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
