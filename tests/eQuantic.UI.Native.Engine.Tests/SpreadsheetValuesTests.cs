using System.Globalization;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A cell shows its value's kind (#987), drawn by the write-once component on Photon: a number or a date at the end of
/// its cell, a text at its start, a boolean or an error in its middle; a text wider than its cell running over the
/// empty cells after it, with no gridline through it, as far as the first cell in use; a number too wide showing
/// <c>#</c> across its cell.
/// </summary>
public class SpreadsheetValuesTests
{
    private const float Column = 96f;
    private const float Row = 28f;
    private const float Inset = 6f;

    private static readonly string Long = new string('x', 20) + " a text much wider than its column " + new string('y', 10);

    private static (PhotonHost Host, SheetController Sheet) Open(Action<SheetDocument> fill, int cols = 8)
    {
        var sheet = new SheetController(rows: 40, cols: cols);
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            fill(sheet.Document);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
        var host = new PhotonHost(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill },
            PhotonTheme.Instance, TestSettings.Light, 900, 400)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, sheet);
    }

    private static IEnumerable<Framework.LayoutNode> Descendants(Framework.LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Descendants(child)) yield return below;
    }

    private static Framework.LayoutNode TextNode(PhotonHost host, string content) =>
        Descendants(host.LastFrame!.Root).Single(node => node.Source is Text text && text.Content == content);

    /// <summary>A cell's left edge and its right edge on screen, from the sheet's region and its header column.</summary>
    private static (float Left, float Right) Edges(PhotonHost host, SheetController sheet, int col)
    {
        var at = host.LastFrame!.SheetRegions.Single().Bounds;
        var left = at.X + sheet.Grid.HeaderWidth + col * Column;
        return (left, left + Column);
    }

    /// <summary>The cell's own box, the gridlines' owner, at a cell's middle.</summary>
    private static Box CellBox(PhotonHost host, SheetController sheet, CellRef cell)
    {
        var at = host.LastFrame!.SheetRegions.Single().Bounds;
        var (left, _) = Edges(host, sheet, cell.Col);
        var x = left + Column / 2;
        var y = at.Y + sheet.Grid.HeaderHeight + cell.Row * Row + Row / 2;
        return Descendants(host.LastFrame!.Root)
            .Where(node => node.Source is Box { Style.Border.Top.Width: 0.5f } && node.Bounds.X <= x && x < node.Bounds.Right && node.Bounds.Y <= y && y < node.Bounds.Bottom
                && node.Bounds.Width <= Column + 1)
            .Select(node => (Box)node.Source!)
            .Last();
    }

    /// <summary>The sides a cell's border draws.</summary>
    private static BorderSides SidesOf(Border border) =>
        (border.Start.IsNone ? BorderSides.None : BorderSides.Start)
        | (border.Top.IsNone ? BorderSides.None : BorderSides.Top)
        | (border.End.IsNone ? BorderSides.None : BorderSides.End)
        | (border.Bottom.IsNone ? BorderSides.None : BorderSides.Bottom);

    [Fact]
    public void EachKind_StandsWhereExcelStandsIt()
    {
        var (host, sheet) = Open(document =>
        {
            document.SetCell(new CellRef(1, 1), "1234");
            document.SetCell(new CellRef(2, 1), "hello");
            document.SetCell(new CellRef(3, 1), "TRUE");
            document.SetCell(new CellRef(4, 1), "#DIV/0!");
            document.SetCell(new CellRef(5, 1), "12/10/2026");
        });
        var (left, right) = Edges(host, sheet, 1);

        TextNode(host, "1234").Bounds.Right.Should().BeApproximately(right - Inset, 2f, "a number stands at the end");
        TextNode(host, "12/10/2026").Bounds.Right.Should().BeApproximately(right - Inset, 2f, "a date stands at the end");
        TextNode(host, "hello").Bounds.X.Should().BeApproximately(left + Inset, 2f, "a text stands at the start");
        var middle = (left + right) / 2;
        var yes = TextNode(host, "TRUE").Bounds;
        (yes.X + yes.Width / 2).Should().BeApproximately(middle, 2f, "a boolean stands in the middle");
        var error = TextNode(host, "#DIV/0!").Bounds;
        (error.X + error.Width / 2).Should().BeApproximately(middle, 2f, "an error stands in the middle");
    }

    [Fact]
    public void AText_RunsOverTheEmptyCellsAfterIt_AndStopsAtTheFirstInUse()
    {
        var (host, sheet) = Open(document =>
        {
            document.SetCell(new CellRef(1, 1), Long);
            document.SetCell(new CellRef(1, 4), "7");
        });
        var (bLeft, _) = Edges(host, sheet, 1);
        var (eLeft, _) = Edges(host, sheet, 4);

        // Every cell of the run draws its slice of the text, where the text stands, and cuts it at its own box.
        var slices = Descendants(host.LastFrame!.Root).Where(node => node.Source is Text t && t.Content == Long).ToList();
        slices.Should().HaveCount(3, "B2, C2 and D2 each draw their slice");
        slices.Should().OnlyContain(node => Math.Abs(node.Bounds.X - (bLeft + Inset)) <= 2f, "every slice stands where the text starts");
        var laidOut = Descendants(host.LastFrame!.Root).First(node => node.Children.Contains(slices[0])).Bounds;
        laidOut.Right.Should().BeApproximately(eLeft - Inset, 2f, "laid out to the run's end, inside its padding");

        SidesOf(CellBox(host, sheet, new CellRef(1, 1)).Style.Border).Should().Be(BorderSides.Top | BorderSides.Bottom | BorderSides.Start,
            "no gridline at the end of the cell the text leaves");
        SidesOf(CellBox(host, sheet, new CellRef(1, 2)).Style.Border).Should().Be(BorderSides.Top | BorderSides.Bottom);
        SidesOf(CellBox(host, sheet, new CellRef(1, 3)).Style.Border).Should().Be(BorderSides.Top | BorderSides.Bottom | BorderSides.End,
            "the last cell it runs over keeps the gridline before the cell in use");
        SidesOf(CellBox(host, sheet, new CellRef(2, 2)).Style.Border).Should().Be(BorderSides.All, "a row it does not reach keeps every line");
        CellBox(host, sheet, new CellRef(1, 2)).Style.Background.Should().NotBeNull("every cell keeps its own ground");
        CellBox(host, sheet, new CellRef(1, 2)).Style.Clip.Should().BeTrue("and cuts its slice at its own edges");
        host.Semantics().Count(node => (node.Label ?? "").Contains("much wider than its column")).Should().Be(1,
            "only the text's own cell is heard: the cells it runs over read blank");
    }

    [Fact]
    public void AText_StillShows_WhenItsCellIsScrolledOutOfTheWindow()
    {
        // A text that runs over thirty narrow columns, and the window scrolled past its own cell and the table's
        // overscan: the cells it runs over are built without it, and draw it themselves.
        var longer = string.Concat(Enumerable.Repeat("a long note running far ", 20));
        var (host, sheet) = Open(document =>
        {
            document.SetCell(new CellRef(1, 1), longer);
            for (var col = 0; col < 8; col++) document.SetColWidth(col, 60);
        }, cols: 60);
        ISheetSurfaceModel model = sheet;
        for (var i = 0; i < 20; i++) model.HandleKey("ArrowRight", KeyModifiers.None, KeyboardConvention.Standard, null);
        host.Invalidate();
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        var shown = Descendants(host.LastFrame!.Root).Where(node => node.Source is Text t && t.Content == longer).ToList();
        shown.Should().NotBeEmpty("a cell the text runs over draws it even when the text's own cell is not built");
        Descendants(host.LastFrame!.Root)
            .Where(node => node.Source is Box { Style.Border.Top.Width: 0.5f } box && box.Style.Background == null)
            .Should().BeEmpty("no cell is left without its ground");
    }

    [Fact]
    public void ATextThatFits_RunsOverNothing()
    {
        var (host, sheet) = Open(document => document.SetCell(new CellRef(1, 1), "short"));

        SidesOf(CellBox(host, sheet, new CellRef(1, 1)).Style.Border).Should().Be(BorderSides.All);
        SidesOf(CellBox(host, sheet, new CellRef(1, 2)).Style.Border).Should().Be(BorderSides.All);
    }

    [Fact]
    public void ANumberTooWide_ShowsHashes_UntilItsColumnWidens()
    {
        var (host, sheet) = Open(document => document.SetCell(new CellRef(1, 1), "123456789012345678"));

        var shown = Descendants(host.LastFrame!.Root).Select(node => node.Source).OfType<Text>()
            .Single(text => text.Content.StartsWith('#')).Content;
        shown.Should().MatchRegex("^#+$");
        shown.Length.Should().BeGreaterThan(3, "as many as the cell holds");

        sheet.Document.SetColWidth(1, 300);
        host.Invalidate();
        host.RenderFrame(new DisplayListBuilder(), 32);
        TextNode(host, "123456789012345678").Should().NotBeNull("a column wide enough shows the number again");
    }
}
