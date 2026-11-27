using System.Globalization;
using CosineKitty;
using Rascio.Domain.Calendar;
using Rascio.Infrastructure.Sky;

namespace Rascio.Infrastructure.Calendar;

/// <summary>
/// Berechnet Kalender-Ereignisse lokal mit der Astronomy Engine: Voll- und Neumond, Finsternisse,
/// Oppositionen der aeusseren Planeten und Jahreszeiten (Nordhalbkugel).
/// </summary>
public sealed class AstroEventCalculator : IAstroEventSource
{
    private static readonly (Body Body, string Name, bool NeedsOptics)[] OuterPlanets =
    [
        (Body.Mars, "Mars", false),
        (Body.Jupiter, "Jupiter", false),
        (Body.Saturn, "Saturn", false),
        (Body.Uranus, "Uranus", true),
        (Body.Neptune, "Neptun", true),
    ];

    public IReadOnlyList<SkyEvent> GetEvents(DateTimeOffset from, DateTimeOffset to)
    {
        var events = new List<SkyEvent>();
        events.AddRange(MoonPhases(from, to));
        events.AddRange(LunarEclipses(from, to));
        events.AddRange(SolarEclipses(from, to));
        events.AddRange(Oppositions(from, to));
        events.AddRange(Seasons(from, to));

        return events.Where(e => e.Start >= from && e.Start < to).OrderBy(e => e.Start).ToList();
    }

    private static IEnumerable<SkyEvent> MoonPhases(DateTimeOffset from, DateTimeOffset to)
    {
        for (var mq = Astronomy.SearchMoonQuarter(AstroTimes.ToAstroTime(from));
             AstroTimes.ToDateTimeOffset(mq.time) < to;
             mq = Astronomy.NextMoonQuarter(mq))
        {
            var time = AstroTimes.ToDateTimeOffset(mq.time);
            switch (mq.quarter)
            {
                case 0:
                    yield return new SkyEvent($"moon-new-{Day(time)}", SkyEventType.NewMoon, "Neumond",
                        "Dunkelste Nächte des Monats: beste Zeit für Milchstraße und Deep-Sky.", time);
                    break;
                case 2:
                    yield return new SkyEvent($"moon-full-{Day(time)}", SkyEventType.FullMoon, "Vollmond",
                        "Heller Mond die ganze Nacht: schlecht für Deep-Sky, gut für Mondbeobachtung.", time);
                    break;
            }
        }
    }

    private static IEnumerable<SkyEvent> LunarEclipses(DateTimeOffset from, DateTimeOffset to)
    {
        for (var e = Astronomy.SearchLunarEclipse(AstroTimes.ToAstroTime(from));
             AstroTimes.ToDateTimeOffset(e.peak) < to;
             e = Astronomy.NextLunarEclipse(e.peak))
        {
            var title = e.kind switch
            {
                EclipseKind.Total => "Totale Mondfinsternis",
                EclipseKind.Partial => "Partielle Mondfinsternis",
                _ => "Halbschatten-Mondfinsternis",
            };
            var peak = AstroTimes.ToDateTimeOffset(e.peak);
            yield return new SkyEvent($"eclipse-lunar-{Day(peak)}", SkyEventType.LunarEclipse, title,
                "Höhepunkt der Finsternis. Sichtbar überall, wo der Mond zu dieser Zeit über dem Horizont steht.",
                peak, peak.AddMinutes(e.sd_penum));
        }
    }

    private static IEnumerable<SkyEvent> SolarEclipses(DateTimeOffset from, DateTimeOffset to)
    {
        for (var e = Astronomy.SearchGlobalSolarEclipse(AstroTimes.ToAstroTime(from));
             AstroTimes.ToDateTimeOffset(e.peak) < to;
             e = Astronomy.NextGlobalSolarEclipse(e.peak))
        {
            var title = e.kind switch
            {
                EclipseKind.Total => "Totale Sonnenfinsternis",
                EclipseKind.Annular => "Ringförmige Sonnenfinsternis",
                _ => "Partielle Sonnenfinsternis",
            };
            var where = double.IsNaN(e.latitude)
                ? "Nur als partielle Finsternis in Polnähe sichtbar."
                : string.Create(CultureInfo.InvariantCulture,
                    $"Zentral bei {Math.Abs(e.latitude):0}° {(e.latitude >= 0 ? "N" : "S")}, {Math.Abs(e.longitude):0}° {(e.longitude >= 0 ? "O" : "W")}.");
            var peak = AstroTimes.ToDateTimeOffset(e.peak);
            yield return new SkyEvent($"eclipse-solar-{Day(peak)}", SkyEventType.SolarEclipse, title,
                $"{where} Nie ohne Schutzbrille in die Sonne schauen.", peak);
        }
    }

    private static IEnumerable<SkyEvent> Oppositions(DateTimeOffset from, DateTimeOffset to)
    {
        foreach (var (body, name, needsOptics) in OuterPlanets)
        {
            // Relative Laenge 0: Erde und Planet stehen von der Sonne aus gesehen in einer Linie = Opposition.
            var t = Astronomy.SearchRelativeLongitude(body, 0.0, AstroTimes.ToAstroTime(from));
            while (AstroTimes.ToDateTimeOffset(t) < to)
            {
                var time = AstroTimes.ToDateTimeOffset(t);
                var description = needsOptics
                    ? "Steht der Sonne gegenüber und ist die ganze Nacht zu sehen. Mit Fernglas oder Teleskop."
                    : "Steht der Sonne gegenüber: die ganze Nacht sichtbar und so hell wie im ganzen Jahr nicht.";
                yield return new SkyEvent($"opposition-{name.ToLowerInvariant()}-{Day(time)}", SkyEventType.Opposition,
                    $"{name} in Opposition", description, time);

                t = Astronomy.SearchRelativeLongitude(body, 0.0, t.AddDays(30));
            }
        }
    }

    private static IEnumerable<SkyEvent> Seasons(DateTimeOffset from, DateTimeOffset to)
    {
        for (var year = from.Year; year <= to.Year; year++)
        {
            var s = Astronomy.Seasons(year);
            yield return Season(year, "spring", "Frühlingsanfang", "Tag und Nacht sind gleich lang.", s.mar_equinox);
            yield return Season(year, "summer", "Sommeranfang", "Kürzeste Nacht des Jahres.", s.jun_solstice);
            yield return Season(year, "autumn", "Herbstanfang", "Tag und Nacht sind gleich lang.", s.sep_equinox);
            yield return Season(year, "winter", "Winteranfang", "Längste Nacht des Jahres.", s.dec_solstice);
        }
    }

    private static SkyEvent Season(int year, string key, string title, string description, AstroTime time) =>
        new($"season-{key}-{year}", SkyEventType.Season, title, description, AstroTimes.ToDateTimeOffset(time));

    private static string Day(DateTimeOffset time) => time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
