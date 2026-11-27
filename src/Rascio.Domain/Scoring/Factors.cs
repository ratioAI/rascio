namespace Rascio.Domain.Scoring;

/// <summary>
/// Die einzelnen Faktoren des Astro-Scores. Jeder Faktor liefert einen Wert
/// zwischen 0 (schlecht) und 1 (perfekt). Reine Funktionen ohne Abhaengigkeiten.
/// </summary>
public static class Factors
{
    /// <summary>
    /// D: 0 solange die Sonne ueber -12 Grad steht, linear bis 1 bei -18 Grad.
    /// Im Sommermodus (keine astronomische Nacht) reicht die Rampe von -6 bis -12 Grad.
    /// </summary>
    public static double Darkness(double sunAltitude, bool summerMode)
    {
        var (start, end) = summerMode ? (-6.0, -12.0) : (-12.0, -18.0);
        return Clamp01((start - sunAltitude) / (start - end));
    }

    /// <summary>
    /// W: tiefe Wolken wiegen voll, mittlere zu 80 %, hohe zu 50 %. Angaben in Prozent.
    /// </summary>
    public static double Clouds(double low, double mid, double high) =>
        Clamp01(1.0 - (1.0 * low + 0.8 * mid + 0.5 * high) / 100.0);

    /// <summary>
    /// M: 1 minus beleuchteter Anteil mal Sichtbarkeit. Die Sichtbarkeit steigt
    /// linear von 0 am Horizont bis 1 bei 15 Grad Hoehe.
    /// </summary>
    public static double Moon(double illuminatedFraction, double moonAltitude)
    {
        var visibility = Clamp01(moonAltitude / 15.0);
        return Clamp01(1.0 - Clamp01(illuminatedFraction) * visibility);
    }

    /// <summary>
    /// L: Bortle 1 ergibt 1,0, Bortle 9 ergibt 0,1, linear dazwischen.
    /// </summary>
    public static double LightPollution(int bortle)
    {
        if (bortle is < 1 or > 9)
            throw new ArgumentOutOfRangeException(nameof(bortle), bortle, "Bortle muss zwischen 1 und 9 liegen.");
        return 1.0 - (bortle - 1) * 0.9 / 8.0;
    }

    /// <summary>
    /// T: Mittelwert aus Seeing und Transparenz (7Timer-Skala 1 bester bis 8 schlechtester Wert).
    /// Fehlende Werte zaehlen neutral mit 0,5.
    /// </summary>
    public static double Atmosphere(int? seeing, int? transparency) =>
        (Normalize7Timer(seeing) + Normalize7Timer(transparency)) / 2.0;

    /// <summary>
    /// F: Abzug ab 85 % Luftfeuchte (Taugefahr) und ab 25 km/h Wind.
    /// Jeder Teilfaktor sinkt hoechstens auf 0,5; beide werden multipliziert.
    /// </summary>
    public static double Comfort(double humidity, double windKmh)
    {
        var humidityFactor = 1.0 - 0.5 * Clamp01((humidity - 85.0) / 15.0);
        var windFactor = 1.0 - 0.5 * Clamp01((windKmh - 25.0) / 25.0);
        return humidityFactor * windFactor;
    }

    private static double Normalize7Timer(int? value) =>
        value is null ? 0.5 : Clamp01((8.0 - value.Value) / 7.0);

    private static double Clamp01(double value) => Math.Clamp(value, 0.0, 1.0);
}
