using Rascio.App.Core.ViewModels;

namespace Rascio.App.Pages;

public partial class CalendarPage : ContentPage
{
    private readonly CalendarViewModel _viewModel;
    private bool _loaded;

    public CalendarPage(CalendarViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Der Kalender haengt nicht vom Ort ab: einmal laden reicht, danach per Herunterziehen.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded || _viewModel.RefreshCommand.IsRunning) return;
        _loaded = true;
        _viewModel.RefreshCommand.Execute(null);
    }
}
