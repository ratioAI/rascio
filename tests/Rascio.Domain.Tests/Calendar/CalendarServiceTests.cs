using Rascio.Domain.Calendar;
using Rascio.Domain.Geo;
using Rascio.Domain.Sky;

namespace Rascio.Domain.Tests.Calendar;

public class CalendarServiceTests
{
    private static readonly DateTimeOffset From = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(31);

    private static SkyEvent Event(string id, SkyEventType type, int day) =>
        new(id, type, id, "", new DateTimeOffset(2026, 12, day, 20, 0, 0, TimeSpan.Zero));

    private sealed class FakeAstro(params SkyEvent[] events) : IAstroEventSource
    {
        public IReadOnlyList<SkyEvent> GetEvents(DateTimeOffset from, DateTimeOffset to) => events;
    }

    private sealed class FakeMeteors(params SkyEvent[] events) : IMeteorShowerCatalog
    {
        public IReadOnlyList<SkyEvent> GetShowers(DateTimeOffset from, DateTimeOffset to) => events;
    }

    private sealed class FakeLaunches(LaunchFeed feed) : ILaunchSource
    {
        public int Calls { get; private set; }

        public Task<LaunchFeed> GetUpcomingAsync(CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(feed);
        }
    }

    /// <summary>Mond am 14.12. zu 20 % beleuchtet, sonst voll.</summary>
    private sealed class FakeSky : ISkyCalculator
    {
        public double SunAltitude(GridCell place, DateTimeOffset time) => 0;
        public double MoonAltitude(GridCell place, DateTimeOffset time) => 0;
        public double MoonIllumination(DateTimeOffset time) => time.Day == 14 ? 0.2 : 1.0;
        public NightWindow? NextNight(GridCell place, DateTimeOffset from) => null;
    }

    private static CalendarService Service(FakeAstro astro, FakeMeteors meteors, FakeLaunches launches) =>
        new(astro, meteors, launches, new FakeSky());

    [Fact]
    public async Task Merges_all_sources_sorted_by_date()
    {
        var service = Service(
            new FakeAstro(Event("vollmond", SkyEventType.FullMoon, 24), Event("neumond", SkyEventType.NewMoon, 9)),
            new FakeMeteors(Event("geminiden", SkyEventType.MeteorShower, 14)),
            new FakeLaunches(new LaunchFeed([Event("start", SkyEventType.RocketLaunch, 3)], true)));

        var result = await service.GetAsync(From, To, types: null, CancellationToken.None);

        Assert.Equal(["start", "neumond", "geminiden", "vollmond"], result.Events.Select(e => e.Id).ToArray());
        Assert.True(result.LaunchesAvailable);
    }

    [Fact]
    public async Task Launches_outside_the_range_are_dropped()
    {
        var late = new SkyEvent("spaet", SkyEventType.RocketLaunch, "spaet", "", To.AddDays(3));
        var service = Service(new FakeAstro(), new FakeMeteors(), new FakeLaunches(new LaunchFeed([late], true)));

        var result = await service.GetAsync(From, To, null, CancellationToken.None);

        Assert.Empty(result.Events);
    }

    [Fact]
    public async Task Filters_by_type_and_skips_launch_source_when_not_needed()
    {
        var launches = new FakeLaunches(new LaunchFeed([Event("start", SkyEventType.RocketLaunch, 3)], true));
        var service = Service(
            new FakeAstro(Event("vollmond", SkyEventType.FullMoon, 24), Event("neumond", SkyEventType.NewMoon, 9)),
            new FakeMeteors(Event("geminiden", SkyEventType.MeteorShower, 14)),
            launches);

        var result = await service.GetAsync(From, To, new HashSet<SkyEventType> { SkyEventType.FullMoon }, CancellationToken.None);

        Assert.Equal("vollmond", Assert.Single(result.Events).Id);
        Assert.Equal(0, launches.Calls);
    }

    [Fact]
    public async Task Launch_outage_keeps_the_other_events_and_is_reported()
    {
        var service = Service(new FakeAstro(Event("vollmond", SkyEventType.FullMoon, 24)), new FakeMeteors(),
            new FakeLaunches(LaunchFeed.Unavailable));

        var result = await service.GetAsync(From, To, null, CancellationToken.None);

        Assert.Single(result.Events);
        Assert.False(result.LaunchesAvailable);
    }

    [Fact]
    public async Task Meteor_showers_mention_the_moon_at_their_peak()
    {
        var geminids = new SkyEvent("geminiden", SkyEventType.MeteorShower, "Geminiden", "Bis zu 150 Meteore pro Stunde.",
            new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero));
        var service = Service(new FakeAstro(), new FakeMeteors(geminids), new FakeLaunches(new LaunchFeed([], true)));

        var result = await service.GetAsync(From, To, null, CancellationToken.None);

        Assert.Equal("Bis zu 150 Meteore pro Stunde. Mond zu 20 % beleuchtet.", result.Events[0].Description);
    }
}
