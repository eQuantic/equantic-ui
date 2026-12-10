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

    private static (PhotonHost Host, SheetController Sheet) Open(Action<SheetDocument> fill)
    {
        var sheet = new SheetController(rows: 40, cols: 8);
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
            PhotonTheme.Instance, ThemeMode.Light, 900, 400)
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
            .Where(node => node.Source is Box { Style.BorderWidth: 0.5f } && node.Bounds.X <= x && x < node.Bounds.Right && node.Bounds.Y <= y && y < node.Bounds.Bottom
                && node.Bounds.Width <= Column + 1)
            .Select(node => (Box)node.Source!)
            .Last();
    }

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

        var text = TextNode(host, Long).Bounds;
        text.X.Should().BeApproximately(bLeft + Inset, 2f);
        text.Width.Should().BeGreaterThan(Column, "the text runs past its own cell");
        var run = Descendants(host.LastFrame!.Root)
            .Where(node => node.Source is Box { Style.Clip: true } && node.Children.Any(child => Descendants(child).Any(d => d.Source is Text t && t.Content == Long)))
            .Last()   // the innermost box that clips it: the cells it runs over
            .Bounds;
        run.Right.Should().BeApproximately(eLeft, 2f, "the text is cut where the first cell in use starts, inside its padding");
        CellBox(host, sheet, new CellRef(1, 2)).Style.Background.Should().BeNull("the text's cell paints the ground it runs over");
        CellBox(host, sheet, new CellRef(2, 2)).Style.Background.Should().NotBeNull();

        CellBox(host, sheet, new CellRef(1, 1)).Style.BorderSides.Should().Be(BorderSides.Top | BorderSides.Bottom | BorderSides.Start,
            "no gridline at the end of the cell the text leaves");
        CellBox(host, sheet, new CellRef(1, 2)).Style.BorderSides.Should().Be(BorderSides.Top | BorderSides.Bottom);
        CellBox(host, sheet, new CellRef(1, 3)).Style.BorderSides.Should().Be(BorderSides.Top | BorderSides.Bottom | BorderSides.End,
            "the last cell it runs over keeps the gridline before the cell in use");
        CellBox(host, sheet, new CellRef(2, 2)).Style.BorderSides.Should().Be(BorderSides.All, "a row it does not reach keeps every line");
        Descendants(host.LastFrame!.Root).Count(node => node.Source is Text t && t.Content == Long).Should().Be(1,
            "the empty cells it runs over hold nothing of it, to a reader as to the eye");
    }

    [Fact]
    public void ATextThatFits_RunsOverNothing()
    {
        var (host, sheet) = Open(document => document.SetCell(new CellRef(1, 1), "short"));

        CellBox(host, sheet, new CellRef(1, 1)).Style.BorderSides.Should().Be(BorderSides.All);
        CellBox(host, sheet, new CellRef(1, 2)).Style.BorderSides.Should().Be(BorderSides.All);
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
