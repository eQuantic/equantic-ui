using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;

namespace eQuantic.Console;

/// <summary>
/// The write-once spreadsheet, live in the browser: click a cell, type (Excel's replace-and-go
/// rhythm), Enter commits stepping down, ⌘C/⌘V speak TSV with the real Excel/Sheets, ⌘Z undoes.
/// The SAME component, controller and keymap run natively on Photon. The sheet CALCULATES: it is given a
/// <see cref="FormulaCalculator"/>, the opt-in package that makes <c>=SUM(B2:B41)</c> show a number, and the formulas
/// below are written the way a person types them in the page's culture.
/// </summary>
[Page("/sheet", Title = "Spreadsheet — eQuantic Console")]
public sealed class SheetScreen : StatefulComponent
{
    private readonly SheetController _sheet = Seed();

    private static SheetController Seed()
    {
        var calculator = new FormulaCalculator();
        var sheet = new SheetController(rows: 200, cols: 8, calculator: calculator);
        sheet.Document.SetCell(new CellRef(0, 0), "Ledger");
        sheet.Document.SetCell(new CellRef(0, 1), "Amount");
        sheet.Document.SetCell(new CellRef(0, 2), "Status");
        sheet.Document.SetCell(new CellRef(0, 3), "Due");
        sheet.Document.SetCell(new CellRef(0, 4), "Paid");
        sheet.Document.SetCell(new CellRef(0, 5), "Notes");
        sheet.Document.SetCell(new CellRef(0, 6), "Follow up");
        sheet.Document.SetCell(new CellRef(0, 7), "Running total");
        // A formula is typed in the culture's form (its list separator, its decimal mark) and the calculator stores it
        // in Excel's, so the sheet holds the same formulas whatever language the page is read in.
        var separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        for (var r = 1; r <= 40; r++)
        {
            // Written as a person in the page's culture types them, and read as the values they mean: the amounts and
            // the dates stand at the end of their cells, the words at the start, and TRUE and FALSE in the middle.
            sheet.Document.SetCell(new CellRef(r, 0), $"Entry {r}");
            sheet.Document.SetCell(new CellRef(r, 1), (r * 7 + r % 100 / 100.0).ToString("F2", CultureInfo.CurrentCulture));
            sheet.Document.SetCell(new CellRef(r, 2), r % 3 == 0 ? "pending" : "settled");
            sheet.Document.SetCell(new CellRef(r, 3), new DateTime(2026, 1, 1).AddDays(r * 3).ToString("d", CultureInfo.CurrentCulture));
            sheet.Document.SetCell(new CellRef(r, 4), r % 3 == 0 ? SdkStrings.SheetFalse : SdkStrings.SheetTrue);
            // What each entry asks of the person, and what the amounts add up to so far.
            sheet.Document.SetCell(new CellRef(r, 6), Stored(calculator, $"=IF(C{r + 1}=\"pending\"{separator}\"Chase\"{separator}\"Ok\")"));
            sheet.Document.SetCell(new CellRef(r, 7), Stored(calculator, $"=SUM($B$2:B{r + 1})"));
        }
        // The totals under the amounts.
        sheet.Document.SetCell(new CellRef(41, 0), "Total");
        sheet.Document.SetCell(new CellRef(41, 1), Stored(calculator, "=SUM(B2:B41)"));
        sheet.Document.SetCell(new CellRef(42, 0), "Average");
        sheet.Document.SetCell(new CellRef(42, 1), Stored(calculator, "=AVERAGE(B2:B41)"));
        // A note longer than its column runs over the empty cells after it.
        sheet.Document.SetCell(new CellRef(3, 5), "Reconciled against the bank statement of December, two entries pending");
        return sheet;
    }

    /// <summary>A formula as the calculator keeps it, which is the form a person typed it in, read back in Excel's.</summary>
    private static string Stored(FormulaCalculator calculator, string typed) => calculator.Store(typed).Input;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var page = new Column(gap: Space.S3) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = new EdgeInsets(Space.S4, Space.S4, 0, Space.S4),
        }, new Text("Click a cell and type, F2 edits in place, Alt+Enter breaks a line, F5 or Ctrl+G goes to a cell — ⌘C/⌘V speak TSV with Excel, ⌘Z undoes.",
            TypeRole.BodyM, theme.TextSecondary, maxLines: 1)));
        page.Add(new Flexible(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, Excel(_sheet)), 1));

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
        }, page);
    }

    /// <summary>Excel's layout, composed by the page: the name box and the formula bar over the grid and the
    /// status bar under it, all four views of the one controller.</summary>
    private static VisualNode Excel(SheetController sheet)
    {
        var bars = new Row(gap: Space.S2) { Width = SizeValue.Fill };
        bars.Add(NameBox(sheet));
        bars.Add(new Flexible(FormulaBar(sheet), 1));
        var layout = new Column(gap: Space.S2) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        layout.Add(bars);
        layout.Add(new Flexible(Spreadsheet(sheet, width: SizeValue.Fill, height: SizeValue.Fill), 1));
        layout.Add(StatusBar(sheet));
        return layout;
    }
}
