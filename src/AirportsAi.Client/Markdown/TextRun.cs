namespace AirportsAi.Client.Markdown;

/// <summary>
/// A stretch of text in one style, which is a link when it has a <see cref="Url"/>. A line break
/// within a paragraph is a newline in the text.
/// </summary>
public sealed record TextRun(string Text, TextStyle Style = TextStyle.None, Uri? Url = null);
