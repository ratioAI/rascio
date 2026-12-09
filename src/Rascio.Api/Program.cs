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
