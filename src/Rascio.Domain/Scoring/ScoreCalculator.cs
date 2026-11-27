namespace Rascio.Domain.Scoring;

/// <summary>Messwerte und berechnete Himmelspositionen fuer eine Stunde an einem Ort.</summary>
public sealed record HourConditions(
    DateTimeOffset Time,
    double SunAltitude, double MoonAltitude, double MoonIllumination,
    double CloudLow, double CloudMid, double CloudHigh,
    double Humidity, double WindKmh, int? Seeing, int? Transparency);

/// <summary>Gewichte der Qualitaetsfaktoren. Sie muessen zusammen 1 ergeben.</summary>
public sealed record ScoreWeights
{
    public ScoreWeights(double Moon, double LightPollution, double Atmosphere, double Comfort)
    {
        var sum = Moon + LightPollution + Atmosphere + Comfort;
        if (Math.Abs(sum - 1.0) > 0.0001)
            throw new ArgumentException($"Die Gewichte muessen zusammen 1 ergeben, sind aber {sum}.");

        this.Moon = Moon;
        this.LightPollution = LightPollution;
        this.Atmosphere = Atmosphere;
        this.Comfort = Comfort;
    }

    public double Moon { get; }
    public double LightPollution { get; }
    public double Atmosphere { get; }
    public double Comfort { get; }

    public static ScoreWeights Default { get; } = new(Moon: 0.35, LightPollution: 0.25, Atmosphere: 0.25, Comfort: 0.15);
}

public sealed record FactorValues(double Darkness, double Clouds, double Moon, double LightPollution, double Atmosphere, double Comfort);

public sealed record HourScore(DateTimeOffset Time, int Score, FactorValues Factors, string Reason);

/// <summary>
/// Berechnet den Astro-Score einer Stunde:
/// S = 100 * D * W * (wM*M + wL*L + wT*T + wF*F).
/// Dunkelheit und Wolken wirken als harte Sperre, der Rest bestimmt die Qualitaet.
/// </summary>
public sealed class ScoreCalculator(ScoreWeights weights)
{
    private const double PerfectThreshold = 0.05;

    public HourScore ScoreHour(HourConditions hour, int bortle, bool summerMode)
    {
        var factors = new FactorValues(
            Darkness: Factors.Darkness(hour.SunAltitude, summerMode),
            Clouds: Factors.Clouds(hour.CloudLow, hour.CloudMid, hour.CloudHigh),
            Moon: Factors.Moon(hour.MoonIllumination, hour.MoonAltitude),
            LightPollution: Factors.LightPollution(bortle),
            Atmosphere: Factors.Atmosphere(hour.Seeing, hour.Transparency),
            Comfort: Factors.Comfort(hour.Humidity, hour.WindKmh));

        var quality = weights.Moon * factors.Moon
                    + weights.LightPollution * factors.LightPollution
                    + weights.Atmosphere * factors.Atmosphere
                    + weights.Comfort * factors.Comfort;

        var score = (int)Math.Round(100.0 * factors.Darkness * factors.Clouds * quality, MidpointRounding.AwayFromZero);

        return new HourScore(hour.Time, Math.Clamp(score, 0, 100), factors, Explain(hour, factors, bortle));
    }

    /// <summary>Nennt den Faktor mit dem groessten Verlust als kurzen Satz.</summary>
    private string Explain(HourConditions hour, FactorValues f, int bortle)
    {
        var losses = new (double Loss, Func<string> Text)[]
        {
            (1 - f.Darkness, () => "Noch nicht dunkel genug"),
            (1 - f.Clouds, () => $"Bewölkt: {Percent(Math.Max(hour.CloudLow, Math.Max(hour.CloudMid, hour.CloudHigh)))} % Wolken"),
            (weights.Moon * (1 - f.Moon), () => $"Heller Mond: {Percent(hour.MoonIllumination * 100)} % beleuchtet"),
            (weights.LightPollution * (1 - f.LightPollution), () => $"Lichtverschmutzung (Bortle {bortle})"),
            (weights.Atmosphere * (1 - f.Atmosphere), () => "Unruhige oder trübe Luft"),
            (weights.Comfort * (1 - f.Comfort), () => hour.Humidity > 85
                ? $"Taugefahr: {Percent(hour.Humidity)} % Luftfeuchte"
                : $"Windig: {Percent(hour.WindKmh)} km/h"),
        };

        var biggest = losses.MaxBy(l => l.Loss);
        return biggest.Loss < PerfectThreshold ? "Nahezu perfekte Bedingungen" : biggest.Text();
    }

    private static int Percent(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
