using Rascio.App.Core.ViewModels;

namespace Rascio.App.Pages;

public partial class PlacesPage : ContentPage
{
    private readonly PlacesViewModel _viewModel;

    public PlacesPage(PlacesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Load();
    }
}
