namespace Rascio.Contracts.Calendar;

/// <summary>
/// Ein Kalendereintrag. Type ist einer von: FullMoon, NewMoon, LunarEclipse, SolarEclipse,
/// MeteorShower, Opposition, Season, RocketLaunch. Zeiten in UTC.
/// </summary>
public sealed record SkyEventDto(
    string Id,
    string Type,
    string Title,
    string Description,
    DateTimeOffset Start,
    DateTimeOffset? End,
    string? Link);

public sealed record CalendarDto(IReadOnlyList<SkyEventDto> Events, bool LaunchesAvailable);
