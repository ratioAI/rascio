using Rascio.Domain.Calendar;
using Rascio.Infrastructure.Calendar;

namespace Rascio.Infrastructure.Tests.Calendar;

/// <summary>Abgleich mit bekannten Ereignissen. Toleranzen von einer Stunde bzw. wenigen Tagen.</summary>
public class AstroEventCalculatorTests
{
    private readonly AstroEventCalculator _calculator = new();

    private static DateTimeOffset Utc(int y, int m, int d, int h = 0, int min = 0) => new(y, m, d, h, min, 0, TimeSpan.Zero);

    private SkyEvent Single(SkyEventType type, DateTimeOffset from, DateTimeOffset to) =>
        Assert.Single(_calculator.GetEvents(from, to).Where(e => e.Type == type));

    [Fact]
    public void Finds_total_lunar_eclipse_of_7_september_2025()
    {
        var eclipse = Single(SkyEventType.LunarEclipse, Utc(2025, 8, 1), Utc(2025, 10, 1));

        Assert.Equal("Totale Mondfinsternis", eclipse.Title);
        Assert.InRange(eclipse.Start, Utc(2025, 9, 7, 17, 10), Utc(2025, 9, 7, 19, 10));
    }

    [Fact]
    public void Finds_total_solar_eclipse_of_12_august_2026()
    {
        var eclipse = Single(SkyEventType.SolarEclipse, Utc(2026, 7, 1), Utc(2026, 9, 1));

        Assert.Equal("Totale Sonnenfinsternis", eclipse.Title);
        Assert.InRange(eclipse.Start, Utc(2026, 8, 12, 16, 45), Utc(2026, 8, 12, 18, 45));
    }

    [Fact]
    public void Finds_the_full_moon_of_the_september_2025_eclipse()
    {
        var full = Single(SkyEventType.FullMoon, Utc(2025, 9, 1), Utc(2025, 9, 20));

        Assert.Equal("Vollmond", full.Title);
        Assert.InRange(full.Start, Utc(2025, 9, 7, 17, 0), Utc(2025, 9, 7, 19, 30));
    }

    [Fact]
    public void Finds_one_new_moon_per_lunar_month()
    {
        var newMoons = _calculator.GetEvents(Utc(2026, 1, 1), Utc(2026, 12, 31)).Count(e => e.Type == SkyEventType.NewMoon);

        Assert.InRange(newMoons, 12, 13);
    }

    [Fact]
    public void Finds_jupiter_opposition_of_january_2026()
    {
        var opposition = Assert.Single(_calculator.GetEvents(Utc(2025, 12, 1), Utc(2026, 2, 1))
            .Where(e => e.Type == SkyEventType.Opposition && e.Title.StartsWith("Jupiter")));

        Assert.Equal("Jupiter in Opposition", opposition.Title);
        Assert.InRange(opposition.Start, Utc(2026, 1, 8), Utc(2026, 1, 12));
    }

    [Fact]
    public void Finds_winter_solstice_2026()
    {
        var solstice = Single(SkyEventType.Season, Utc(2026, 12, 1), Utc(2027, 1, 1));

        Assert.Equal("Winteranfang", solstice.Title);
        Assert.InRange(solstice.Start, Utc(2026, 12, 21, 18, 0), Utc(2026, 12, 21, 23, 59));
    }

    [Fact]
    public void Returns_only_events_inside_the_range()
    {
        var from = Utc(2026, 12, 1);
        var to = Utc(2026, 12, 15);

        Assert.All(_calculator.GetEvents(from, to), e => Assert.InRange(e.Start, from, to));
    }

    [Fact]
    public void Ids_are_stable_between_calls()
    {
        var first = _calculator.GetEvents(Utc(2026, 12, 1), Utc(2027, 1, 1)).Select(e => e.Id).ToList();
        var second = _calculator.GetEvents(Utc(2026, 12, 1), Utc(2027, 1, 1)).Select(e => e.Id).ToList();

        Assert.Equal(first, second);
        Assert.Equal(first.Count, first.Distinct().Count());
    }
}
