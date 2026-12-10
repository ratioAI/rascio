using System.Net;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Rascio.Domain.Calendar;
using Rascio.Infrastructure.Calendar;
using Rascio.Infrastructure.Tests.Weather;

namespace Rascio.Infrastructure.Tests.Calendar;

public class LaunchLibraryClientTests
{
    // Aufbau wie die Antwort von ll.thespacedevs.com (gekuerzt). Der zweite Start hat nur die Pflichtfelder.
    private const string Sample = """
        {
          "count": 2,
          "results": [
            {
              "id": "e3df2ecd-c239-472f-95e4-2b89b4f75800",
              "name": "Falcon 9 Block 5 | Starlink Group 10-5",
              "status": { "id": 1, "name": "Go for Launch", "abbrev": "Go" },
              "net": "2026-12-10T14:30:00Z",
              "launch_service_provider": { "name": "SpaceX" },
              "pad": { "name": "Space Launch Complex 40", "location": { "name": "Cape Canaveral SFS, FL, USA" } }
            },
            {
              "id": "0098c032-73de-4c6f-8d73-5d68b9a12fdf",
              "name": "Ariane 6 | Galileo L14",
              "net": "2026-12-18T21:00:00Z"
            }
          ]
        }
        """;

    private static LaunchLibraryClient Client(FakeHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://ll.thespacedevs.com/2.3.0/") },
            NullLogger<LaunchLibraryClient>.Instance);

    [Fact]
    public async Task Parses_launches_into_calendar_events()
    {
        var feed = await Client(FakeHttpHandler.Json(Sample)).GetUpcomingAsync(CancellationToken.None);

        Assert.True(feed.Available);
        Assert.Equal(2, feed.Launches.Count);
        var falcon = feed.Launches[0];
        Assert.Equal("launch-e3df2ecd-c239-472f-95e4-2b89b4f75800", falcon.Id);
        Assert.Equal(SkyEventType.RocketLaunch, falcon.Type);
        Assert.Equal("Falcon 9 Block 5 | Starlink Group 10-5", falcon.Title);
        Assert.Equal("Status: Go · SpaceX · Cape Canaveral SFS, FL, USA", falcon.Description);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 14, 30, 0, TimeSpan.Zero), falcon.Start);
    }

    [Fact]
    public async Task Launch_with_only_required_fields_gets_a_short_description()
    {
        var feed = await Client(FakeHttpHandler.Json(Sample)).GetUpcomingAsync(CancellationToken.None);

        Assert.Equal("Startzeit kann sich noch verschieben.", feed.Launches[1].Description);
    }

    [Fact]
    public async Task Requests_upcoming_launches()
    {
        var handler = FakeHttpHandler.Json(Sample);

        await Client(handler).GetUpcomingAsync(CancellationToken.None);

        Assert.Contains("/2.3.0/launches/upcoming/", handler.Requests.Single().AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Server_errors_mark_launches_unavailable(HttpStatusCode status)
    {
        var feed = await Client(FakeHttpHandler.Json("{}", status)).GetUpcomingAsync(CancellationToken.None);

        Assert.False(feed.Available);
        Assert.Empty(feed.Launches);
    }

    [Fact]
    public async Task Network_failure_marks_launches_unavailable()
    {
        var feed = await Client(FakeHttpHandler.Throws(new HttpRequestException("down"))).GetUpcomingAsync(CancellationToken.None);

        Assert.False(feed.Available);
    }

    [Fact]
    public async Task Cache_keeps_a_good_feed_but_retries_after_an_outage()
    {
        var calls = 0;
        var fail = true;
        var handler = new FakeHttpHandler(_ =>
        {
            calls++;
            return fail
                ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Sample) };
        });
        var cached = new CachedLaunchSource(Client(handler), new MemoryCache(new MemoryCacheOptions()));

        await cached.GetUpcomingAsync(CancellationToken.None); // Ausfall: nicht gecacht
        fail = false;
        await cached.GetUpcomingAsync(CancellationToken.None); // Erfolg: gecacht
        var third = await cached.GetUpcomingAsync(CancellationToken.None);

        Assert.Equal(2, calls);
        Assert.True(third.Available);
    }

    [Fact]
    public async Task Timeout_after_retries_marks_launches_unavailable()
    {
        var feed = await Client(FakeHttpHandler.Throws(new TimeoutRejectedException())).GetUpcomingAsync(CancellationToken.None);

        Assert.False(feed.Available);
    }

    [Fact]
    public async Task Open_circuit_marks_launches_unavailable()
    {
        var feed = await Client(FakeHttpHandler.Throws(new BrokenCircuitException())).GetUpcomingAsync(CancellationToken.None);

        Assert.False(feed.Available);
    }
}
