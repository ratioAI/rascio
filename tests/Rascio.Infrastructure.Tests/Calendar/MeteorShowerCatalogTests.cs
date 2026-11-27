using Rascio.Infrastructure.Calendar;

namespace Rascio.Infrastructure.Tests.Calendar;

public class MeteorShowerCatalogTests
{
    private readonly MeteorShowerCatalog _catalog = new();

    private static DateTimeOffset Utc(int y, int m, int d) => new(y, m, d, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void December_contains_geminids_and_ursids()
    {
        var titles = _catalog.GetShowers(Utc(2026, 12, 1), Utc(2027, 1, 1)).Select(s => s.Title).ToList();

        Assert.Equal(["Geminiden", "Ursiden"], titles);
    }

    [Fact]
    public void Range_across_new_year_finds_showers_of_both_years()
    {
        var showers = _catalog.GetShowers(Utc(2026, 12, 20), Utc(2027, 1, 10));

        Assert.Equal(["meteor-ursiden-2026", "meteor-quadrantiden-2027"], showers.Select(s => s.Id).ToArray());
    }

    [Fact]
    public void Description_names_the_hourly_rate()
    {
        var geminids = _catalog.GetShowers(Utc(2026, 12, 1), Utc(2026, 12, 31)).First();

        Assert.StartsWith("Bis zu 150 Meteore pro Stunde", geminids.Description);
        Assert.Equal(Utc(2026, 12, 14), geminids.Start);
    }

    [Fact]
    public void Perseids_are_in_august()
    {
        var perseids = Assert.Single(_catalog.GetShowers(Utc(2026, 8, 1), Utc(2026, 9, 1)));

        Assert.Equal("Perseiden", perseids.Title);
    }
}
