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
        ApiBaseUrl = _settings.ApiBaseUrl;
        CurrentLocationBortle = _settings.CurrentLocationBortle;
        StatusMessage = null;
    }

    private void Save()
    {
        var address = ApiBaseUrl.Trim();
        var valid = Uri.TryCreate(address, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        if (!valid)
        {
            StatusMessage = "Bitte eine Adresse wie http://192.168.0.10:8080 eingeben.";
            return;
        }

        _settings.ApiBaseUrl = address;
        _settings.CurrentLocationBortle = CurrentLocationBortle;
        ApiBaseUrl = address;
        StatusMessage = "Gespeichert";
    }
}
