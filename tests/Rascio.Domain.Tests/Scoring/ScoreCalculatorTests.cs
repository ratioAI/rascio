using Rascio.Domain.Scoring;

namespace Rascio.Domain.Tests.Scoring;

/// <summary>
/// "Golden Tests": feste Referenzsituationen, deren Ergebnis fachlich plausibel sein muss.
/// </summary>
public class ScoreCalculatorTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 12, 9, 23, 0, 0, TimeSpan.Zero);
    private readonly ScoreCalculator _calculator = new(ScoreWeights.Default);

    private static HourConditions PerfectNight() => new(
        Time: Midnight,
        SunAltitude: -30, MoonAltitude: -10, MoonIllumination: 0.0,
        CloudLow: 0, CloudMid: 0, CloudHigh: 0,
        Humidity: 50, WindKmh: 5, Seeing: 1, Transparency: 1);

    [Fact]
    public void Perfect_night_at_dark_site_scores_100()
    {
        var result = _calculator.ScoreHour(PerfectNight(), bortle: 1, summerMode: false);

        Assert.Equal(100, result.Score);
        Assert.Equal("Nahezu perfekte Bedingungen", result.Reason);
    }

    [Fact]
    public void New_moon_clear_sky_bortle_4_scores_between_85_and_95()
    {
        var hour = PerfectNight() with { Seeing = 2, Transparency = 2 };

        var result = _calculator.ScoreHour(hour, bortle: 4, summerMode: false);

        Assert.InRange(result.Score, 85, 95);
    }

    [Fact]
    public void Full_moon_high_in_the_sky_scores_at_most_60()
    {
        var hour = PerfectNight() with { MoonAltitude = 40, MoonIllumination = 1.0, Seeing = 2, Transparency = 2 };

        var result = _calculator.ScoreHour(hour, bortle: 4, summerMode: false);

        Assert.InRange(result.Score, 0, 60);
        Assert.Equal("Heller Mond: 100 % beleuchtet", result.Reason);
    }

    [Fact]
    public void Overcast_sky_scores_zero_even_at_new_moon()
    {
        var hour = PerfectNight() with { CloudLow = 100 };

        var result = _calculator.ScoreHour(hour, bortle: 1, summerMode: false);

        Assert.Equal(0, result.Score);
        Assert.Equal("Bewölkt: 100 % Wolken", result.Reason);
    }

    [Fact]
    public void Daylight_scores_zero()
    {
        var hour = PerfectNight() with { SunAltitude = 10 };

        var result = _calculator.ScoreHour(hour, bortle: 1, summerMode: false);

        Assert.Equal(0, result.Score);
        Assert.Equal("Noch nicht dunkel genug", result.Reason);
    }

    [Fact]
    public void Light_pollution_is_named_when_it_is_the_biggest_loss()
    {
        var result = _calculator.ScoreHour(PerfectNight(), bortle: 8, summerMode: false);

        Assert.Equal("Lichtverschmutzung (Bortle 8)", result.Reason);
    }

    [Fact]
    public void High_humidity_is_named_as_dew_risk()
    {
        // Bortle 1 und perfekte Luft, damit die Feuchte der groesste Verlust ist.
        var hour = PerfectNight() with { Humidity = 100 };

        var result = _calculator.ScoreHour(hour, bortle: 1, summerMode: false);

        Assert.Equal("Taugefahr: 100 % Luftfeuchte", result.Reason);
    }

    [Fact]
    public void Result_keeps_every_factor_for_transparency()
    {
        var result = _calculator.ScoreHour(PerfectNight(), bortle: 1, summerMode: false);

        Assert.Equal(1.0, result.Factors.Darkness, 6);
        Assert.Equal(1.0, result.Factors.Clouds, 6);
        Assert.Equal(1.0, result.Factors.Moon, 6);
        Assert.Equal(1.0, result.Factors.LightPollution, 6);
        Assert.Equal(1.0, result.Factors.Atmosphere, 6);
        Assert.Equal(1.0, result.Factors.Comfort, 6);
        Assert.Equal(Midnight, result.Time);
    }

    [Fact]
    public void Weights_must_sum_to_one()
    {
        Assert.Throws<ArgumentException>(() => new ScoreWeights(Moon: 0.5, LightPollution: 0.5, Atmosphere: 0.5, Comfort: 0.5));
    }

    [Fact]
    public void Custom_weights_change_the_score()
    {
        var moonOnly = new ScoreCalculator(new ScoreWeights(Moon: 1.0, LightPollution: 0, Atmosphere: 0, Comfort: 0));
        var hour = PerfectNight() with { Seeing = 8, Transparency = 8 };

        var result = moonOnly.ScoreHour(hour, bortle: 9, summerMode: false);

        Assert.Equal(100, result.Score);
    }
}
