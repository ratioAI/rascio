using System.Globalization;

namespace Rascio.App.Core.Formatting;

public enum ScoreRating { Poor, Moderate, Good, Excellent }

/// <summary>Texte und Zeitangaben fuer die Oberflaeche. Die API liefert UTC, angezeigt wird Ortszeit.</summary>
public static class ScoreText
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    public static ScoreRating Rate(int score) => score switch
    {
        >= 75 => ScoreRating.Excellent,
        >= 50 => ScoreRating.Good,
        >= 25 => ScoreRating.Moderate,
        _ => ScoreRating.Poor,
    };

    public static string Label(ScoreRating rating) => rating switch
    {
        ScoreRating.Excellent => "Sehr gut",
        ScoreRating.Good => "Gut",
        ScoreRating.Moderate => "Mäßig",
        _ => "Schlecht",
    };

    public static string Time(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString("HH:mm", German);

    public static string Window(DateTimeOffset start, DateTimeOffset end, TimeZoneInfo zone) =>
        $"{Time(start, zone)}–{Time(end, zone)} Uhr";

    /// <summary>Wochentag und Datum des Abends, an dem die Nacht beginnt, z. B. "Fr. 27.11.".</summary>
    public static string Day(DateTimeOffset nightStart, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(nightStart, zone).ToString("ddd dd.MM.", German);
}

public sealed record BortleOption(int Value, string Label);

public static class BortleText
{
    public static IReadOnlyList<BortleOption> Options { get; } =
    [
        new(1, "1 – Perfekt dunkel"),
        new(2, "2 – Sehr dunkel"),
        new(3, "3 – Ländlich"),
        new(4, "4 – Land, Übergang zum Vorort"),
        new(5, "5 – Vorort"),
        new(6, "6 – Heller Vorort"),
        new(7, "7 – Stadtrand"),
        new(8, "8 – Stadt"),
        new(9, "9 – Innenstadt"),
    ];
}
