using System.Globalization;

namespace AirportsAi.Client.Tests.Fakes;

/// <summary>
/// Runs part of a test in a given culture, so text with numbers in it does not depend on the
/// machine running the tests. The culture before is restored on dispose.
/// </summary>
public sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _before = CultureInfo.CurrentCulture;

    public CultureScope(string culture) => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

    public void Dispose() => CultureInfo.CurrentCulture = _before;
}
