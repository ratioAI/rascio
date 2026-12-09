namespace Rascio.Domain.Scoring;

/// <summary>Zusammenhaengendes Zeitfenster mit gemitteltem Score. End ist exklusiv.</summary>
public sealed record ScoreWindow(DateTimeOffset Start, DateTimeOffset End, int Score, string Reason);

public sealed record NightScore(IReadOnlyList<HourScore> Hours, ScoreWindow BestWindow, bool SummerMode);

/// <summary>
/// Bewertet eine ganze Nacht. Der Nacht-Score ist das beste zusammenhaengende
/// Fenster (Standard 2 Stunden), damit einzelne schlechte Stunden eine sonst
/// gute Nacht nicht abwerten.
/// </summary>
public sealed class NightScorer(ScoreCalculator calculator)
{
    public const int DefaultWindowHours = 2;
    private const double AstronomicalNight = -18.0;

    public NightScore ScoreNight(IReadOnlyList<HourConditions> hours, int bortle)
    {
        if (hours.Count == 0)
            throw new ArgumentException("Eine Nacht braucht mindestens eine Stunde.", nameof(hours));

        // Wird es nie astronomisch dunkel (Sommer in Mitteleuropa), gilt das nautische Dunkel als Maximum.
        var summerMode = hours.Min(h => h.SunAltitude) > AstronomicalNight;

        var scored = hours.Select(h => calculator.ScoreHour(h, bortle, summerMode)).ToList();
        return new NightScore(scored, BestWindow(scored, DefaultWindowHours), summerMode);
    }

    public static ScoreWindow BestWindow(IReadOnlyList<HourScore> hours, int windowHours)
    {
        if (hours.Count == 0)
            throw new ArgumentException("Ohne Stunden gibt es kein Fenster.", nameof(hours));

        var size = Math.Min(windowHours, hours.Count);
        var bestStart = 0;
        var bestSum = int.MinValue;
        var bestDarkness = double.MinValue;

        for (var start = 0; start + size <= hours.Count; start++)
        {
            var sum = 0;
            var darkness = 0.0;
            for (var i = start; i < start + size; i++)
            {
                sum += hours[i].Score;
                darkness += hours[i].Factors.Darkness;
            }

            // Bei gleichem Score gewinnt das dunklere Fenster, sonst bliebe in bewoelkten Naechten die Daemmerung stehen.
            if (sum > bestSum || (sum == bestSum && darkness > bestDarkness))
            {
                bestSum = sum;
                bestDarkness = darkness;
                bestStart = start;
            }
        }

        var window = hours.Skip(bestStart).Take(size).ToList();
        var weakest = window.MinBy(h => h.Score)!;

        return new ScoreWindow(
            Start: window[0].Time,
            End: window[^1].Time.AddHours(1),
            Score: (int)Math.Round((double)bestSum / size, MidpointRounding.AwayFromZero),
            Reason: weakest.Reason);
    }
}
