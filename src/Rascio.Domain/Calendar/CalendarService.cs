using Rascio.Domain.Sky;

namespace Rascio.Domain.Calendar;

/// <summary>
/// Weltraum-Kalender: fuehrt berechnete Ereignisse, Meteorschauer und Raketenstarts zusammen.
/// Faellt die Start-Quelle aus, bleibt der Rest des Kalenders vollstaendig.
/// </summary>
public sealed class CalendarService(IAstroEventSource astro, IMeteorShowerCatalog meteors, ILaunchSource launches, ISkyCalculator sky)
{
    public async Task<CalendarResult> GetAsync(
        DateTimeOffset from, DateTimeOffset to, IReadOnlySet<SkyEventType>? types, CancellationToken ct)
    {
        bool Wanted(SkyEventType type) => types is null || types.Contains(type);

        var events = new List<SkyEvent>();
        events.AddRange(astro.GetEvents(from, to));
        events.AddRange(meteors.GetShowers(from, to).Select(WithMoon));

        var launchesAvailable = true;
        if (Wanted(SkyEventType.RocketLaunch))
        {
            // Nur abfragen, wenn Starts gewuenscht sind: Launch Library erlaubt wenige Anfragen pro Stunde.
            var feed = await launches.GetUpcomingAsync(ct);
            launchesAvailable = feed.Available;
            events.AddRange(feed.Launches);
        }

        var result = events
            .Where(e => Wanted(e.Type) && e.Start >= from && e.Start < to)
            .OrderBy(e => e.Start)
            .ToList();

        return new CalendarResult(result, launchesAvailable);
    }

    // Bei Meteorschauern entscheidet der Mond ueber die Sichtbarkeit, daher steht seine Phase direkt dabei.
    private SkyEvent WithMoon(SkyEvent shower)
    {
        var percent = (int)Math.Round(sky.MoonIllumination(shower.Start) * 100, MidpointRounding.AwayFromZero);
        return shower with { Description = $"{shower.Description} Mond zu {percent} % beleuchtet." };
    }
}
