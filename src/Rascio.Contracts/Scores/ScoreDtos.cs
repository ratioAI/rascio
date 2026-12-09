namespace Rascio.Contracts.Scores;

// Vertraege zwischen API, App und Web-Demo. Bewusst reine Datenklassen ohne Logik.
// Alle Zeiten sind UTC; die App rechnet sie in Ortszeit um.

public sealed record HourConditionsDto(
    DateTimeOffset Time,
    double SunAltitude, double MoonAltitude, double MoonIllumination,
    double CloudLow, double CloudMid, double CloudHigh,
    double Humidity, double WindKmh, int? Seeing, int? Transparency);

public sealed record ScorePreviewRequest(int Bortle, IReadOnlyList<HourConditionsDto> Hours);

public sealed record FactorsDto(double Darkness, double Clouds, double Moon, double LightPollution, double Atmosphere, double Comfort);

public sealed record HourScoreDto(DateTimeOffset Time, int Score, string Reason, FactorsDto Factors);

/// <summary>Eine Nacht mit Stundenverlauf. Score ist der Wert des besten 2-Stunden-Fensters.</summary>
public sealed record NightScoreDto(
    int Score,
    string Reason,
    DateTimeOffset NightStart,
    DateTimeOffset NightEnd,
    DateTimeOffset BestWindowStart,
    DateTimeOffset BestWindowEnd,
    bool SummerMode,
    bool SeeingAvailable,
    IReadOnlyList<HourScoreDto> Hours);

/// <summary>
/// Kurzfassung einer Nacht fuer die 7-Tage-Vorschau. HourScores ist der Stundenverlauf fuer den Mini-Verlauf;
/// null bei aelteren API-Versionen.
/// </summary>
public sealed record NightSummaryDto(
    DateTimeOffset NightStart,
    DateTimeOffset NightEnd,
    int Score,
    string Reason,
    DateTimeOffset BestWindowStart,
    IReadOnlyList<int>? HourScores = null);

public sealed record WeekScoreDto(IReadOnlyList<NightSummaryDto> Nights);
