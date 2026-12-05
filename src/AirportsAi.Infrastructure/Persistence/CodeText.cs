namespace AirportsAi.Infrastructure.Persistence;

/// <summary>
/// Puts airport, territory and continent codes into the stored form: trimmed and upper-case.
/// </summary>
public static class CodeText
{
    public static string Normalise(string code) => code.Trim().ToUpperInvariant();

    public static List<string> Normalise(IEnumerable<string> codes) => codes.Select(Normalise).ToList();
}
