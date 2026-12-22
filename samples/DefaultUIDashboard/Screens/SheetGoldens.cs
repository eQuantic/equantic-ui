using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using static eQuantic.UI.Components.UI;
using static eQuantic.UI.Spreadsheets.SpreadsheetsUI;

namespace eQuantic.Samples;

/// <summary>
/// The scenes of a formula written with help (#989, 7.2), written once: a sheet with the formula calculator under its
/// formula bar, in the state each one shows, drawn by both targets and compared. Photon's tests draw them through the
/// Reference backend into PNGs at a scale of 2 (<c>SpreadsheetGoldenTests</c>); a browser opens
/// <c>SheetGoldensScreen</c> (<c>/sheet-goldens</c>) and <c>scripts/check-cross-target-goldens.cs</c> holds it to the same PNGs.
/// <para>
/// A scene is a controller put in its state by the C# that follows, the way a person would have put it there: the cell
/// selected, the characters handed to the sheet one at a time, the arrows pressed. Nothing is replayed or recorded, so
/// the page reaches its state by itself on the server and in the browser, and a test reaches the same one. The scenes
/// are typed in the culture the formulas are written in (a comma between a call's arguments), which is the app's
/// default one.
/// </para>
/// <para>
/// Every scene is wrapped in <see cref="SheetGoldenTheme"/>, whose face is as wide on every target as Photon's measurer
/// measures it: what is placed by measured text (the caret, a list's panel, the hint) lands on the same pixels, so
/// the check compares those and masks only the glyphs.
/// </para>
/// </summary>
public static class SheetGoldens
{
    /// <summary>The scene's width, in dp.</summary>
    public const float Width = 600;

    /// <summary>The scene's height, in dp.</summary>
    public const float Height = 340;

    private static readonly SheetGoldenTheme Section = new();

    /// <summary>
    /// A sheet of 30 rows and 6 columns with its first four rows of amounts, the formula calculator under it, and the
    /// signature help showing at once rather than after the typing pauses.
    /// </summary>
    private static SheetController Sheet()
    {
        var sheet = new SheetController(30, 6, new FormulaCalculator());
        sheet.Entry.SignatureHelp.Delay = TimeSpan.Zero;
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 3; c++)
                sheet.Document.SetCell(new CellRef(r, c), ((r + 1) * (c + 2)).ToString());
        return sheet;
    }

    private static void Type(SheetController sheet, string text)
    {
        foreach (var character in text) sheet.HandleText(character.ToString());
        sheet.Refresh();
    }

    private static void Press(SheetController sheet, string key, KeyModifiers modifiers)
    {
        sheet.HandleKey(key, modifiers, KeyboardConvention.Standard, null);
        sheet.Refresh();
    }

    /// <summary><c>=A1+B2:C3+$A$1</c> typed in D5: the cell's editor, the formula bar and the references' outlines.</summary>
    public static SheetController ThreeReferences()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(4, 3));
        Type(sheet, "=A1+B2:C3+$A$1");
        return sheet;
    }

    /// <summary><c>=A1+</c> in C2, then ↓, Shift+↓ and Shift+→: the pointed range C3:D4, dashed.</summary>
    public static SheetController APointedRange()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(1, 2));
        Type(sheet, "=A1+");
        Press(sheet, "ArrowDown", KeyModifiers.None);
        Press(sheet, "ArrowDown", KeyModifiers.Shift);
        Press(sheet, "ArrowRight", KeyModifiers.Shift);
        return sheet;
    }

    /// <summary><c>=SUM(1,2,3,</c> in D2: the hint under the cell, its fourth parameter active.</summary>
    public static SheetController TheHint()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(1, 3));
        Type(sheet, "=SUM(1,2,3,");
        return sheet;
    }

    /// <summary><c>=co</c> in D2: the list of the functions that begin so, under the cell.</summary>
    public static SheetController TheList()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(1, 3));
        Type(sheet, "=co");
        return sheet;
    }

    /// <summary><c>=co</c> typed in the formula bar over D2: its list lying over the cells.</summary>
    public static SheetController TheFormulaBarsList()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(1, 3));
        foreach (var character in "=co") sheet.FormulaBar.HandleText(character.ToString());
        sheet.Refresh();
        return sheet;
    }

    /// <summary>
    /// The scene: the formula bar over the grid, 600 × 340 dp on the theme's ground, in the test face. The page holds the
    /// controller, and a host that builds again keeps it.
    /// </summary>
    public static VisualNode Scene(SheetController sheet) =>
        new Theme(Section, Box(new BoxStyle { Width = Width, Height = Height, Background = Section.Background },
            Column(gap: 4, children:
            [
                Row(gap: 4, children: [Flexible(FormulaBar(sheet))]),
                Flexible(Spreadsheet(sheet, width: SizeValue.Fill, height: SizeValue.Fill)),
            ])));
}
