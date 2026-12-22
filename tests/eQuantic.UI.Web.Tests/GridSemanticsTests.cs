using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The GRID vocabulary — the piece a calendar needs and the composite vocabulary did not have
/// (design system C15: <c>grid</c> / <c>gridcell</c> + selected, day names as column headers).
/// <para>
/// Three facts are asserted here because each was a way to ship a broken tree: a grid whose cells
/// are not inside ROWS is invalid ARIA; a row that is a real box would break the caller's layout,
/// so it must be transparent (<c>display:contents</c>); and 42 day cells must cost ONE tab stop,
/// not 42 — the host owns the stop and the cells rove, exactly as an Adjustable's radios do.
/// </para>
/// </summary>
public class GridSemanticsTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    private static Row Row(params VisualNode[] children)
    {
        var row = new Row();
        foreach (var child in children) row.Add(child);
        return row;
    }

    private static VisualNode Cell(string day, bool selected) =>
        new Pressable(new Text(day), () => { })
        {
            Role = PressableRole.GridCell,
            Selected = selected,
            Label = $"July {day}",
        };

    private static Navigable Month(Action<NavigableMove>? onMove = null, string label = "July 2026") =>
        new(
            onMove ?? (_ => { }),
            [
                Row(new Text("S"), new Text("M"), new Text("T")),
                Row(Cell("1", false), Cell("2", true), Cell("3", false)),
            ])
        {
            Label = label,
            HasHeaderRow = true,
            ActiveCell = (1, 1),
        };

    [Fact]
    public void TheHostIsTheOneTabStop_AndCarriesTheGridIdentity()
    {
        var host = Render(Month());

        host.Attributes["role"].Should().Be("grid");
        host.Attributes["tabindex"].Should().Be("0");
        host.Attributes["aria-label"].Should().Be("July 2026");
        // The arrows move a CELL without the focus ever leaving the host's one stop…
        var active = host.Attributes["aria-activedescendant"];
        active.Should().StartWith("eq-cell-").And.EndWith("-1-1");
        // …and the reference RESOLVES. A dangling activedescendant reads to assistive tech as no
        // focus at all, and the attribute alone cannot tell you the difference.
        Walk(host).Where(node => node.Attributes.GetValueOrDefault("id") == active)
            .Should().ContainSingle().Which.Attributes["role"].Should().Be("gridcell");
    }

    /// <summary>A date field in a cell of an app's own grid: the calendar's days are the calendar's (#2706).</summary>
    [Fact]
    public void AGridOpenInACell_KeepsItsOwnIds_AndTheCellsAroundItKeepTheirCount()
    {
        var holding = new Pressable(Month(), () => { }) { Role = PressableRole.GridCell, Label = "Due" };
        var page = Render(new Navigable(_ => { }, [Row(Cell("first", false), holding, Cell("last", false))])
        {
            Label = "Tasks",
            ActiveCell = (0, 2),
        });

        var grids = Walk(page).Where(node => node.Attributes.GetValueOrDefault("role") == "grid").ToList();
        grids.Select(grid => Walk(grid)
                .Where(node => node.Attributes.GetValueOrDefault("id") == grid.Attributes["aria-activedescendant"])
                .Select(node => node.Attributes["aria-label"]).Should().ContainSingle().Subject)
            .Should().Equal("July last", "July 2");
        Walk(page).Select(node => node.Attributes.GetValueOrDefault("id")).Where(id => id is not null)
            .Should().HaveCount(6).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void TheHeaderRowNamesItsColumns()
    {
        var headers = Walk(Render(Month()))
            .Where(node => node.Attributes.GetValueOrDefault("role") == "columnheader")
            .ToList();

        // C15: the day names ARE the column headers, so a cell announces "Friday, July 17".
        headers.Should().HaveCount(3);
        // …and a header is never also a target the arrows can land on.
        headers.Should().OnlyContain(header => !header.Attributes.ContainsKey("id"));
    }

    [Fact]
    public void CellsAreGridCells_StatingSelectionAndLeavingTheTabOrder()
    {
        var cells = Walk(Render(Month()))
            .Where(node => node.Attributes.TryGetValue("role", out var role) && role == "gridcell")
            .ToList();

        cells.Should().HaveCount(3);
        cells.Select(cell => cell.Attributes["aria-selected"])
            .Should().Equal("false", "true", "false");
        // Roving: the composite is one stop, so no cell is one.
        cells.Should().OnlyContain(cell => cell.Attributes["tabindex"] == "-1");
        // Selection is an ATTRIBUTE, never smuggled into the name (spec §10).
        cells[1].Attributes["aria-label"].Should().Be("July 2");
    }

    [Fact]
    public void EveryRowIsARow_AndIsTransparentToLayout()
    {
        var rows = Walk(Render(Month()))
            .Where(node => node.Attributes.TryGetValue("role", out var role) && role == "row")
            .ToList();

        // A grid whose cells are not inside rows is an invalid tree — one row per declared row.
        rows.Should().HaveCount(2);
        // …and the row must not become a box: the caller's Grid/Column keeps placing the cells.
        rows.Should().OnlyContain(row =>
            row.Attributes.ContainsKey("style") && row.Attributes["style"]!.Replace(" ", "").Contains("display:contents"));
    }

    [Theory]
    [InlineData("July 2026", "August 2026")]
    [InlineData("July 2026", "July 2026")]
    public void TwoGridsOnOnePage_DoNotShareCellIds(string first, string second)
    {
        // The ids are DOM-global, so an unscoped eq-cell-1-1 would appear twice and an
        // activedescendant could resolve into the other calendar. Two months, two id spaces: two
        // places in the page's tree, whatever the grids are labelled, two months of one label too (#1115).
        var page = new Column();
        page.Add(Month(label: first));
        page.Add(Month(label: second));

        var ids = Walk(Render(page))
            .Select(node => node.Attributes.GetValueOrDefault("id"))
            .Where(id => id is not null)
            .ToList();

        ids.Should().HaveCount(6).And.OnlyHaveUniqueItems();
        // …and each grid's activedescendant lands in its OWN grid.
        foreach (var host in Walk(Render(page))
                     .Where(node => node.Attributes.GetValueOrDefault("role") == "grid"))
        {
            var active = host.Attributes["aria-activedescendant"];
            Walk(host).Where(node => node.Attributes.GetValueOrDefault("id") == active)
                .Should().ContainSingle();
        }
    }

    [Fact]
    public void AGridPanelIsADialog_BecauseFocusMovesIntoIt()
    {
        var anchored = new Anchored(new Pressable(new Text("17 Jul"), () => { }), Month(),
            open: true,
            panelRole: AnchorPanelRole.Dialog);

        var nodes = Walk(Render(anchored)).ToList();

        // The trigger says what it opens…
        nodes.Should().Contain(node =>
            node.Attributes.ContainsKey("aria-haspopup") && node.Attributes["aria-haspopup"] == "dialog");
        // …and the panel is a dialog, not a listbox the trigger would drive from outside.
        nodes.Should().Contain(node =>
            node.Attributes.ContainsKey("role") && node.Attributes["role"] == "dialog");
    }
}
