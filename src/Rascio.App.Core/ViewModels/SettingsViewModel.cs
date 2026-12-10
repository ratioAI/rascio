using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;

namespace Rascio.App.Core.ViewModels;

/// <summary>API-Adresse und Bortle-Klasse fuer den GPS-Standort.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly IAppSettings _settings;

    private string _apiBaseUrl = "";
    private string _storedApiBaseUrl = "";
    private int _currentLocationBortle = 4;
    private string? _statusMessage;

    public SettingsViewModel(IAppSettings settings)
    {
        _settings = settings;
        SaveCommand = new RelayCommand(Save);
    }

    public IRelayCommand SaveCommand { get; }
    public IReadOnlyList<BortleOption> BortleOptions => BortleText.Options;

    public string ApiBaseUrl { get => _apiBaseUrl; set => SetProperty(ref _apiBaseUrl, value); }
    public int CurrentLocationBortle { get => _currentLocationBortle; set => SetProperty(ref _currentLocationBortle, Math.Clamp(value, 1, 9)); }
    public string? StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public void Load()
    {
        _storedApiBaseUrl = _settings.ApiBaseUrl;
        ApiBaseUrl = _storedApiBaseUrl;
        CurrentLocationBortle = _settings.CurrentLocationBortle;
        StatusMessage = null;
    }

    private void Save()
    {
        var address = ApiBaseUrl.Trim();
        if (address.Length > 0 && !IsHttpAddress(address))
        {
            StatusMessage = "Bitte eine Adresse wie http://192.168.0.10:8080 eingeben.";
            return;
        }

        // Nur eine geaenderte Adresse speichern. Sonst haelt jedes Speichern die Standardadresse fest
        // und ein Update mit neuer Standardadresse kommt nicht mehr an.
        if (address != _storedApiBaseUrl)
            _settings.ApiBaseUrl = address;
        _settings.CurrentLocationBortle = CurrentLocationBortle;

        Load();
        StatusMessage = "Gespeichert";
    }

    private static bool IsHttpAddress(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
