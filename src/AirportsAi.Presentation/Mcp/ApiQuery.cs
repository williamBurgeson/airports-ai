namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// Builds a REST API path with its query string, leaving out parameters that have no value and
/// repeating a parameter for each value of a list.
/// </summary>
public sealed class ApiQuery(string path)
{
    private readonly List<string> _parameters = [];

    public ApiQuery Add(string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            _parameters.Add($"{name}={Uri.EscapeDataString(value.Trim())}");
        }

        return this;
    }

    public ApiQuery Add(string name, IEnumerable<string>? values)
    {
        foreach (var value in values ?? [])
        {
            Add(name, value);
        }

        return this;
    }

    public ApiQuery Add(string name, double? value) =>
        Add(name, value?.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// The four box parameters, or none when there is no box.
    /// </summary>
    public ApiQuery Add(BoxArgument? box) =>
        box is null
            ? this
            : Add("minLat", box.MinLatitude)
                .Add("maxLat", box.MaxLatitude)
                .Add("minLon", box.MinLongitude)
                .Add("maxLon", box.MaxLongitude);

    public ApiQuery Add(string name, int? value) =>
        Add(name, value?.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public override string ToString() => _parameters.Count == 0 ? path : $"{path}?{string.Join('&', _parameters)}";
}
