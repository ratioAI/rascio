namespace Rascio.Domain.Calendar;

public enum SkyEventType
{
    FullMoon,
    NewMoon,
    LunarEclipse,
    SolarEclipse,
    MeteorShower,
    Opposition,
    Season,
    RocketLaunch,
}

/// <summary>Ein Eintrag im Weltraum-Kalender. Start ist der Hoehepunkt bzw. Startzeitpunkt (UTC).</summary>
public sealed record SkyEvent(
    string Id,
    SkyEventType Type,
    string Title,
    string Description,
    DateTimeOffset Start,
    DateTimeOffset? End = null,
    string? Link = null);

/// <summary>Berechnete Ereignisse: Mondphasen, Finsternisse, Oppositionen, Jahreszeiten.</summary>
public interface IAstroEventSource
{
    IReadOnlyList<SkyEvent> GetEvents(DateTimeOffset from, DateTimeOffset to);
}

/// <summary>Meteorschauer aus einem festen Katalog.</summary>
public interface IMeteorShowerCatalog
{
    IReadOnlyList<SkyEvent> GetShowers(DateTimeOffset from, DateTimeOffset to);
}

/// <summary>Raketenstarts. Available ist false, wenn die Quelle gerade nicht erreichbar ist.</summary>
public sealed record LaunchFeed(IReadOnlyList<SkyEvent> Launches, bool Available)
{
    public static LaunchFeed Unavailable { get; } = new([], false);
}

public interface ILaunchSource
{
    Task<LaunchFeed> GetUpcomingAsync(CancellationToken ct);
}

public sealed record CalendarResult(IReadOnlyList<SkyEvent> Events, bool LaunchesAvailable);
