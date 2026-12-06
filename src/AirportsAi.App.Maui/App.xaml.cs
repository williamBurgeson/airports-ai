namespace AirportsAi.App.Maui;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // The palette is Material 3's light scheme for now.
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new AppShell()) { Title = "Airports AI" };
}
