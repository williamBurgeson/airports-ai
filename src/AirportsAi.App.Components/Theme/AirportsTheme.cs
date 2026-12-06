using MudBlazor;

namespace AirportsAi.App.Components.Theme;

/// <summary>
/// Material 3 colour roles from the seed green #106A2D, the charter-flights-react header colour,
/// as in the XAML app: light scheme, 15-pixel corners.
/// </summary>
public static class AirportsTheme
{
    public const string Primary = "#106A2D";
    public const string PrimaryContainer = "#A4F4AB";
    public const string OnPrimaryContainer = "#002109";
    public const string Surface = "#F6FBF2";
    public const string SurfaceContainer = "#EAEFE6";
    public const string OnSurface = "#181D18";
    public const string OnSurfaceVariant = "#414941";
    public const string OutlineVariant = "#C1C9BE";
    public const string Error = "#BA1A1A";

    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = Primary,
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#516351",
            AppbarBackground = Primary,
            AppbarText = "#FFFFFF",
            Background = Surface,
            Surface = "#FFFFFF",
            TextPrimary = OnSurface,
            TextSecondary = OnSurfaceVariant,
            DrawerBackground = Surface,
            DrawerText = OnSurface,
            Error = Error,
            LinesDefault = OutlineVariant,
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "15px" },
    };
}
