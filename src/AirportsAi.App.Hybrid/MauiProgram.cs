using AirportsAi.App.Hybrid.Services;
using AirportsAi.Client;
using AirportsAi.Client.Session;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

namespace AirportsAi.App.Hybrid;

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
			});

		builder.Services.AddMauiBlazorWebView();

		// The same shared client and view models as the XAML app, drawn with MudBlazor. The token is
		// kept in secure storage, so it outlives the app.
		builder.Services.AddMudServices();
		builder.Services.AddSingleton(SecureStorage.Default);
		builder.Services.AddSingleton<ITokenStore, SecureStorageTokenStore>();
		builder.Services.AddAirportsClient();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
