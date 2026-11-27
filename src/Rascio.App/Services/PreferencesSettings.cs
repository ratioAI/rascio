using Rascio.App.Core.Places;

namespace Rascio.App.Services;

/// <summary>Einstellungen in den Android-Preferences.</summary>
public sealed class PreferencesSettings : IAppSettings
{
    // 10.0.2.2 ist im Android-Emulator der PC. Auf dem Handy die IP des PCs oder spaeter die Server-Adresse eintragen.
    public const string DefaultApiBaseUrl = "http://10.0.2.2:8080";

    public string ApiBaseUrl
    {
        get => Preferences.Default.Get("api_base_url", DefaultApiBaseUrl);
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
