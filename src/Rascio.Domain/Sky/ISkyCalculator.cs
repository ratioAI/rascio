using Rascio.Domain.Geo;

namespace Rascio.Domain.Sky;

/// <summary>Zeitraum zwischen Sonnenuntergang (oder jetzt, falls schon dunkel) und Sonnenaufgang.</summary>
public sealed record NightWindow(DateTimeOffset Start, DateTimeOffset End);

/// <summary>Astronomische Berechnungen fuer einen Ort. Die Domain kennt nur diese Schnittstelle.</summary>
public interface ISkyCalculator
{
    /// <summary>Hoehe der Sonne ueber dem Horizont in Grad (negativ = unter dem Horizont).</summary>
    double SunAltitude(GridCell place, DateTimeOffset time);

    /// <summary>Hoehe des Mondes ueber dem Horizont in Grad.</summary>
    double MoonAltitude(GridCell place, DateTimeOffset time);

    /// <summary>Beleuchteter Anteil der Mondscheibe, 0 (Neumond) bis 1 (Vollmond).</summary>
    double MoonIllumination(DateTimeOffset time);

    /// <summary>
    /// Die naechste Nacht ab <paramref name="from"/>. Ist es schon dunkel, beginnt sie zur vollen Stunde.
    /// Null, wenn die Sonne in den naechsten Tagen nicht untergeht (Polargebiete).
    /// </summary>
    NightWindow? NextNight(GridCell place, DateTimeOffset from);
}
