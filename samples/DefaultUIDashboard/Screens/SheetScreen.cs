using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.Console;

/// <summary>
/// The write-once spreadsheet, live in the browser: click a cell, type (Excel's replace-and-go
/// rhythm), Enter commits stepping down, ⌘C/⌘V speak TSV with the real Excel/Sheets, ⌘Z undoes.
/// The SAME component, controller and keymap run natively on Photon.
/// </summary>
[Page("/sheet", Title = "Spreadsheet — eQuantic Console")]
public sealed class SheetScreen : StatefulComponent
{
    private readonly SheetController _sheet = Seed();

    private static SheetController Seed()
    {
        var sheet = new SheetController(rows: 200, cols: 8);
        sheet.Document.SetCell(new CellRef(0, 0), "Ledger");
        sheet.Document.SetCell(new CellRef(0, 1), "Amount");
        sheet.Document.SetCell(new CellRef(0, 2), "Status");
        sheet.Document.SetCell(new CellRef(0, 3), "Due");
        sheet.Document.SetCell(new CellRef(0, 4), "Paid");
        sheet.Document.SetCell(new CellRef(0, 5), "Notes");
        for (var r = 1; r <= 40; r++)
        {
            // Written as a person in the page's culture types them, and read as the values they mean: the amounts and
            // the dates stand at the end of their cells, the words at the start, and TRUE and FALSE in the middle.
            sheet.Document.SetCell(new CellRef(r, 0), $"Entry {r}");
            sheet.Document.SetCell(new CellRef(r, 1), (r * 7 + r % 100 / 100.0).ToString("F2", CultureInfo.CurrentCulture));
            sheet.Document.SetCell(new CellRef(r, 2), r % 3 == 0 ? "pending" : "settled");
            sheet.Document.SetCell(new CellRef(r, 3), new DateTime(2026, 1, 1).AddDays(r * 3).ToString("d", CultureInfo.CurrentCulture));
            sheet.Document.SetCell(new CellRef(r, 4), r % 3 == 0 ? SdkStrings.SheetFalse : SdkStrings.SheetTrue);
        }
        // A note longer than its column runs over the empty cells after it.
        sheet.Document.SetCell(new CellRef(3, 5), "Reconciled against the bank statement of December, two entries pending");
        return sheet;
    }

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
