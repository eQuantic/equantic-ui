using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.Console;

/// <summary>
/// The write-once spreadsheet, live in the browser: click a cell, type (Excel's replace-and-go
/// rhythm), Enter commits stepping down, ⌘C/⌘V speak TSV with the real Excel/Sheets, ⌘Z undoes.
/// The SAME component, controller, keymap and ledger (<see cref="LedgerSheet"/>) run natively on Photon. The sheet
/// CALCULATES: its amounts, its dates and its lookups are formulas, typed and shown with the functions' names in the
/// page's language.
/// </summary>
[Page("/sheet", Title = "Spreadsheet — eQuantic Console")]
public sealed class SheetScreen : StatefulComponent
{
    private readonly SheetController _sheet = LedgerSheet.Seed(rows: 200, cols: LedgerSheet.Columns);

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
