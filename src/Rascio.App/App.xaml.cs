namespace Rascio.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark; // Nachthimmel-App: immer dunkel, schont die Dunkeladaption der Augen.
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(new AppShell());
}
