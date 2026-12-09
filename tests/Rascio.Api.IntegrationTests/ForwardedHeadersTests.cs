using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Rascio.Api.IntegrationTests;

/// <summary>
/// Hinter dem Azure-Eingang kommen alle Anfragen vom Proxy. Das Rate-Limit muss trotzdem pro Client gelten,
/// und ein Client darf sich ueber einen selbst gesetzten Header keine fremde IP geben.
/// </summary>
public class ForwardedHeadersTests
{
    // Standard aus appsettings.json. Bewusst nicht per Test-Einstellung gesenkt:
    // der Wert wird vor Build() gelesen, wo Test-Einstellungen bei Minimal Hosting nicht sicher greifen.
    private const int PermitPerMinute = 60;

    // Wie in Azure: Jede Anfrage kommt vom Envoy-Proxy des Eingangs, nicht vom Client und nicht von localhost.
    private static readonly IPAddress AzureIngress = IPAddress.Parse("100.100.0.5");

    [Fact]
    public async Task Forwarded_client_ips_get_separate_limits()
    {
        using var factory = new RascioApiFactory();
        var api = WithForwardedHeaders(factory);

        await ExhaustLimitAsync(api, "203.0.113.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, await GetEventsAsync(api, "203.0.113.1"));
        Assert.Equal(HttpStatusCode.OK, await GetEventsAsync(api, "203.0.113.2"));
    }

    [Fact]
    public async Task Only_the_ip_appended_by_the_proxy_counts()
    {
        using var factory = new RascioApiFactory();
        var api = WithForwardedHeaders(factory);

        await ExhaustLimitAsync(api, "198.51.100.1, 203.0.113.7");

        // Ein gefaelschter linker Teil hilft nicht ...
        Assert.Equal(HttpStatusCode.TooManyRequests, await GetEventsAsync(api, "198.51.100.2, 203.0.113.7"));
        // ... aber eine andere vom Proxy angehaengte IP bekommt ihr eigenes Limit.
        Assert.Equal(HttpStatusCode.OK, await GetEventsAsync(api, "198.51.100.1, 203.0.113.8"));
    }

    [Fact]
    public async Task Forwarded_header_is_ignored_when_disabled()
    {
        using var factory = new RascioApiFactory();
        var api = factory;

        await ExhaustLimitAsync(api, "203.0.113.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, await GetEventsAsync(api, "203.0.113.2"));
    }

    private static WebApplicationFactory<Program> WithForwardedHeaders(RascioApiFactory factory) =>
        factory.WithWebHostBuilder(builder => builder.UseSetting("ForwardedHeaders:Enabled", "true"));

    private static async Task ExhaustLimitAsync(WebApplicationFactory<Program> api, string forwardedFor)
    {
        for (var i = 0; i < PermitPerMinute; i++)
            Assert.Equal(HttpStatusCode.OK, await GetEventsAsync(api, forwardedFor));
    }

    private static async Task<HttpStatusCode> GetEventsAsync(WebApplicationFactory<Program> api, string forwardedFor)
    {
        var result = await api.Server.SendAsync(http =>
        {
            http.Request.Method = HttpMethods.Get;
            http.Request.Path = "/api/v1/events";
            http.Request.Headers["X-Forwarded-For"] = forwardedFor;
            http.Connection.RemoteIpAddress = AzureIngress;
        });
        return (HttpStatusCode)result.Response.StatusCode;
    }
}
