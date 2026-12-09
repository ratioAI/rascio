using System.Threading.RateLimiting;

namespace Rascio.Api.RateLimiting;

/// <summary>
/// Begrenzt Anfragen pro IP-Adresse, Abschnitt "RateLimiting" in appsettings.json.
/// Jede neue Koordinate löst Abrufe bei den Wetterdiensten aus, deshalb braucht die öffentliche API ein Limit.
/// </summary>
public static class ApiRateLimiting
{
    public const string PolicyName = "api";
    private const int DefaultPermitPerMinute = 60;

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitPerMinute = configuration.GetValue("RateLimiting:PermitPerMinute", DefaultPermitPerMinute);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Hinter einem Reverse Proxy setzt Program.cs die echte Client-IP (Schalter ForwardedHeaders:Enabled),
            // sonst teilen sich alle Nutzer ein Limit.
            options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unbekannt",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });

        return services;
    }
}
