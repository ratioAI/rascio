using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Rascio.App.Core.Places;
using Rascio.Contracts.Scores;

namespace Rascio.App.Core.Api;

public interface IRascioApi
{
    Task<NightScoreDto> GetTonightAsync(double lat, double lon, int bortle, CancellationToken ct);
    Task<WeekScoreDto> GetWeekAsync(double lat, double lon, int bortle, CancellationToken ct);
}

/// <summary>Fehler mit einer Meldung, die direkt in der App angezeigt werden kann.</summary>
public sealed class ApiException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Spricht mit der Rascio-API. Die Adresse kommt bei jedem Aufruf aus den Einstellungen,
/// damit eine Aenderung sofort wirkt.
/// </summary>
public sealed class RascioApiClient(HttpClient http, IAppSettings settings) : IRascioApi
{
    public Task<NightScoreDto> GetTonightAsync(double lat, double lon, int bortle, CancellationToken ct) =>
        GetAsync<NightScoreDto>("api/v1/score", lat, lon, bortle, ct);

    public Task<WeekScoreDto> GetWeekAsync(double lat, double lon, int bortle, CancellationToken ct) =>
        GetAsync<WeekScoreDto>("api/v1/score/week", lat, lon, bortle, ct);

    private async Task<T> GetAsync<T>(string path, double lat, double lon, int bortle, CancellationToken ct)
    {
        var url = new Uri(BaseUri(), string.Create(CultureInfo.InvariantCulture,
            $"{path}?lat={lat}&lon={lon}&bortle={bortle}"));

        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync(url, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            throw new ApiException("Server nicht erreichbar. Stimmt die API-Adresse in den Einstellungen?", ex);
        }

        using (response)
        {
            switch (response.StatusCode)
            {
                case HttpStatusCode.ServiceUnavailable:
                    throw new ApiException("Wetterdaten sind gerade nicht verfügbar. Bitte später erneut versuchen.");
                case HttpStatusCode.NotFound:
                    throw new ApiException("Für diesen Ort gibt es gerade keine Nacht mit Vorhersage.");
                case var status when !response.IsSuccessStatusCode:
                    throw new ApiException($"Unerwarteter Serverfehler ({(int)status}).");
            }

            return await response.Content.ReadFromJsonAsync<T>(ct)
                   ?? throw new ApiException("Leere Antwort vom Server.");
        }
    }

    private Uri BaseUri()
    {
        var raw = settings.ApiBaseUrl.Trim().TrimEnd('/') + "/";
        if (Uri.TryCreate(raw, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            return uri;

        throw new ApiException("Die API-Adresse in den Einstellungen ist ungültig.");
    }
}
