namespace Rascio.Contracts.Scores;

// Vertraege zwischen API, App und Web-Demo. Bewusst reine Datenklassen ohne Logik.

public sealed record HourConditionsDto(
    DateTimeOffset Time,
    double SunAltitude, double MoonAltitude, double MoonIllumination,
    double CloudLow, double CloudMid, double CloudHigh,
    double Humidity, double WindKmh, int? Seeing, int? Transparency);

public sealed record ScorePreviewRequest(int Bortle, IReadOnlyList<HourConditionsDto> Hours);

public sealed record FactorsDto(double Darkness, double Clouds, double Moon, double LightPollution, double Atmosphere, double Comfort);

public sealed record HourScoreDto(DateTimeOffset Time, int Score, string Reason, FactorsDto Factors);

public sealed record NightScoreDto(
    int Score,
    DateTimeOffset BestWindowStart,
    DateTimeOffset BestWindowEnd,
    string Reason,
    bool SummerMode,
    IReadOnlyList<HourScoreDto> Hours);
