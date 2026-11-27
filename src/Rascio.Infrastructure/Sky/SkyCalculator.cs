using CosineKitty;
using Rascio.Domain.Geo;
using Rascio.Domain.Sky;

namespace Rascio.Infrastructure.Sky;

/// <summary>
/// Himmelsberechnungen mit der Astronomy Engine (lokal, ohne externe API).
/// Hoehen sind geometrisch, also ohne Refraktion, passend zu den Daemmerungsgrenzen von -12 und -18 Grad.
/// </summary>
public sealed class SkyCalculator : ISkyCalculator
{
    private const double SearchLimitDays = 2.0;
    private const double SunriseToleranceMinutes = 1.0;

    public double SunAltitude(GridCell place, DateTimeOffset time) => Altitude(Body.Sun, place, time);

    public double MoonAltitude(GridCell place, DateTimeOffset time) => Altitude(Body.Moon, place, time);

    public double MoonIllumination(DateTimeOffset time) =>
        Astronomy.Illumination(Body.Moon, ToAstroTime(time)).phase_fraction;

    public NightWindow? NextNight(GridCell place, DateTimeOffset from)
    {
        var observer = ToObserver(place);
        var start = ToAstroTime(from);

        var nextRise = Astronomy.SearchRiseSet(Body.Sun, observer, Direction.Rise, start, SearchLimitDays);
        var nextSet = Astronomy.SearchRiseSet(Body.Sun, observer, Direction.Set, start, SearchLimitDays);
        if (nextRise is null || nextSet is null)
            return null; // Polartag oder Polarnacht

        // Kommt der Sonnenaufgang vor dem Untergang, ist es gerade Nacht. Liegt der Aufgang aber
        // praktisch auf dem Startzeitpunkt, ist diese Nacht vorbei und die naechste ist gemeint.
        var minutesToRise = (nextRise.ut - start.ut) * 24 * 60;
        if (nextRise.ut < nextSet.ut && minutesToRise > SunriseToleranceMinutes)
            return new NightWindow(FloorToHour(from), ToDateTimeOffset(nextRise));

        var riseAfterSet = Astronomy.SearchRiseSet(Body.Sun, observer, Direction.Rise, nextSet, SearchLimitDays);
        return riseAfterSet is null
            ? null
            : new NightWindow(ToDateTimeOffset(nextSet), ToDateTimeOffset(riseAfterSet));
    }

    private static double Altitude(Body body, GridCell place, DateTimeOffset time)
    {
        var observer = ToObserver(place);
        var astroTime = ToAstroTime(time);
        var equ = Astronomy.Equator(body, astroTime, observer, EquatorEpoch.OfDate, Aberration.Corrected);
        return Astronomy.Horizon(astroTime, observer, equ.ra, equ.dec, Refraction.None).altitude;
    }

    private static Observer ToObserver(GridCell place) => new(place.Latitude, place.Longitude, 0.0);

    private static AstroTime ToAstroTime(DateTimeOffset time) => new(time.UtcDateTime);

    // Auf ganze Sekunden gerundet; genauer ist die Vorhersage ohnehin nicht.
    private static DateTimeOffset ToDateTimeOffset(AstroTime time)
    {
        var utc = DateTime.SpecifyKind(time.ToUtcDateTime(), DateTimeKind.Utc);
        var seconds = new DateTime(utc.Ticks - utc.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        return new DateTimeOffset(utc.Ticks % TimeSpan.TicksPerSecond >= TimeSpan.TicksPerSecond / 2 ? seconds.AddSeconds(1) : seconds);
    }

    private static DateTimeOffset FloorToHour(DateTimeOffset time)
    {
        var utc = time.ToUniversalTime();
        return new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, TimeSpan.Zero);
    }
}
