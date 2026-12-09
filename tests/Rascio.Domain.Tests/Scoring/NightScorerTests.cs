using Rascio.Domain.Scoring;

namespace Rascio.Domain.Tests.Scoring;

public class NightScorerTests
{
    private static readonly DateTimeOffset Dusk = new(2026, 12, 9, 17, 0, 0, TimeSpan.Zero);
    private static readonly FactorValues AnyFactors = new(1, 1, 1, 1, 1, 1);

    private static List<HourScore> Hours(params int[] scores) =>
        scores.Select((s, i) => new HourScore(Dusk.AddHours(i), s, AnyFactors, $"Stunde {i}")).ToList();

    [Fact]
    public void Best_window_ignores_a_single_bad_hour_late_at_night()
    {
        var window = NightScorer.BestWindow(Hours(80, 80, 80, 0), windowHours: 2);

        Assert.Equal(80, window.Score);
        Assert.Equal(Dusk, window.Start);
    }

    [Fact]
    public void Best_window_finds_the_highest_consecutive_pair()
    {
        var window = NightScorer.BestWindow(Hours(20, 40, 90, 85, 30), windowHours: 2);

        Assert.Equal(88, window.Score); // (90 + 85) / 2 = 87,5
        Assert.Equal(Dusk.AddHours(2), window.Start);
        Assert.Equal(Dusk.AddHours(4), window.End);
    }

    [Fact]
    public void Best_window_reason_comes_from_its_weaker_hour()
    {
        var window = NightScorer.BestWindow(Hours(20, 40, 90, 85, 30), windowHours: 2);

        Assert.Equal("Stunde 3", window.Reason);
    }

    [Fact]
    public void Tie_prefers_the_darker_window()
    {
        // Komplett bewoelkte Nacht: alle Stunden 0. Die Daemmerung darf nicht gewinnen.
        var twilight = new FactorValues(0, 0, 1, 1, 1, 1);
        var dark = new FactorValues(1, 0, 1, 1, 1, 1);
        var hours = new List<HourScore>
        {
            new(Dusk, 0, twilight, "Noch nicht dunkel genug"),
            new(Dusk.AddHours(1), 0, twilight, "Noch nicht dunkel genug"),
            new(Dusk.AddHours(2), 0, dark, "Bewölkt: 100 % Wolken"),
            new(Dusk.AddHours(3), 0, dark, "Bewölkt: 100 % Wolken"),
        };

        var window = NightScorer.BestWindow(hours, windowHours: 2);

        Assert.Equal(Dusk.AddHours(2), window.Start);
        Assert.Equal("Bewölkt: 100 % Wolken", window.Reason);
    }

    [Fact]
    public void Best_window_with_fewer_hours_than_window_uses_all_hours()
    {
        var window = NightScorer.BestWindow(Hours(70), windowHours: 2);

        Assert.Equal(70, window.Score);
        Assert.Equal(Dusk.AddHours(1), window.End);
    }

    [Fact]
    public void Best_window_rejects_empty_night()
    {
        Assert.Throws<ArgumentException>(() => NightScorer.BestWindow(Hours(), windowHours: 2));
    }

    [Fact]
    public void Night_without_astronomical_darkness_uses_summer_mode()
    {
        // Juni in Leipzig: die Sonne sinkt nur auf etwa -14 Grad.
        var hours = new[] { -8.0, -12.0, -14.0, -12.0 }
            .Select((alt, i) => new HourConditions(Dusk.AddHours(i), alt, -10, 0, 0, 0, 0, 50, 5, 1, 1))
            .ToList();

        var night = new NightScorer(new ScoreCalculator(ScoreWeights.Default)).ScoreNight(hours, bortle: 1);

        Assert.True(night.SummerMode);
        Assert.Equal(100, night.BestWindow.Score);
        Assert.Equal(4, night.Hours.Count);
    }

    [Fact]
    public void Winter_night_does_not_use_summer_mode()
    {
        var hours = new[] { -10.0, -20.0, -30.0 }
            .Select((alt, i) => new HourConditions(Dusk.AddHours(i), alt, -10, 0, 0, 0, 0, 50, 5, 1, 1))
            .ToList();

        var night = new NightScorer(new ScoreCalculator(ScoreWeights.Default)).ScoreNight(hours, bortle: 1);

        Assert.False(night.SummerMode);
        Assert.Equal(0, night.Hours[0].Score);
    }
}
