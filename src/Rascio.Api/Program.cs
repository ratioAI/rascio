using Microsoft.AspNetCore.HttpOverrides;
using Rascio.Api.Endpoints;
using Rascio.Api.RateLimiting;
using Rascio.Api.Scoring;
using Rascio.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddScoring(builder.Configuration);
builder.Services.AddRascioInfrastructure(builder.Configuration);
builder.Services.AddApiRateLimiting(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Hinter dem Eingang von Azure Container Apps (Envoy) kommt jede Anfrage vom Proxy.
// Envoy haengt die echte Client-IP rechts an X-Forwarded-For an; nur dieser Eintrag zaehlt (ForwardLimit = 1),
// damit ein Client sich mit einem selbst gesetzten Header keine fremde IP geben kann.
// Die Proxy-Liste bleibt leer, weil der Container nur ueber den Azure-Eingang erreichbar ist.
// Lokal und in Docker bleibt der Schalter aus. Erst nach Build() gelesen, damit Test-Einstellungen greifen.
if (app.Configuration.GetValue<bool>("ForwardedHeaders:Enabled"))
{
    var forwarding = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        ForwardLimit = 1,
    };
    forwarding.KnownIPNetworks.Clear();
    forwarding.KnownProxies.Clear();
    app.UseForwardedHeaders(forwarding);
}

app.UseRateLimiter();

app.MapHealthChecks("/health");

// API-Doku: /openapi/v1.json und die interaktive Oberflaeche unter /scalar.
// Bewusst auch in Produktion offen: die API ist oeffentlich und zum Ausprobieren gedacht.
app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("Rascio API"));
app.MapScoreEndpoints();
app.MapEventEndpoints();

app.Run();

// Sichtbar machen fuer WebApplicationFactory in den Integrationstests.
public partial class Program;
