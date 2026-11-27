using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;

namespace Rascio.App.Core.ViewModels;

/// <summary>Ein Balken im Stundenverlauf.</summary>
public sealed record HourItem(string TimeText, int Score, ScoreRating Rating, double BarHeight);

/// <summary>Startseite: Score fuer heute Nacht am gewaehlten Ort.</summary>
public sealed class TonightViewModel : ObservableObject
{
    public const string LocationMissingMessage =
        "Standort nicht verfügbar. Erlaube den Standortzugriff oder wähle unter „Orte“ einen gespeicherten Ort.";

    private readonly IRascioApi _api;
    private readonly LocationResolver _resolver;
    private readonly TimeZoneInfo _zone;

    private bool _isBusy;
    private bool _hasData;
    private int _score;
    private ScoreRating _rating;
    private string _ratingLabel = "";
    private string _reason = "";
    private string _placeName = "";
    private string _bestWindowText = "";
    private string _nightText = "";
    private string? _seeingHint;
    private string? _errorMessage;

    public TonightViewModel(IRascioApi api, LocationResolver resolver, TimeZoneInfo zone)
    {
        _api = api;
        _resolver = resolver;
        _zone = zone;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public ObservableCollection<HourItem> Hours { get; } = [];

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public bool HasData { get => _hasData; private set => SetProperty(ref _hasData, value); }
    public int Score { get => _score; private set => SetProperty(ref _score, value); }
    public ScoreRating Rating { get => _rating; private set => SetProperty(ref _rating, value); }
    public string RatingLabel { get => _ratingLabel; private set => SetProperty(ref _ratingLabel, value); }
    public string Reason { get => _reason; private set => SetProperty(ref _reason, value); }
    public string PlaceName { get => _placeName; private set => SetProperty(ref _placeName, value); }
    public string BestWindowText { get => _bestWindowText; private set => SetProperty(ref _bestWindowText, value); }
    public string NightText { get => _nightText; private set => SetProperty(ref _nightText, value); }
    public string? SeeingHint { get => _seeingHint; private set => SetProperty(ref _seeingHint, value); }
    public string? ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var location = await _resolver.ResolveAsync(CancellationToken.None);
            var night = await _api.GetTonightAsync(location.Latitude, location.Longitude, location.Bortle, CancellationToken.None);

            PlaceName = location.Name;
            Score = night.Score;
            Rating = ScoreText.Rate(night.Score);
            RatingLabel = ScoreText.Label(Rating);
            Reason = night.Reason;
            BestWindowText = ScoreText.Window(night.BestWindowStart, night.BestWindowEnd, _zone);
            NightText = $"Dunkel von {ScoreText.Time(night.NightStart, _zone)} bis {ScoreText.Time(night.NightEnd, _zone)} Uhr";
            SeeingHint = night.SeeingAvailable ? null : "Ohne Seeing-Daten berechnet";

            Hours.Clear();
            foreach (var h in night.Hours)
                Hours.Add(new HourItem(ScoreText.Time(h.Time, _zone), h.Score, ScoreText.Rate(h.Score), 4 + h.Score * 1.2));

            HasData = true;
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
        catch (LocationUnavailableException)
        {
            ShowError(LocationMissingMessage);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowError(string message)
    {
        ErrorMessage = message;
        HasData = false;
        Hours.Clear();
    }
}
