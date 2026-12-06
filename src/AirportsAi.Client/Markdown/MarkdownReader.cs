using System.Globalization;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace AirportsAi.Client.Markdown;

/// <summary>
/// Reads an answer's Markdown into <see cref="MarkdownContent"/>. Answers are asked to keep to
/// light Markdown: paragraphs, bold, italics and lists. Anything else still reads sensibly rather
/// than breaking: a heading becomes a bold paragraph, code keeps its text in code style, a quote
/// keeps its paragraphs, and tables are left as their text. HTML is never interpreted, and a link
/// is kept only when it goes to a web address.
/// </summary>
public static class MarkdownReader
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();

    public static MarkdownContent Read(string markdown) =>
        string.IsNullOrWhiteSpace(markdown)
            ? MarkdownContent.Empty
            : new MarkdownContent(ReadBlocks(Markdig.Markdown.Parse(markdown, Pipeline)));

    private static List<ContentBlock> ReadBlocks(ContainerBlock container)
    {
        List<ContentBlock> blocks = [];
        foreach (var block in container)
        {
            switch (block)
            {
                case ParagraphBlock paragraph:
                    AddParagraph(blocks, ReadInlines(paragraph.Inline, TextStyle.None));
                    break;

                case HeadingBlock heading:
                    AddParagraph(blocks, ReadInlines(heading.Inline, TextStyle.Bold));
                    break;

                case ListBlock list:
                    blocks.Add(new ContentBlock.List(
                        list.IsOrdered,
                        int.TryParse(list.OrderedStart, NumberStyles.None, CultureInfo.InvariantCulture, out var first) ? first : 1,
                        [.. list.OfType<ListItemBlock>().Select(item => (IReadOnlyList<ContentBlock>)ReadBlocks(item))]));
                    break;

                case CodeBlock code:
                    AddParagraph(blocks, [new TextRun(code.Lines.ToString().TrimEnd(), TextStyle.Code)]);
                    break;

                case QuoteBlock quote:
                    blocks.AddRange(ReadBlocks(quote));
                    break;

                case LeafBlock { Inline: { } inline }:
                    AddParagraph(blocks, ReadInlines(inline, TextStyle.None));
                    break;
            }
        }

        return blocks;
    }

    private static void AddParagraph(List<ContentBlock> blocks, List<TextRun> runs)
    {
        if (runs.Count > 0)
        {
            blocks.Add(new ContentBlock.Paragraph(runs));
        }
    }

    private static List<TextRun> ReadInlines(ContainerInline? container, TextStyle style)
    {
        List<TextRun> runs = [];
        if (container is not null)
        {
            AddInlines(runs, container, style, url: null);
        }

        return runs;
    }

    private static void AddInlines(List<TextRun> runs, ContainerInline container, TextStyle style, Uri? url)
    {
        foreach (var inline in container)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    Add(runs, literal.Content.ToString(), style, url);
                    break;

                case EmphasisInline emphasis:
                    AddInlines(runs, emphasis, style | (emphasis.DelimiterCount >= 2 ? TextStyle.Bold : TextStyle.Italic), url);
                    break;

                case CodeInline code:
                    Add(runs, code.Content, style | TextStyle.Code, url);
                    break;

                case LinkInline link:
                    AddInlines(runs, link, style, WebAddress(link.Url) ?? url);
                    break;

                case AutolinkInline autolink:
                    Add(runs, autolink.Url, style, autolink.IsEmail ? url : WebAddress(autolink.Url) ?? url);
                    break;

                case LineBreakInline lineBreak:
                    Add(runs, lineBreak.IsHard ? "\n" : " ", style, url);
                    break;

                case HtmlEntityInline entity:
                    Add(runs, entity.Transcoded.ToString(), style, url);
                    break;

                case ContainerInline other:
                    AddInlines(runs, other, style, url);
                    break;
            }
        }
    }

    // Next to a run in the same style and link, text joins it rather than starting a new one.
    private static void Add(List<TextRun> runs, string text, TextStyle style, Uri? url)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (runs.Count > 0 && runs[^1] is var last && last.Style == style && last.Url == url)
        {
            runs[^1] = last with { Text = last.Text + text };
        }
        else
        {
            runs.Add(new TextRun(text, style, url));
        }
    }

    // Only web addresses become links: never javascript:, data: or anything else a crafted answer might try.
    private static Uri? WebAddress(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri
            : null;
}
