using Rascio.Domain.Scoring;

namespace Rascio.Domain.Tests.Scoring;

public class FactorsTests
{
    // --- Dunkelheit (D) ---

    [Theory]
    [InlineData(5.0)]    // Tag
    [InlineData(-6.0)]   // Ende buergerliche Daemmerung
    [InlineData(-12.0)]  // Ende nautische Daemmerung
    public void Darkness_is_zero_while_sun_is_above_minus_12(double sunAltitude)
    {
        Assert.Equal(0.0, Factors.Darkness(sunAltitude, summerMode: false), 6);
    }

    [Theory]
    [InlineData(-18.0)]
    [InlineData(-40.0)]
    public void Darkness_is_one_in_astronomical_night(double sunAltitude)
    {
        Assert.Equal(1.0, Factors.Darkness(sunAltitude, summerMode: false), 6);
    }

    [Fact]
    public void Darkness_ramps_linearly_between_minus_12_and_minus_18()
    {
        Assert.Equal(0.5, Factors.Darkness(-15.0, summerMode: false), 6);
    }

    [Fact]
    public void Darkness_in_summer_mode_treats_nautical_night_as_fully_dark()
    {
        // Im Sommer wird es in Deutschland nicht astronomisch dunkel.
        Assert.Equal(1.0, Factors.Darkness(-12.0, summerMode: true), 6);
        Assert.Equal(0.5, Factors.Darkness(-9.0, summerMode: true), 6);
        Assert.Equal(0.0, Factors.Darkness(-6.0, summerMode: true), 6);
    }

    // --- Wolken (W) ---

    [Fact]
    public void Clouds_clear_sky_is_one()
    {
        Assert.Equal(1.0, Factors.Clouds(low: 0, mid: 0, high: 0), 6);
    }

    [Fact]
    public void Clouds_fully_overcast_low_is_zero()
    {
        Assert.Equal(0.0, Factors.Clouds(low: 100, mid: 0, high: 0), 6);
    }

    [Fact]
    public void Clouds_high_clouds_hurt_less_than_low_clouds()
    {
        Assert.Equal(0.5, Factors.Clouds(low: 0, mid: 0, high: 100), 6);
        Assert.Equal(0.2, Factors.Clouds(low: 0, mid: 100, high: 0), 6);
    }

    [Fact]
    public void Clouds_never_drops_below_zero()
    {
        Assert.Equal(0.0, Factors.Clouds(low: 100, mid: 100, high: 100), 6);
    }

    // --- Mond (M) ---

    [Fact]
    public void Moon_below_horizon_does_not_disturb()
    {
        Assert.Equal(1.0, Factors.Moon(illuminatedFraction: 1.0, moonAltitude: -5.0), 6);
    }

    [Fact]
    public void Moon_full_and_high_is_zero()
    {
        Assert.Equal(0.0, Factors.Moon(illuminatedFraction: 1.0, moonAltitude: 40.0), 6);
    }

    [Fact]
    public void Moon_new_moon_high_does_not_disturb()
    {
        Assert.Equal(1.0, Factors.Moon(illuminatedFraction: 0.0, moonAltitude: 40.0), 6);
    }

    [Fact]
    public void Moon_low_on_horizon_disturbs_less()
    {
        // Sichtbarkeit steigt linear bis 15 Grad Hoehe.
        Assert.Equal(0.5, Factors.Moon(illuminatedFraction: 1.0, moonAltitude: 7.5), 6);
    }

    // --- Lichtverschmutzung (L) ---

    [Theory]
    [InlineData(1, 1.0)]
    [InlineData(5, 0.55)]
    [InlineData(9, 0.1)]
    public void LightPollution_maps_bortle_scale(int bortle, double expected)
    {
        Assert.Equal(expected, Factors.LightPollution(bortle), 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void LightPollution_rejects_invalid_bortle(int bortle)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Factors.LightPollution(bortle));
    }

    // --- Seeing/Transparenz (T), 7Timer-Skala 1 (bester) bis 8 (schlechtester) ---

    [Fact]
    public void Atmosphere_best_values_give_one()
    {
        Assert.Equal(1.0, Factors.Atmosphere(seeing: 1, transparency: 1), 6);
    }

    [Fact]
    public void Atmosphere_worst_values_give_zero()
    {
        Assert.Equal(0.0, Factors.Atmosphere(seeing: 8, transparency: 8), 6);
    }

    [Fact]
    public void Atmosphere_missing_data_falls_back_to_neutral()
    {
        Assert.Equal(0.5, Factors.Atmosphere(seeing: null, transparency: null), 6);
    }

    // --- Feuchte und Wind (F) ---

    [Fact]
    public void Comfort_dry_and_calm_is_one()
    {
        Assert.Equal(1.0, Factors.Comfort(humidity: 60, windKmh: 10), 6);
    }

    [Fact]
    public void Comfort_saturated_air_halves_the_factor()
    {
        Assert.Equal(0.5, Factors.Comfort(humidity: 100, windKmh: 0), 6);
    }

    [Fact]
    public void Comfort_strong_wind_halves_the_factor()
    {
        Assert.Equal(0.5, Factors.Comfort(humidity: 50, windKmh: 50), 6);
    }

    [Fact]
    public void Comfort_humid_and_stormy_multiplies_penalties()
    {
        Assert.Equal(0.25, Factors.Comfort(humidity: 100, windKmh: 80), 6);
    }
}
