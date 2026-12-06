namespace AirportsAi.Client.Markdown;

/// <summary>
/// One block of an answer: a paragraph, or a list whose items hold blocks of their own. These are
/// the only kinds; anything else Markdown can say is turned into one of them.
/// </summary>
public abstract record ContentBlock
{
    private ContentBlock()
    {
    }

    /// <summary>
    /// Text in runs, each in its own style.
    /// </summary>
    public sealed record Paragraph(IReadOnlyList<TextRun> Runs) : ContentBlock;

    /// <summary>
    /// A bulleted list, or a numbered one counting from <see cref="FirstNumber"/>.
    /// </summary>
    public sealed record List(bool IsNumbered, int FirstNumber, IReadOnlyList<IReadOnlyList<ContentBlock>> Items) : ContentBlock;
}
