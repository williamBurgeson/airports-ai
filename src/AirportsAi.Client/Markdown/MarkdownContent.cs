namespace AirportsAi.Client.Markdown;

/// <summary>
/// An answer's light Markdown, read into paragraphs, lists and styled runs of text, for each app
/// head to draw natively: as spans in XAML, as elements in Blazor. Built from the text by
/// <see cref="MarkdownReader"/>, never from HTML, so nothing in an answer can become markup or script.
/// </summary>
public sealed record MarkdownContent(IReadOnlyList<ContentBlock> Blocks)
{
    public static readonly MarkdownContent Empty = new([]);

    /// <summary>
    /// Text shown as it is, in one paragraph: a question, say, or a reason there is no answer.
    /// </summary>
    public static MarkdownContent Plain(string text) =>
        string.IsNullOrEmpty(text) ? Empty : new([new ContentBlock.Paragraph([new TextRun(text)])]);
}
