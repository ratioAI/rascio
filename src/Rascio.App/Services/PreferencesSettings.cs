using Rascio.App.Core.Places;

namespace Rascio.App.Services;

/// <summary>Einstellungen in den Android-Preferences.</summary>
public sealed class PreferencesSettings : IAppSettings
{
    // Die oeffentliche API. Fuer die Entwicklung in den Einstellungen die Adresse des eigenen Rechners eintragen,
    // im Android-Emulator ist das http://10.0.2.2:8080. http funktioniert nur in Debug-Builds.
    public const string DefaultApiBaseUrl = "https://rascio.fink-alexander.de";

    public string ApiBaseUrl
    {
        get
        {
            var stored = Preferences.Default.Get("api_base_url", "");
            return stored.Length == 0 ? DefaultApiBaseUrl : stored;
        }
        set => Preferences.Default.Set("api_base_url", value);
    }

    public Guid? SelectedPlaceId
    {
        get => Guid.TryParse(Preferences.Default.Get("selected_place", ""), out var id) ? id : null;
        set => Preferences.Default.Set("selected_place", value?.ToString() ?? "");
    }

    public int CurrentLocationBortle
    {
        get => Preferences.Default.Get("current_bortle", 4);
        set => Preferences.Default.Set("current_bortle", value);
    }
}
