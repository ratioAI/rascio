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

    public const string PerfectReason = "Nahezu perfekte Bedingungen";

    /// <summary>Ueberschrift ueber der Begruendung; entfaellt, wenn es nichts abzuziehen gibt.</summary>
    public static string? ReasonCaption(string reason) => reason == PerfectReason ? null : "Größter Abzug";

    public static string Time(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString("HH:mm", German);

    public static string Window(DateTimeOffset start, DateTimeOffset end, TimeZoneInfo zone) =>
        $"{Time(start, zone)}–{Time(end, zone)} Uhr";

    // Eigene Kuerzel: die Kultur-Daten (ICU) unterscheiden sich je nach System ("So" oder "So.").
    private static readonly string[] Weekdays = ["So.", "Mo.", "Di.", "Mi.", "Do.", "Fr.", "Sa."];

    /// <summary>Wochentag und Datum des Abends, an dem die Nacht beginnt, z. B. "Fr. 27.11.".</summary>
    public static string Day(DateTimeOffset nightStart, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(nightStart, zone);
        return $"{Weekdays[(int)local.DayOfWeek]} {local.ToString("dd.MM.", German)}";
    }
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
