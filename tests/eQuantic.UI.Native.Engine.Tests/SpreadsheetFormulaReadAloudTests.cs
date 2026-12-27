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
/// What a reader hears on a cell that holds a formula (#989): the value the cell shows, as Excel's narrator reads it,
/// and never the formula's text, which is the formula bar's. Before the calculator a cell's input and what it showed were
/// one text; a formula made them two, and the grid announced the input.
/// </summary>
public class SpreadsheetFormulaReadAloudTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static void Click(PhotonHost host, int row, int column)
    {
        var x = Spreadsheet.HeaderWidth + column * 96f + 48f;
        var y = Spreadsheet.HeaderHeight + row * 28f + 14f;
        host.PressDown(x, y, 1, KeyModifiers.None);
        host.PressUp(x, y);
    }

    [Fact]
    public void MovingOntoAFormula_AnnouncesTheValueItShows()
    {
        var sheet = new SheetController(40, 6, new FormulaCalculator(FormulaCatalog.Empty));
        sheet.Document.SetCell(At("A1"), "7");
        sheet.Document.SetCell(At("B1"), "=A1*6");
        var host = new PhotonHost(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill },
            PhotonTheme.Instance, TestSettings.Light, 700, 400)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.TakeAnnouncements();

        Click(host, 0, 1);
        host.RenderFrame(new DisplayListBuilder(), 100);

        host.TakeAnnouncements().Select(announcement => announcement.Text).Should().Equal("B1, 42");
    }
}
