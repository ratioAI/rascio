using CosineKitty;

namespace Rascio.Infrastructure.Sky;

/// <summary>Umrechnung zwischen AstroTime (Astronomy Engine) und DateTimeOffset (UTC, ganze Sekunden).</summary>
internal static class AstroTimes
{
    public static AstroTime ToAstroTime(DateTimeOffset time) => new(time.UtcDateTime);

    public static DateTimeOffset ToDateTimeOffset(AstroTime time)
    {
        var utc = DateTime.SpecifyKind(time.ToUtcDateTime(), DateTimeKind.Utc);
        var remainder = utc.Ticks % TimeSpan.TicksPerSecond;
        var seconds = new DateTime(utc.Ticks - remainder, DateTimeKind.Utc);
        return new DateTimeOffset(remainder >= TimeSpan.TicksPerSecond / 2 ? seconds.AddSeconds(1) : seconds);
    }
}
