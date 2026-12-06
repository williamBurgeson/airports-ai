namespace AirportsAi.Client.Markdown;

/// <summary>
/// How a run of text is styled. Styles combine: bold italic is both.
/// </summary>
[Flags]
public enum TextStyle
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Code = 4,
}
