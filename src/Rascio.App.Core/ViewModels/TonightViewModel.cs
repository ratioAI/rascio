using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;
using Rascio.Contracts.Scores;

namespace Rascio.App.Core.ViewModels;

/// <summary>Ein Balken im Stundenverlauf. Highlight markiert die Stunden des besten Fensters.</summary>
public sealed record HourItem(string TimeText, int Score, ScoreRating Rating, bool Highlight);

/// <summary>Ein Faktor der Score-Formel, 0 bis 100, hoeher ist besser.</summary>
public sealed record FactorItem(string Label, int Value)
{
    public double Progress => Value / 100.0;
}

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
    private string? _reasonCaption;
    private string _factorsTitle = "";
    private bool _hasFactors;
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
    public ObservableCollection<FactorItem> Factors { get; } = [];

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
    public string? ReasonCaption { get => _reasonCaption; private set => SetProperty(ref _reasonCaption, value); }
    public string FactorsTitle { get => _factorsTitle; private set => SetProperty(ref _factorsTitle, value); }
    public bool HasFactors { get => _hasFactors; private set => SetProperty(ref _hasFactors, value); }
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
            ReasonCaption = ScoreText.ReasonCaption(night.Reason);
            BestWindowText = ScoreText.Window(night.BestWindowStart, night.BestWindowEnd, _zone);
            NightText = $"Dunkel von {ScoreText.Time(night.NightStart, _zone)} bis {ScoreText.Time(night.NightEnd, _zone)} Uhr";
            SeeingHint = night.SeeingAvailable ? null : "Ohne Seeing-Daten berechnet";

            bool InWindow(HourScoreDto h) => h.Time >= night.BestWindowStart && h.Time < night.BestWindowEnd;

            Hours.Clear();
            foreach (var h in night.Hours)
                Hours.Add(new HourItem(ScoreText.Time(h.Time, _zone), h.Score, ScoreText.Rate(h.Score), InWindow(h)));

            FactorsTitle = $"Warum {night.Score}?";
            Factors.Clear();
            foreach (var f in WindowFactors(night.Hours.Where(InWindow).Select(h => h.Factors).ToList()))
                Factors.Add(f);
            HasFactors = Factors.Count > 0;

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

    /// <summary>Mittelwert jedes Faktors ueber die Stunden des besten Fensters, als 0 bis 100.</summary>
    private static IEnumerable<FactorItem> WindowFactors(IReadOnlyList<FactorsDto> window)
    {
        if (window.Count == 0) yield break;

        FactorItem Item(string label, Func<FactorsDto, double> pick) =>
            new(label, (int)Math.Round(window.Average(pick) * 100, MidpointRounding.AwayFromZero));

        yield return Item("Dunkelheit", f => f.Darkness);
        yield return Item("Wolkenfrei", f => f.Clouds);
        yield return Item("Mondfrei", f => f.Moon);
        yield return Item("Dunkler Ort", f => f.LightPollution);
        yield return Item("Ruhige Luft", f => f.Atmosphere);
        yield return Item("Komfort", f => f.Comfort);
    }

    private void ShowError(string message)
    {
        ErrorMessage = message;
        HasData = false;
        Hours.Clear();
        Factors.Clear();
        HasFactors = false;
    }
}
