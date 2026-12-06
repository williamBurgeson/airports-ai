namespace AirportsAi.Presentation.Responses;

/// <summary>
/// Renames the property paths in validation failures, such as <c>Criteria.TerritoryCodes[1]</c>,
/// to the query string parameters the caller sent, such as <c>territory[1]</c>.
/// </summary>
public static class ParameterNames
{
    private static readonly (string Path, string Parameter)[] Renames =
    [
        ("Criteria.AirportCodes", "code"),
        ("Criteria.TerritoryCodes", "territory"),
        ("Criteria.ContinentCodes", "continent"),
        ("Criteria.ParentTerritoryCode", "parent"),
        ("Criteria.NameContains", "name"),
        ("Criteria.Box.MinLatitude", "minLat"),
        ("Criteria.Box.MaxLatitude", "maxLat"),
        ("Criteria.Box.MinLongitude", "minLon"),
        ("Criteria.Box.MaxLongitude", "maxLon"),
        ("Box.MinLatitude", "minLat"),
        ("Box.MaxLatitude", "maxLat"),
        ("Box.MinLongitude", "minLon"),
        ("Box.MaxLongitude", "maxLon"),
        ("Centre.Latitude", "lat"),
        ("Centre.Longitude", "lon"),
        ("Page.PageIndex", "pageIndex"),
        ("Page.PageSize", "pageSize"),
        ("Sort", "sort"),
        ("Radius", "radius"),
        ("Unit", "unit"),
        ("Code", "code"),
    ];

    public static string ForPath(string path)
    {
        foreach (var (prefix, parameter) in Renames)
        {
            if (path == prefix || path.StartsWith(prefix + "[", StringComparison.Ordinal))
            {
                return parameter + path[prefix.Length..];
            }
        }

        return path;
    }
}
