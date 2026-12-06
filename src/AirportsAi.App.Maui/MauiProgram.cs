using AirportsAi.App.Maui.Services;
using AirportsAi.App.Maui.Views;
using AirportsAi.Client;
using AirportsAi.Client.Session;
using Microsoft.Extensions.Logging;

namespace AirportsAi.App.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // The shared client and view models; the API is the live one on Render unless told otherwise.
        // The token is kept in secure storage, so it outlives the app.
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton<ITokenStore, SecureStorageTokenStore>();
        builder.Services.AddAirportsClient();
        builder.Services.AddTransient<ChatPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
