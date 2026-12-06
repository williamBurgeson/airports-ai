namespace AirportsAi.Client;

/// <summary>
/// Where the Airports AI API is, and how long a call to it may take.
/// </summary>
public sealed class AirportsApiOptions
{
    /// <summary>
    /// The live API on Render. Locally, the API's own address; from the Android emulator, the
    /// computer running it is 10.0.2.2.
    /// </summary>
    public Uri BaseAddress { get; set; } = new("https://airports-ai.onrender.com/");

    /// <summary>
    /// Longer than the API's own three-minute limit on a streamed question, so the API always
    /// ends the stream first and says why. HttpClient's usual 100 seconds would cut it short.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(4);
}
