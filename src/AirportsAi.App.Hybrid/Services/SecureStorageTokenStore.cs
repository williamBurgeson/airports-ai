using System.Text.Json;
using AirportsAi.Client.Session;
using AirportsAi.Contracts.Auth;

namespace AirportsAi.App.Hybrid.Services;

/// <summary>
/// Keeps the token in the device's secure storage (the Android keystore, Windows data protection),
/// so it outlives the app. A token that cannot be kept or read back is simply not there: the app
/// signs in again.
/// </summary>
public sealed class SecureStorageTokenStore(ISecureStorage secureStorage) : ITokenStore
{
    private const string Key = "airports-ai.demo-token";

    public async Task<DemoTokenResponse?> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await secureStorage.GetAsync(Key) is { } json
                ? JsonSerializer.Deserialize<DemoTokenResponse>(json)
                : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or NotSupportedException or System.Security.SecurityException)
        {
            return null;
        }
    }

    public async Task SaveAsync(DemoTokenResponse token, CancellationToken cancellationToken = default)
    {
        try
        {
            await secureStorage.SetAsync(Key, JsonSerializer.Serialize(token));
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or System.Security.SecurityException)
        {
            // Kept for this run only, by the session itself.
        }
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        secureStorage.Remove(Key);
        return Task.CompletedTask;
    }
}
