using AirportsAi.Client.Markdown;

namespace AirportsAi.App.Maui.Controls;

/// <summary>
/// Draws an answer's Markdown with native controls: each paragraph a label of styled spans, each
/// list a column of markers beside its items. Nothing is drawn as HTML.
/// </summary>
public sealed class MarkdownView : ContentView
{
    public static readonly BindableProperty MarkdownProperty = BindableProperty.Create(
        nameof(Markdown),
        typeof(MarkdownContent),
        typeof(MarkdownView),
        MarkdownContent.Empty,
        propertyChanged: (view, _, markdown) => ((MarkdownView)view).Draw((MarkdownContent)markdown));

    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor),
        typeof(Color),
        typeof(MarkdownView),
        Colors.Black,
        propertyChanged: (view, _, _) => ((MarkdownView)view).Draw(((MarkdownView)view).Markdown));

    private static readonly string CodeFont = DeviceInfo.Platform == DevicePlatform.WinUI ? "Consolas" : "monospace";

    public MarkdownContent Markdown
    {
        get => (MarkdownContent)GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    private void Draw(MarkdownContent markdown) => Content = Blocks(markdown.Blocks);

    private VerticalStackLayout Blocks(IEnumerable<ContentBlock> blocks)
    {
        var layout = new VerticalStackLayout { Spacing = 8 };
        foreach (var block in blocks)
        {
            layout.Add(block switch
            {
                ContentBlock.Paragraph paragraph => Paragraph(paragraph),
                ContentBlock.List list => List(list),
                _ => new Label(),
            });
        }

        return layout;
    }

    private Label Paragraph(ContentBlock.Paragraph paragraph)
    {
        var text = new FormattedString();
        foreach (var run in paragraph.Runs)
        {
            text.Spans.Add(Span(run));
        }

        return new Label { FormattedText = text, TextColor = TextColor, LineBreakMode = LineBreakMode.WordWrap };
    }

    private Span Span(TextRun run)
    {
        var span = new Span
        {
            Text = run.Text,
            TextColor = TextColor,
            FontAttributes =
                (run.Style.HasFlag(TextStyle.Bold) ? FontAttributes.Bold : FontAttributes.None)
                | (run.Style.HasFlag(TextStyle.Italic) ? FontAttributes.Italic : FontAttributes.None),
        };

        if (run.Style.HasFlag(TextStyle.Code))
        {
            span.FontFamily = CodeFont;
        }

        if (run.Url is { } url)
        {
            span.TextDecorations = TextDecorations.Underline;
            span.TextColor = (Color)Application.Current!.Resources["Primary"];
            span.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await Launcher.Default.OpenAsync(url)),
            });
        }

        return span;
    }

    // Markers in a narrow column, items beside them; an item's own lists indent further.
    private Grid List(ContentBlock.List list)
    {
        var grid = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = 8,
            RowSpacing = 4,
        };

        for (var index = 0; index < list.Items.Count; index++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var marker = new Label
            {
                Text = list.IsNumbered ? $"{list.FirstNumber + index}." : "•",
                TextColor = TextColor,
                HorizontalTextAlignment = TextAlignment.End,
            };
            grid.Add(marker, 0, index);
            grid.Add(Blocks(list.Items[index]), 1, index);
        }

        return grid;
    }
}
