using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using System.Text.RegularExpressions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A table's headings and cells take builders (#1614), on both targets: the web's lowering through
/// <see cref="ComponentTester"/>, and Photon's layout and semantics through <see cref="PhotonHost"/>. The builder
/// draws the content, the table keeps its chrome, and a data table's column keeps its name as the name its sort
/// press is read by. A content that names no colour takes the heading's, the sorted one for the sorted column.
/// </summary>
public class TableBuildersTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;
    private static readonly string[] Columns = ["Name", "Amount"];
    private static readonly IReadOnlyList<string>[] Rows = [["Ana", "12"], ["Rui", "7"]];
    private static readonly string[] Shown = ["Who", "How much"];

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static LayoutNode Laid(VisualNode root, IAppTheme? theme = null, float width = 800) =>
        LayoutEngine.Layout(root, width, 600, new LayoutContext(theme ?? Theme, ApproximateTextMeasurer.Instance));

    private static string[] TextsOn(VisualNode root) =>
        Walk(Laid(root)).Select(node => node.Source).OfType<Text>().Select(text => text.Content).ToArray();

    private static string HtmlOf(VisualNode root)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(root);
        return tester.Html;
    }

    [Fact]
    public void ATablesHeaderBuilder_DrawsTheHeadings_OnBothTargets()
    {
        VisualNode Table() => new Table(Columns, Rows, headerBuilder: i => new Text(Shown[i]));
        TextsOn(Table()).Should().Contain(Shown).And.NotContain(Columns);
        var html = HtmlOf(Table());
        html.Should().Contain("Who").And.Contain("How much");
        html.Should().NotContain(">Name<").And.NotContain(">Amount<");
    }

    [Fact]
    public void ATablesCellBuilder_DrawsTheCells_OnBothTargets()
    {
        VisualNode Table() => new Table(Columns, Rows,
            cellBuilder: (r, c) => c == 1 ? new Icon(Icons.Check) : new Text(Rows[r][c]));
        var laid = Walk(Laid(Table())).Select(node => node.Source).ToList();
        laid.OfType<Icon>().Should().HaveCount(2, "one icon in the second cell of each row");
        laid.OfType<Text>().Select(text => text.Content).Should().Contain(["Ana", "Rui"]).And.NotContain(["12", "7"]);
        var html = HtmlOf(Table());
        (html.Split("<svg").Length - 1).Should().Be(2);
        html.Should().Contain(">Ana<").And.NotContain(">12<");
    }

    private static DataTable Sorting(Func<int, VisualNode>? headerBuilder, int sortColumn = -1) =>
        new([new DataColumn("Name", GridTrack.Flex(), Sortable: true), new DataColumn("Amount", GridTrack.Flex(), Sortable: true)],
            [new DataRow("a", [new Text("Ana"), new Text("12")])], headerBuilder)
        {
            OnSort = _ => { },
            SortColumn = sortColumn,
            SortDirection = sortColumn >= 0 ? SortDirection.Ascending : SortDirection.None,
        };

    [Fact]
    public void ADataTablesHeaderBuilder_DrawsTheHeadings_AndTheColumnsNameStaysThePresss_OnTheWeb()
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(Sorting(i => new Text(Shown[i])));
        tester.Html.Should().Contain("How much").And.NotContain("AMOUNT");
        tester.Semantics.Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
            .Should().Contain(["Sort by Name", "Sort by Amount"]);
    }

    [Fact]
    public void ADataTablesHeaderBuilder_DrawsTheHeadings_AndTheColumnsNameStaysThePresss_OnPhoton()
    {
        TextsOn(Sorting(i => new Text(Shown[i]))).Should().Contain(Shown).And.NotContain(["NAME", "AMOUNT"]);
        var host = new PhotonHost(Sorting(i => new Text(Shown[i])), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Label)
            .Should().Contain(["Sort by Name", "Sort by Amount"]);
    }

    /// <summary>The ink a text is drawn in: its own colour, or the nearest box's foreground above it, or the primary
    /// text, as Photon's emit resolves it.</summary>
    private static ColorToken? InkOf(LayoutNode node, string words, ColorToken? foreground = null)
    {
        if (node.Source is Box { Style.Foreground: { } stated }) foreground = stated;
        if (node.Source is Text text && text.Content == words) return text.Color ?? foreground ?? Theme.TextPrimary;
        foreach (var child in node.Children)
            if (InkOf(child, words, foreground) is { } ink) return ink;
        return null;
    }

    [Fact]
    public void ABuildersHeading_TakesTheHeadingsColour_TheSortedOneForTheSortedColumn()
    {
        var sorted = Theme.Colors(Variant.Success).Base;
        var unsorted = Theme.Colors(Variant.Warning).Base;
        var theme = Theme.With(table: new TableTheme { SortedHeaderColor = sorted, DataHeaderColor = unsorted });
        var laid = Laid(Sorting(i => new Text(Shown[i]), sortColumn: 1), theme);
        InkOf(laid, "How much").Should().Be(sorted, "the sorted column's heading takes the sorted colour");
        InkOf(laid, "Who").Should().Be(unsorted, "an unsorted heading takes the heading's colour");
    }

    // A table of three columns drawn twice from the same words: by its strings, and by builders that return the very
    // same Text nodes. The strings' path states each text's role, colour and line limit on the text itself, so it is
    // the reference the builders' shape has to meet. The first cell is far wider than its column.
    private static readonly string[] Heads = ["Name", "Amount", "Notes"];
    private static readonly IReadOnlyList<string>[] Cells =
    [
        ["ana-a-single-line-far-wider-than-the-third-of-a-narrow-table-that-holds-it", "12", "ok"],
        ["rui", "7", "late"],
    ];

    private static readonly TableTheme Heading = new() { TableHeaderColor = PhotonTheme.Instance.Colors(Variant.Success).Base };

    private static Table ByStrings() => new(Heads, Cells, style: Heading);

    private static Table ByBuilders() => new(Heads, Cells, style: Heading,
        headerBuilder: c => new Text(Heads[c]), cellBuilder: (r, c) => new Text(Cells[r][c]));

    private static Table ByBuildersWithAnIcon() => new(Heads, Cells, style: Heading,
        headerBuilder: c => new Text(Heads[c]),
        cellBuilder: (r, c) => c == 1 ? new Icon(Icons.Check) : new Text(Cells[r][c]));

    /// <summary>A checkbox beside a cell that makes its row tall, as an editor open in one does.</summary>
    private static Table WithACheckboxInATallRow() => new(Heads, Cells, style: Heading,
        headerBuilder: c => c == 1 ? new Pressable(new Text(Heads[c]), () => { }) : new Text(Heads[c]),
        cellBuilder: (r, c) => c == 1 ? new Checkbox(false, () => { }) { Bookmark = $"pick-{r}" }
            : c == 2 && r == 0 ? new Box(new BoxStyle { Width = 10, Height = 90 }) : new Text(Cells[r][c]));

    private static IEnumerable<LayoutNode> Grids(LayoutNode root) => Walk(root).Where(node => node.Source is Grid);

    private static string[] SpansOf(string html) =>
        Regex.Matches(html, "<span class=\"([^\"]*)\">([^<]*)</span>").Select(m => m.Groups[1].Value + "|" + m.Groups[2].Value).ToArray();

    [Fact]
    public void ABuildersCellAndHeading_AreTheGridsItems_AndLookAsTheStringsDo_OnTheWeb()
    {
        var html = HtmlOf(ByBuilders());
        html.Should().NotMatchRegex("<div class=\"eq-box[^\"]*\"><(span|svg)",
            "no box stands between the grid and what a builder draws: the row's and the header's boxes state the look");
        // The strings' heading names its colour on the text; a builder's inherits it from the header's box, so the one
        // class the texts differ by is the heading's colour, and it stands on the box that holds the header's grid.
        var byStrings = SpansOf(HtmlOf(ByStrings()));
        var colour = byStrings[0].Split('|')[0].Split(' ').Except(SpansOf(html)[0].Split('|')[0].Split(' ')).Should().ContainSingle(
            "the heading's colour is the one class the strings' text names and the builder's inherits").Subject;
        html.Should().MatchRegex($"<div class=\"eq-box[^\"]*\\b{colour}\\b[^\"]*\"><div class=\"eq-[^\"]*\"><span class=\"eq-type-label",
            "the header's box states the heading's colour for what its grid holds");
        SpansOf(html).Should().Equal(byStrings.Select(span => span.Replace(" " + colour, "")),
            "a builder's text is cut to one line, in BodyM (in Label beside the heading's colour in the header) as the strings' own are");
        SpansOf(html).Should().HaveCount(9).And.Contain(span => span.Contains("eq-type-label")).And.Contain(span => span.Contains("eq-type-bodym"));
    }

    /// <summary>CSS stretches a grid's item on both axes. A checkbox that was the item was pressed across the whole column, and
    /// sat in the middle of a row an open editor had made tall while the words beside it stayed at the top.</summary>
    [Fact]
    public void AControlInACell_IsHeldByABox_ThatTheGridStretchesInItsPlace_OnTheWeb()
    {
        var html = HtmlOf(WithACheckboxInATallRow());
        Regex.Matches(html, "<div class=\"eq-box\"><button[^>]*id=\"pick-\\d\"").Should().HaveCount(2, "one checkbox a row, each in a box that states nothing");
        html.Should().MatchRegex("<div class=\"eq-box\"><button[^>]*><span class=\"eq-type-label[^\"]*\">Amount", "a heading that is pressed is held as a cell is");
        html.Should().NotMatchRegex("<div class=\"eq-box[^\"]*\"><span", "a text is still the grid's item");
    }

    /// <summary>What these two draw follows their own box, which a grid makes as tall as the row: a browser paints the lines past
    /// a cut in the height left under them, and a gradient runs over the whole height. A text with no line limit has neither.</summary>
    [Fact]
    public void ATextWhoseDrawingFollowsItsBox_IsHeldByABox_AndEveryOtherTextIsTheGridsItem()
    {
        Text[] cells =
        [
            new("two lines", maxLines: 2),
            new("filled", gradient: Brush.Linear(GradientDirection.ToBottom, Theme.Colors(Variant.Primary).Base, Theme.Colors(Variant.Success).Base)),
            new("no limit", maxLines: 0), new("one line", maxLines: 1), new("the row's"),
        ];
        var table = new Table(["a", "b", "c", "d", "e"], [["", "", "", "", ""]], headerBuilder: c => cells[c], cellBuilder: (_, c) => cells[c]);
        foreach (var grid in Grids(Laid(table)))
            grid.Children.Select(child => child.Source.GetType()).Should().Equal(typeof(Box), typeof(Box), typeof(Text), typeof(Text), typeof(Text));
        Regex.Matches(HtmlOf(table), "<div class=\"eq-box\"><span[^>]*>([^<]*)</span>").Select(match => match.Groups[1].Value)
            .Should().Equal("two lines", "filled", "two lines", "filled");
    }

    [Fact]
    public void AControlInACell_KeepsItsSizeAtTheCellsStart_HoweverTallTheRow_OnPhoton()
    {
        var rows = Grids(Laid(WithACheckboxInATallRow(), width: 400)).Skip(1).ToList();
        rows[0].Bounds.Height.Should().BeGreaterThan(rows[1].Bounds.Height, "the first row holds the tall cell");
        // The bounds of what the second cell's box holds, from the start of its row.
        rows.Select(row => (row, held: row.Children[1].Children.Single().Bounds))
            .Select(at => (at.held.X, at.held.Y - at.row.Bounds.Y, at.held.Width, at.held.Height))
            .Distinct().Should().ContainSingle("the tall row neither stretches nor moves a control").Which.Item2.Should().Be(0);
    }

    [Fact]
    public void ABuildersTexts_AreTheGridsItems_OnPhoton()
    {
        var grids = Grids(Laid(ByBuildersWithAnIcon(), width: 400)).ToList();
        grids.Should().HaveCount(3, "the header's and the two rows'");
        grids[0].Children.Select(child => child.Source).Should().AllBeOfType<Text>();
        grids[1].Children.Select(child => child.Source.GetType()).Should().Equal([typeof(Text), typeof(Box), typeof(Text)],
            "the look is stated on the box that holds the grid, so a text is the grid's item, and what keeps its own size is held by a box");
    }

    [Fact]
    public void ABuildersText_IsMeasuredAsTheStringsAre_InTheCellsAndTheHeadingsLook_OnPhoton()
    {
        // Same type, same lines, same bounds for every text, the long cell cut to its one line: the reference is the
        // strings' path, whose texts name their own role and line limit. This holds on the old shape too (its box
        // carried the look): it is the result the new shape has to keep.
        static (string, float, float, float, float, float, int)[] Metrics(LayoutNode root) =>
            Walk(root).Where(node => node.Source is Text && node.Text is not null)
                .Select(node => (((Text)node.Source).Content, node.Bounds.X, node.Bounds.Y, node.Bounds.Width, node.Bounds.Height,
                    node.Text!.LineHeight, node.Text.Lines.Count)).ToArray();
        var built = Metrics(Laid(ByBuilders(), width: 400));
        built.Should().Equal(Metrics(Laid(ByStrings(), width: 400)));
        built.Should().OnlyContain(text => text.Item7 == 1, "every heading and cell is cut to one line, the long one too");
    }

    [Fact]
    public void ABuildersHeading_IsDrawnInTheHeadingsColour_OnPhoton()
    {
        var laid = Laid(ByBuilders(), width: 400);
        var colour = Heading.TableHeaderColor;
        foreach (var head in Heads) InkOf(laid, head).Should().Be(colour);
        InkOf(laid, "rui").Should().NotBe(colour, "a body cell takes the primary text, not the heading's colour");
    }

    [Fact]
    public void ALongCellStaysInItsColumn_AndEveryRowsCellsStartUnderTheirHeadings_OnPhoton()
    {
        // The reference the web's lowering has to meet. It passes on the old shape: Photon's flex tracks never took a
        // content minimum, which the web's wrapper did.
        var laid = Laid(ByBuilders(), width: 400);
        float[] X(string[] words) => words.Select(word =>
            Walk(laid).Single(node => node.Source is Text text && text.Content == word).Bounds.X).ToArray();
        var heads = X(Heads);
        X([Cells[0][0], Cells[0][1], Cells[0][2]]).Should().Equal(heads);
        X([Cells[1][0], Cells[1][1], Cells[1][2]]).Should().Equal(heads);
        (heads[1] - heads[0]).Should().BeApproximately(heads[2] - heads[1], 0.01f, "three equal flex tracks, the long cell widening none");
        var long0 = Walk(laid).Single(node => node.Source is Text text && text.Content == Cells[0][0]);
        long0.Bounds.Right.Should().BeLessThan(heads[1], "the single line ends in its column, short of the next column's start");
    }
}
