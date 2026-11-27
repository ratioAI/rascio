using Rascio.Domain.Calendar;

namespace Rascio.Infrastructure.Calendar;

/// <summary>
/// Die grossen Meteorschauer nach dem Kalender der International Meteor Organization.
/// Die Maxima verschieben sich von Jahr zu Jahr um etwa einen Tag; angegeben ist das typische Datum.
/// </summary>
public sealed class MeteorShowerCatalog : IMeteorShowerCatalog
{
    private sealed record Shower(string Key, string Name, int Month, int Day, int Zhr);

    // ZHR: Meteore pro Stunde bei idealem Himmel und Radiant im Zenit. Real sieht man meist weniger.
    private static readonly Shower[] Showers =
    [
        new("quadrantiden", "Quadrantiden", 1, 4, 110),
        new("lyriden", "Lyriden", 4, 22, 18),
        new("eta-aquariiden", "Eta-Aquariiden", 5, 6, 50),
        new("perseiden", "Perseiden", 8, 13, 100),
        new("orioniden", "Orioniden", 10, 21, 20),
        new("leoniden", "Leoniden", 11, 17, 15),
        new("geminiden", "Geminiden", 12, 14, 150),
        new("ursiden", "Ursiden", 12, 22, 10),
    ];

    public IReadOnlyList<SkyEvent> GetShowers(DateTimeOffset from, DateTimeOffset to)
    {
        var result = new List<SkyEvent>();
        for (var year = from.Year; year <= to.Year; year++)
        {
            foreach (var s in Showers)
            {
                var peak = new DateTimeOffset(year, s.Month, s.Day, 0, 0, 0, TimeSpan.Zero);
                if (peak < from || peak >= to) continue;

                result.Add(new SkyEvent($"meteor-{s.Key}-{year}", SkyEventType.MeteorShower, s.Name,
                    $"Bis zu {s.Zhr} Meteore pro Stunde unter idealen Bedingungen. Maximum um den {s.Day}.{s.Month}., " +
                    "am besten nach Mitternacht.",
                    peak));
            }
        }

        return result.OrderBy(e => e.Start).ToList();
    }
}
