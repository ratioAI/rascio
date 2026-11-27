using Rascio.Contracts.Scores;
using Rascio.Domain.Scoring;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Rascio.Api.Endpoints;

public static class ScoreEndpoints
{
    private const int MaxHours = 48;

    public static IEndpointRouteBuilder MapScoreEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/score").WithTags("Score");

        // Rechnet einen Score aus selbst gelieferten Bedingungen.
        // Dient zum Ausprobieren der Score-Engine, bevor die Wetterquellen angebunden sind.
        group.MapPost("/preview", Preview);

        return app;
    }

    private static Results<Ok<NightScoreDto>, ValidationProblem> Preview(ScorePreviewRequest request, NightScorer scorer)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var night = scorer.ScoreNight(request.Hours.Select(ToDomain).ToList(), request.Bortle);
        return TypedResults.Ok(ToDto(night));
    }

    private static Dictionary<string, string[]> Validate(ScorePreviewRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Bortle is < 1 or > 9)
            errors[nameof(request.Bortle)] = ["Bortle muss zwischen 1 und 9 liegen."];

        if (request.Hours is null || request.Hours.Count == 0)
            errors[nameof(request.Hours)] = ["Mindestens eine Stunde ist noetig."];
        else if (request.Hours.Count > MaxHours)
            errors[nameof(request.Hours)] = [$"Hoechstens {MaxHours} Stunden pro Anfrage."];

        return errors;
    }

    private static HourConditions ToDomain(HourConditionsDto h) => new(
        h.Time, h.SunAltitude, h.MoonAltitude, h.MoonIllumination,
        h.CloudLow, h.CloudMid, h.CloudHigh, h.Humidity, h.WindKmh, h.Seeing, h.Transparency);

    private static NightScoreDto ToDto(NightScore night) => new(
        Score: night.BestWindow.Score,
        BestWindowStart: night.BestWindow.Start,
        BestWindowEnd: night.BestWindow.End,
        Reason: night.BestWindow.Reason,
        SummerMode: night.SummerMode,
        Hours: night.Hours.Select(h => new HourScoreDto(
            h.Time, h.Score, h.Reason,
            new FactorsDto(h.Factors.Darkness, h.Factors.Clouds, h.Factors.Moon,
                           h.Factors.LightPollution, h.Factors.Atmosphere, h.Factors.Comfort))).ToList());
}
