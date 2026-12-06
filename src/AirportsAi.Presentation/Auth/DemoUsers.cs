namespace AirportsAi.Presentation.Auth;

/// <summary>
/// The users the demo issuer knows. With a real identity provider these, and their roles, would
/// come from it instead.
/// </summary>
public static class DemoUsers
{
    public static readonly IReadOnlyList<DemoUser> All =
    [
        new("alice", "Alice", AuthClaims.BookerRole),
        new("bob", "Bob", AuthClaims.ViewerRole),
    ];

    public static DemoUser? Find(string id) =>
        All.FirstOrDefault(u => string.Equals(u.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
}
