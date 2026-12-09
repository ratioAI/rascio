using System.Net;
using System.Net.Http.Json;
using Rascio.Contracts.Scores;

namespace Rascio.Api.IntegrationTests;

public class ScoreEndpointTests : IClassFixture<RascioApiFactory>
{
    private readonly RascioApiFactory _factory;
    private readonly HttpClient _client;

    public ScoreEndpointTests(RascioApiFactory factory)
    {
        _factory = factory;
        _factory.Weather.Fail = false;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Tonight_returns_a_scored_night_for_leipzig()
    {
        var response = await _client.GetAsync("/api/v1/score?lat=51.34&lon=12.37&bortle=4");
        var night = await response.Content.ReadFromJsonAsync<NightScoreDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(night);
        Assert.InRange(night.Score, 1, 100);
        Assert.True(night.SeeingAvailable);
        // Sonnenuntergang am 9.12. in Leipzig gegen 14:55 UTC, Aufgang gegen 07:05 UTC
        Assert.Equal(9, night.NightStart.UtcDateTime.Day);
        Assert.Equal(10, night.NightEnd.UtcDateTime.Day);
        Assert.InRange(night.Hours.Count, 14, 17);
    }

    [Fact]
    public async Task Bortle_defaults_to_4_when_omitted()
    {
        var withDefault = await _client.GetFromJsonAsync<NightScoreDto>("/api/v1/score?lat=51.34&lon=12.37");
        var explicitFour = await _client.GetFromJsonAsync<NightScoreDto>("/api/v1/score?lat=51.34&lon=12.37&bortle=4");

        Assert.NotNull(withDefault);
        Assert.NotNull(explicitFour);
        Assert.Equal(explicitFour.Score, withDefault.Score);
    }

    [Theory]
    [InlineData("/api/v1/score?lat=95&lon=12")]
    [InlineData("/api/v1/score?lat=51&lon=200")]
    [InlineData("/api/v1/score?lat=51&lon=12&bortle=0")]
    [InlineData("/api/v1/score/week?lat=51&lon=12&bortle=10")]
    public async Task Invalid_input_returns_400(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Weather_outage_returns_503()
    {
        _factory.Weather.Fail = true;

        var response = await _client.GetAsync("/api/v1/score?lat=51.34&lon=12.37");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Week_returns_seven_nights_in_order()
    {
        var week = await _client.GetFromJsonAsync<WeekScoreDto>("/api/v1/score/week?lat=51.34&lon=12.37&bortle=4");

        Assert.NotNull(week);
        Assert.Equal(7, week.Nights.Count);
        for (var i = 1; i < week.Nights.Count; i++)
            Assert.True(week.Nights[i].NightStart > week.Nights[i - 1].NightStart);
    }

    [Fact]
    public async Task Week_lists_hourly_scores_per_night()
    {
        var week = await _client.GetFromJsonAsync<WeekScoreDto>("/api/v1/score/week?lat=51.34&lon=12.37&bortle=4");

        Assert.NotNull(week);
        Assert.All(week.Nights, night =>
        {
            Assert.NotNull(night.HourScores);
            Assert.NotEmpty(night.HourScores);
            Assert.All(night.HourScores, s => Assert.InRange(s, 0, 100));
        });
    }
}
