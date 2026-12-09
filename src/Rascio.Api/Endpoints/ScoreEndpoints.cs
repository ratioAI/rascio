using Microsoft.AspNetCore.Http.HttpResults;
using Rascio.Api.RateLimiting;
using Rascio.Contracts.Scores;
using Rascio.Domain.Forecast;
using Rascio.Domain.Geo;
using Rascio.Domain.Scoring;

namespace Rascio.Api.Endpoints;

public static class ScoreEndpoints
{
    private const int MaxHours = 48;
    private const int DefaultBortle = 4;

    public static IEndpointRouteBuilder MapScoreEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/score").WithTags("Score").RequireRateLimiting(ApiRateLimiting.PolicyName);

        group.MapGet("/", Tonight)
            .WithSummary("Score für heute Nacht")
            .WithDescription("Nacht-Score 0–100 für den Ort mit Stundenverlauf, bestem 2-Stunden-Fenster und Begründung. " +
                             "Koordinaten werden auf 0,1° gerundet. bortle (1–9) ist optional, Standard 4.");
        group.MapGet("/week", Week)
            .WithSummary("Die nächsten 7 Nächte")
            .WithDescription("Kurzfassung der kommenden Nächte mit Stunden-Scores, solange die Wettervorhersage reicht.");

        // Rechnet einen Score aus selbst gelieferten Bedingungen, ohne externe Quellen.
        group.MapPost("/preview", Preview)
            .WithSummary("Score aus eigenen Bedingungen")
            .WithDescription("Rechnet den Score für selbst gelieferte Stundenwerte, ohne externe Quellen. Zum Ausprobieren der Formel.");

        return app;
    }

    private static async Task<Results<Ok<NightScoreDto>, ValidationProblem, ProblemHttpResult>> Tonight(
        double lat, double lon, int? bortle, ForecastService forecast, TimeProvider clock, CancellationToken ct)
    {
        var errors = ValidateLocation(lat, lon, bortle);
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var cell = GridCell.From(lat, lon);
        NightForecast? night;
        try
        {
            night = await forecast.TonightAsync(cell, bortle ?? DefaultBortle, clock.GetUtcNow(), ct);
        }
        catch (Exception ex) when (IsSourceOutage(ex, ct))
        {
            return SourceUnavailable();
        }

        return night is null
            ? TypedResults.Problem("Für diesen Ort gibt es in den nächsten zwei Tagen keine Nacht mit Wetterdaten.",
                statusCode: StatusCodes.Status404NotFound)
            : TypedResults.Ok(ToDto(night));
    }

    private static async Task<Results<Ok<WeekScoreDto>, ValidationProblem, ProblemHttpResult>> Week(
        double lat, double lon, int? bortle, ForecastService forecast, TimeProvider clock, CancellationToken ct)
    {
        var errors = ValidateLocation(lat, lon, bortle);
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        IReadOnlyList<NightForecast> nights;
        try
        {
            nights = await forecast.WeekAsync(GridCell.From(lat, lon), bortle ?? DefaultBortle, clock.GetUtcNow(), ct);
        }
        catch (Exception ex) when (IsSourceOutage(ex, ct))
        {
            return SourceUnavailable();
        }

        return TypedResults.Ok(new WeekScoreDto(nights
            .Select(n => new NightSummaryDto(n.Window.Start, n.Window.End, n.Score.BestWindow.Score,
                n.Score.BestWindow.Reason, n.Score.BestWindow.Start, n.Score.Hours.Select(h => h.Score).ToList()))
            .ToList()));
    }

    private static Results<Ok<NightScoreDto>, ValidationProblem> Preview(ScorePreviewRequest request, NightScorer scorer)
    {
        var errors = ValidatePreview(request);
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var night = scorer.ScoreNight(request.Hours.Select(ToDomain).ToList(), request.Bortle);
        var start = night.Hours[0].Time;
        var end = night.Hours[^1].Time.AddHours(1);
        var seeing = request.Hours.Any(h => h.Seeing is not null || h.Transparency is not null);

        return TypedResults.Ok(ToDto(night, start, end, seeing));
    }

    // Wetterquelle nicht erreichbar oder Timeout. Abbruch durch den Client zaehlt nicht dazu.
    private static bool IsSourceOutage(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested);

    private static ProblemHttpResult SourceUnavailable() =>
        TypedResults.Problem("Wetterdaten sind gerade nicht verfügbar. Bitte später erneut versuchen.",
            statusCode: StatusCodes.Status503ServiceUnavailable);

    private static Dictionary<string, string[]> ValidateLocation(double lat, double lon, int? bortle)
    {
        var errors = new Dictionary<string, string[]>();
        if (lat is < -90 or > 90) errors["lat"] = ["Breite muss zwischen -90 und 90 liegen."];
        if (lon is < -180 or > 180) errors["lon"] = ["Länge muss zwischen -180 und 180 liegen."];
        if (bortle is < 1 or > 9) errors["bortle"] = ["Bortle muss zwischen 1 und 9 liegen."];
        return errors;
    }

    private static Dictionary<string, string[]> ValidatePreview(ScorePreviewRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Bortle is < 1 or > 9)
            errors[nameof(request.Bortle)] = ["Bortle muss zwischen 1 und 9 liegen."];

        if (request.Hours is null || request.Hours.Count == 0)
            errors[nameof(request.Hours)] = ["Mindestens eine Stunde ist nötig."];
        else if (request.Hours.Count > MaxHours)
            errors[nameof(request.Hours)] = [$"Höchstens {MaxHours} Stunden pro Anfrage."];

        return errors;
    }

    private static HourConditions ToDomain(HourConditionsDto h) => new(
        h.Time, h.SunAltitude, h.MoonAltitude, h.MoonIllumination,
        h.CloudLow, h.CloudMid, h.CloudHigh, h.Humidity, h.WindKmh, h.Seeing, h.Transparency);

    private static NightScoreDto ToDto(NightForecast night) =>
        ToDto(night.Score, night.Window.Start, night.Window.End, night.SeeingAvailable);

    private static NightScoreDto ToDto(NightScore night, DateTimeOffset start, DateTimeOffset end, bool seeingAvailable) => new(
        Score: night.BestWindow.Score,
        Reason: night.BestWindow.Reason,
        NightStart: start,
        NightEnd: end,
        BestWindowStart: night.BestWindow.Start,
        BestWindowEnd: night.BestWindow.End,
        SummerMode: night.SummerMode,
        SeeingAvailable: seeingAvailable,
        Hours: night.Hours.Select(h => new HourScoreDto(
            h.Time, h.Score, h.Reason,
            new FactorsDto(h.Factors.Darkness, h.Factors.Clouds, h.Factors.Moon,
                           h.Factors.LightPollution, h.Factors.Atmosphere, h.Factors.Comfort))).ToList());
}
