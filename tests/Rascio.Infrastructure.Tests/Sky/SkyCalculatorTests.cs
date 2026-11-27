using Rascio.Domain.Geo;
using Rascio.Infrastructure.Sky;

namespace Rascio.Infrastructure.Tests.Sky;

/// <summary>
/// Plausibilitaetstests gegen bekannte Himmelsereignisse. Toleranzen sind grosszuegig,
/// es geht darum, dass Zeitzonen, Vorzeichen und Einheiten stimmen.
/// </summary>
public class SkyCalculatorTests
{
    private static readonly GridCell Leipzig = GridCell.From(51.34, 12.37);
    private readonly SkyCalculator _sky = new();

    private static DateTimeOffset Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, TimeSpan.Zero);

    [Fact]
    public void Sun_stands_about_62_degrees_high_at_noon_on_summer_solstice()
    {
        // 90 - 51,3 (Breite) + 23,4 (Sonnendeklination) = 62,1 Grad
        Assert.InRange(_sky.SunAltitude(Leipzig, Utc(2026, 6, 21, 11, 12)), 61.5, 62.7);
    }

    [Fact]
    public void Sun_is_deep_below_horizon_at_midnight_on_winter_solstice()
    {
        Assert.InRange(_sky.SunAltitude(Leipzig, Utc(2026, 12, 21, 23, 10)), -63.0, -61.0);
    }

    [Fact]
    public void Moon_is_full_during_total_lunar_eclipse_of_7_september_2025()
    {
        Assert.InRange(_sky.MoonIllumination(Utc(2025, 9, 7, 18, 11)), 0.99, 1.0);
    }

    [Fact]
    public void Moon_is_new_during_total_solar_eclipse_of_12_august_2026()
    {
        Assert.InRange(_sky.MoonIllumination(Utc(2026, 8, 12, 17, 46)), 0.0, 0.01);
    }

    [Fact]
    public void Moon_altitude_is_within_physical_limits()
    {
        Assert.InRange(_sky.MoonAltitude(Leipzig, Utc(2026, 12, 9, 22, 0)), -90.0, 90.0);
    }

    [Fact]
    public void Night_starts_at_sunset_when_asked_during_the_day()
    {
        // Sonnenuntergang in Leipzig am 9. Dezember etwa 15:55 MEZ = 14:55 UTC.
        var night = _sky.NextNight(Leipzig, Utc(2026, 12, 9, 10, 0));

        Assert.NotNull(night);
        Assert.InRange(night.Start, Utc(2026, 12, 9, 14, 40), Utc(2026, 12, 9, 15, 10));
        Assert.InRange(night.End, Utc(2026, 12, 10, 6, 50), Utc(2026, 12, 10, 7, 20));
    }

    [Fact]
    public void Asking_exactly_at_sunrise_returns_the_following_night()
    {
        // So fragt die Wochenvorschau: die naechste Nacht ab dem Ende der vorigen.
        var first = _sky.NextNight(Leipzig, Utc(2026, 12, 9, 10, 0));
        Assert.NotNull(first);

        var next = _sky.NextNight(Leipzig, first.End);

        Assert.NotNull(next);
        Assert.InRange(next.Start, Utc(2026, 12, 10, 14, 40), Utc(2026, 12, 10, 15, 10));
    }

    [Fact]
    public void Night_times_are_rounded_to_whole_seconds()
    {
        var night = _sky.NextNight(Leipzig, Utc(2026, 12, 9, 10, 0));

        Assert.NotNull(night);
        Assert.Equal(0, night.Start.Millisecond);
        Assert.Equal(0, night.End.Millisecond);
    }

    [Fact]
    public void Night_starts_at_the_current_full_hour_when_it_is_already_dark()
    {
        var night = _sky.NextNight(Leipzig, Utc(2026, 12, 9, 22, 37));

        Assert.NotNull(night);
        Assert.Equal(Utc(2026, 12, 9, 22, 0), night.Start);
        Assert.InRange(night.End, Utc(2026, 12, 10, 6, 50), Utc(2026, 12, 10, 7, 20));
    }
}
