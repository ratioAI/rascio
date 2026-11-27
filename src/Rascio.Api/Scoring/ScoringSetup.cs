using Rascio.Domain.Calendar;
using Rascio.Domain.Forecast;
using Rascio.Domain.Scoring;

namespace Rascio.Api.Scoring;

/// <summary>Gewichte aus appsettings.json, Abschnitt "Scoring:Weights".</summary>
public sealed class ScoringOptions
{
    public WeightOptions Weights { get; set; } = new();

    public sealed class WeightOptions
    {
        public double Moon { get; set; } = ScoreWeights.Default.Moon;
        public double LightPollution { get; set; } = ScoreWeights.Default.LightPollution;
        public double Atmosphere { get; set; } = ScoreWeights.Default.Atmosphere;
        public double Comfort { get; set; } = ScoreWeights.Default.Comfort;
    }
}

public static class ScoringSetup
{
    public static IServiceCollection AddScoring(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Scoring").Get<ScoringOptions>() ?? new ScoringOptions();
        var w = options.Weights;

        // Ungueltige Gewichte lassen den Start scheitern statt spaeter falsche Scores zu liefern.
        var weights = new ScoreWeights(w.Moon, w.LightPollution, w.Atmosphere, w.Comfort);

        services.AddSingleton(weights);
        services.AddSingleton<ScoreCalculator>();
        services.AddSingleton<NightScorer>();
        services.AddTransient<ForecastService>();
        services.AddTransient<CalendarService>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
