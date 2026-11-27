using Rascio.App.Core.ViewModels;

namespace Rascio.App.Pages;

public partial class TonightPage : ContentPage
{
    private readonly TonightViewModel _viewModel;

    public TonightPage(TonightViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Bei jedem Oeffnen neu laden: Ort oder Einstellungen koennen sich geaendert haben.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_viewModel.RefreshCommand.IsRunning)
            _viewModel.RefreshCommand.Execute(null);
    }
}
