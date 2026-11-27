using System.Net;
using System.Net.Http.Json;
using Rascio.Contracts.Calendar;

namespace Rascio.Api.IntegrationTests;

public class EventEndpointTests : IClassFixture<RascioApiFactory>
{
    private readonly RascioApiFactory _factory;
    private readonly HttpClient _client;

    public EventEndpointTests(RascioApiFactory factory)
    {
        _factory = factory;
        _factory.Launches.Fail = false;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Default_range_covers_the_next_90_days_sorted_by_date()
    {
        var calendar = await _client.GetFromJsonAsync<CalendarDto>("/api/v1/events");

        Assert.NotNull(calendar);
        Assert.True(calendar.LaunchesAvailable);
        Assert.Contains(calendar.Events, e => e.Type == "FullMoon");
        Assert.Contains(calendar.Events, e => e.Type == "MeteorShower" && e.Title == "Geminiden");
        Assert.Contains(calendar.Events, e => e.Id == "launch-test");
        Assert.All(calendar.Events, e => Assert.InRange(e.Start, RascioApiFactory.Now, RascioApiFactory.Now.AddDays(90)));
        Assert.Equal(calendar.Events.OrderBy(e => e.Start).Select(e => e.Id), calendar.Events.Select(e => e.Id));
    }

    [Fact]
    public async Task Types_filter_the_result()
    {
        var calendar = await _client.GetFromJsonAsync<CalendarDto>("/api/v1/events?types=fullmoon,MeteorShower");

        Assert.NotNull(calendar);
        Assert.NotEmpty(calendar.Events);
        Assert.All(calendar.Events, e => Assert.True(e.Type is "FullMoon" or "MeteorShower"));
    }

    [Fact]
    public async Task Launch_outage_is_reported_without_failing()
    {
        _factory.Launches.Fail = true;

        var calendar = await _client.GetFromJsonAsync<CalendarDto>("/api/v1/events");

        Assert.NotNull(calendar);
        Assert.False(calendar.LaunchesAvailable);
        Assert.Contains(calendar.Events, e => e.Type == "FullMoon");
    }

    [Theory]
    [InlineData("/api/v1/events?types=Ufo")]
    [InlineData("/api/v1/events?from=2026-12-10T00:00:00Z&to=2026-12-01T00:00:00Z")]
    [InlineData("/api/v1/events?from=2026-01-01T00:00:00Z&to=2028-01-01T00:00:00Z")]
    public async Task Invalid_input_returns_400(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
