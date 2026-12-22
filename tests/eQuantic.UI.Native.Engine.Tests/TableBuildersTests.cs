using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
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

    private static LayoutNode Laid(VisualNode root, IAppTheme? theme = null) =>
        LayoutEngine.Layout(root, 800, 600, new LayoutContext(theme ?? Theme, ApproximateTextMeasurer.Instance));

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
}
