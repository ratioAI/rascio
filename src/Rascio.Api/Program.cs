using Rascio.Api.Endpoints;
using Rascio.Api.Scoring;
using Rascio.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddScoring(builder.Configuration);
builder.Services.AddRascioInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthChecks("/health");
app.MapScoreEndpoints();
app.MapEventEndpoints();

app.Run();

// Sichtbar machen fuer WebApplicationFactory in den Integrationstests.
public partial class Program;
