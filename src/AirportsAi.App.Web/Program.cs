using AirportsAi.App.Components;
using AirportsAi.Client;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

// The same UI as the Blazor app, in the browser: the shared components and client, hosted here
// instead of in a MAUI window. The token is kept in memory, so it lasts as long as the page.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddMudServices();
builder.Services.AddAirportsClient(options =>
{
    if (builder.Configuration["AirportsApi:BaseAddress"] is { } address)
    {
        options.BaseAddress = new Uri(address);
    }
});

await builder.Build().RunAsync();
