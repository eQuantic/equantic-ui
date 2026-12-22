using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A circular reference is reported as Excel reports it (#989): the controller names a cell of it, the status bar writes the
/// page's words with that cell's address, and the grid announces it once, to be said again only when the selection has moved
/// and the cycle changes. Breaking the cycle clears the report.
/// </summary>
public class SpreadsheetCircularTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static (PhotonHost Host, SheetController Sheet) Open()
    {
        var sheet = new SheetController(40, 6, new FormulaCalculator(FormulaCatalog.Empty));
        var page = new Column(gap: 4);
        page.Add(new Flexible(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill }, 1));
        page.Add(new StatusBar(sheet));
        var host = new PhotonHost(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }, page),
            PhotonTheme.Instance, TestSettings.Light, 700, 400)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.TakeAnnouncements();
        return (host, sheet);
    }

    private static IEnumerable<Framework.LayoutNode> Descendants(Framework.LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Descendants(child)) yield return below;
    }

    private static List<string> Texts(RealizeResult frame) =>
        [.. Descendants(frame.Root).Select(node => node.Source).OfType<Text>().Select(text => text.Content)];

    private static void Click(PhotonHost host, int row, int column)
    {
        var x = Spreadsheet.HeaderWidth + column * 96f + 48f;
        var y = Spreadsheet.HeaderHeight + row * 28f + 14f;
        host.PressDown(x, y, 1, KeyModifiers.None);
        host.PressUp(x, y);
    }

    private static RealizeResult Frame(PhotonHost host, float time) => host.RenderFrame(new DisplayListBuilder(), time);

    [Fact]
    public void TheControllerNamesACellOfTheCycle_UntilItIsBroken()
    {
        var (_, sheet) = Open();
        sheet.Circular.Should().BeNull();

        sheet.SetCell(At("B1"), "=A1+1");
        sheet.SetCell(At("A1"), "=B1+1");

        sheet.Circular.Should().Be(At("A1"));
        sheet.SetCell(At("B1"), "5");
        sheet.Circular.Should().BeNull();
        sheet.Document.GetValue(At("A1")).Should().Be(SheetValue.FromNumber(6));
    }

    [Fact]
    public void TheStatusBar_WritesTheCircularReference_InThePagesWords_AndStopsWhenItIsBroken()
    {
        var (host, sheet) = Open();
        Texts(Frame(host, 32)).Should().NotContain(text => text.StartsWith("Circular"));

        sheet.SetCell(At("B1"), "=A1+1");
        sheet.SetCell(At("A1"), "=B1+1");
        sheet.Refresh();
        Texts(Frame(host, 48)).Should().Contain("Circular reference: A1");

        sheet.SetCell(At("B1"), "5");
        sheet.Refresh();
        Texts(Frame(host, 64)).Should().NotContain(text => text.StartsWith("Circular"));
    }

    [Fact]
    public void TheGrid_AnnouncesTheCircularReferenceOnce()
    {
        var (host, sheet) = Open();

        sheet.SetCell(At("B1"), "=A1+1");
        sheet.SetCell(At("A1"), "=B1+1");
        sheet.Refresh();
        var first = Frame(host, 100);
        first.Should().NotBeNull();
        var spoken = host.TakeAnnouncements();
        spoken.Select(announcement => announcement.Text).Should().Equal("Circular reference: A1");

        sheet.Refresh();
        Frame(host, 200);
        Frame(host, 300);
        host.TakeAnnouncements().Should().BeEmpty("the same words for the same state are not said again");
    }

    [Fact]
    public void WhenTheSelectionMoves_TheGridSaysTheMove_NotTheCycleAgain()
    {
        var (host, sheet) = Open();
        sheet.SetCell(At("B1"), "=A1+1");
        sheet.SetCell(At("A1"), "=B1+1");
        sheet.Refresh();
        Click(host, 0, 0);
        Frame(host, 100);
        host.TakeAnnouncements();

        host.KeyDown("ArrowDown");
        Frame(host, 1200);

        host.TakeAnnouncements().Select(announcement => announcement.Text).Should().Equal("A2, blank");
        sheet.Circular.Should().Be(At("A1"), "the status bar still names it");
    }
}
