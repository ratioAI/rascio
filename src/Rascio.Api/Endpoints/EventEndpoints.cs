using Microsoft.AspNetCore.Http.HttpResults;
using Rascio.Api.RateLimiting;
using Rascio.Contracts.Calendar;
using Rascio.Domain.Calendar;

namespace Rascio.Api.Endpoints;

public static class EventEndpoints
{
    private static readonly TimeSpan DefaultRange = TimeSpan.FromDays(90);
    private static readonly TimeSpan MaxRange = TimeSpan.FromDays(400);

    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/api/v1/events").WithTags("Kalender").RequireRateLimiting(ApiRateLimiting.PolicyName).MapGet("/", GetEvents)
            .WithSummary("Weltraum-Kalender")
            .WithDescription("Mondphasen, Finsternisse, Meteorschauer, Oppositionen, Jahreszeiten und Raketenstarts. " +
                             "Ohne Angaben die nächsten 90 Tage. types: kommagetrennt, z. B. FullMoon,MeteorShower.");
        return app;
    }

    /// <summary>Weltraum-Kalender. Ohne Angaben: die naechsten 90 Tage, alle Typen.</summary>
    private static async Task<Results<Ok<CalendarDto>, ValidationProblem>> GetEvents(
        DateTimeOffset? from, DateTimeOffset? to, string? types,
        CalendarService calendar, TimeProvider clock, CancellationToken ct)
    {
        var start = from ?? clock.GetUtcNow();
        var end = to ?? start + DefaultRange;
        var errors = new Dictionary<string, string[]>();

        if (end <= start)
            errors["to"] = ["'to' muss nach 'from' liegen."];
        else if (end - start > MaxRange)
            errors["to"] = [$"Höchstens {MaxRange.Days} Tage pro Anfrage."];

        var typeSet = ParseTypes(types, out var invalid);
        if (invalid.Count > 0)
            errors["types"] = [$"Unbekannte Typen: {string.Join(", ", invalid)}. Erlaubt: {string.Join(", ", Enum.GetNames<SkyEventType>())}."];

        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var result = await calendar.GetAsync(start, end, typeSet, ct);
        return TypedResults.Ok(new CalendarDto(
            result.Events.Select(e => new SkyEventDto(e.Id, e.Type.ToString(), e.Title, e.Description, e.Start, e.End, e.Link)).ToList(),
            result.LaunchesAvailable));
    }

    private static HashSet<SkyEventType>? ParseTypes(string? raw, out List<string> invalid)
    {
        invalid = [];
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var set = new HashSet<SkyEventType>();
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Enum.TryParse<SkyEventType>(part, ignoreCase: true, out var type) && Enum.IsDefined(type))
                set.Add(type);
            else
                invalid.Add(part);
        }

        return set;
    }
}
