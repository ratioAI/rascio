using Rascio.App.Core.ViewModels;

namespace Rascio.App.Pages;

public partial class WeekPage : ContentPage
{
    private readonly WeekViewModel _viewModel;

    public WeekPage(WeekViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_viewModel.RefreshCommand.IsRunning)
            _viewModel.RefreshCommand.Execute(null);
    }
}
