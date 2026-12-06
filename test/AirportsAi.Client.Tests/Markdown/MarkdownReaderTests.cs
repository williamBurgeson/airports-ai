using AirportsAi.Client.Markdown;
using AwesomeAssertions;
using static AirportsAi.Client.Markdown.TextStyle;

namespace AirportsAi.Client.Tests.Markdown;

/// <summary>
/// Answers' Markdown read into paragraphs, lists and styled runs.
/// </summary>
public class MarkdownReaderTests
{
    [Fact]
    public void Plain_Text_Is_One_Paragraph() =>
        Read("There are 418 airports in Africa.").Should().BeEquivalentTo(Content(
            Paragraph(Run("There are 418 airports in Africa."))));

    [Fact]
    public void Bold_And_Italics_Are_Runs_Of_Their_Own() =>
        Read("The **nearest** is *London City*.").Should().BeEquivalentTo(Content(
            Paragraph(Run("The "), Run("nearest", Bold), Run(" is "), Run("London City", Italic), Run("."))));

    [Fact]
    public void Bold_Italics_Are_Both() =>
        Read("***Both***").Should().BeEquivalentTo(Content(Paragraph(Run("Both", Bold | Italic))));

    [Fact]
    public void Lines_Of_One_Paragraph_Join_And_A_Blank_Line_Starts_Another() =>
        Read("First line\nsame paragraph.\n\nSecond paragraph.").Should().BeEquivalentTo(Content(
            Paragraph(Run("First line same paragraph.")),
            Paragraph(Run("Second paragraph."))));

    [Fact]
    public void A_Hard_Line_Break_Is_A_Newline() =>
        Read("First line  \nsecond line").Should().BeEquivalentTo(Content(Paragraph(Run("First line\nsecond line"))));

    [Fact]
    public void A_Numbered_List_Keeps_Its_Items_And_Their_Styles() =>
        Read("1. **Esenboğa** (ESB), 28 km\n2. **Etimesgut** (ANK), 13 km").Should().BeEquivalentTo(Content(
            NumberedList(1,
                [Paragraph(Run("Esenboğa", Bold), Run(" (ESB), 28 km"))],
                [Paragraph(Run("Etimesgut", Bold), Run(" (ANK), 13 km"))])));

    [Fact]
    public void A_Numbered_List_Can_Start_Past_One() =>
        Read("3. Third\n4. Fourth").Should().BeEquivalentTo(Content(
            NumberedList(3, [Paragraph(Run("Third"))], [Paragraph(Run("Fourth"))])));

    [Fact]
    public void A_Bulleted_List_Can_Hold_Another() =>
        Read("- Europe\n  - London City\n- Asia").Should().BeEquivalentTo(Content(
            BulletedList(
                [Paragraph(Run("Europe")), BulletedList([Paragraph(Run("London City"))])],
                [Paragraph(Run("Asia"))])));

    [Fact]
    public void A_Real_Answer_Reads_As_It_Looks()
    {
        var answer = Read("""
            The most southerly airport in Africa is **George Airport** (**GRJ**) in South Africa.

            The next most southerly are:
            - **Port Elizabeth Airport** (**PLZ**) – 33.985° S
            - **Cape Town International Airport** (**CPT**) – 33.965° S
            """);

        answer.Blocks.Should().HaveCount(3);
        answer.Blocks[2].Should().BeOfType<ContentBlock.List>().Which.Items.Should().HaveCount(2);
        answer.Blocks[0].Should().BeEquivalentTo(Paragraph(
            Run("The most southerly airport in Africa is "),
            Run("George Airport", Bold),
            Run(" ("),
            Run("GRJ", Bold),
            Run(") in South Africa.")));
    }

    [Theory]
    [InlineData("# Airports in Finland")]
    [InlineData("### Airports in Finland")]
    public void A_Heading_Becomes_A_Bold_Paragraph(string heading) =>
        Read(heading).Should().BeEquivalentTo(Content(Paragraph(Run("Airports in Finland", Bold))));

    [Fact]
    public void Code_Keeps_Its_Text_In_Code_Style() =>
        Read("Use `YLT`, then:\n\n```\nairports_near\n```").Should().BeEquivalentTo(Content(
            Paragraph(Run("Use "), Run("YLT", Code), Run(", then:")),
            Paragraph(Run("airports_near", Code))));

    [Fact]
    public void A_Table_Is_Left_As_Its_Text()
    {
        var table = Read("| Code | Name |\n|---|---|\n| LCY | London City |");

        table.Blocks.Should().AllBeOfType<ContentBlock.Paragraph>();
        table.Blocks.SelectMany(b => ((ContentBlock.Paragraph)b).Runs).Select(r => r.Text).Should()
            .Contain(text => text.Contains("| LCY | London City |"));
    }

    [Fact]
    public void Html_Is_Shown_As_Text_Never_Read_As_Markup() =>
        Read("Hello <script>alert('hi')</script>").Should().BeEquivalentTo(Content(
            Paragraph(Run("Hello <script>alert('hi')</script>"))));

    [Fact]
    public void A_Link_To_A_Web_Address_Is_Kept() =>
        Read("See [the airport](https://example.com/lcy).").Should().BeEquivalentTo(Content(
            Paragraph(Run("See "), Run("the airport", Url: new Uri("https://example.com/lcy")), Run("."))));

    [Theory]
    [InlineData("[click](javascript:alert(1))")]
    [InlineData("[click](data:text/html,hi)")]
    [InlineData("[click](file:///c:/secrets.txt)")]
    public void A_Link_Anywhere_Else_Keeps_Its_Text_But_Is_Not_A_Link(string markdown) =>
        Read(markdown).Should().BeEquivalentTo(Content(Paragraph(Run("click"))));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nothing_Reads_As_Empty(string markdown) =>
        Read(markdown).Blocks.Should().BeEmpty();

    [Fact]
    public void Plain_Text_Is_Kept_Exactly_As_Given() =>
        MarkdownContent.Plain("A **question**?").Should().BeEquivalentTo(Content(Paragraph(Run("A **question**?"))));

    private static MarkdownContent Read(string markdown) => MarkdownReader.Read(markdown);

    private static MarkdownContent Content(params ContentBlock[] blocks) => new(blocks);

    private static ContentBlock.Paragraph Paragraph(params TextRun[] runs) => new(runs);

    private static TextRun Run(string text, TextStyle style = None, Uri? Url = null) => new(text, style, Url);

    private static ContentBlock.List NumberedList(int first, params ContentBlock[][] items) => new(true, first, items);

    private static ContentBlock.List BulletedList(params ContentBlock[][] items) => new(false, 1, items);
}
