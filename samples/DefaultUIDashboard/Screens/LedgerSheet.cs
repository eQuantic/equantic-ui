using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;

namespace eQuantic.Samples;

/// <summary>
/// The samples' ledger (#989): forty entries a sheet calculates, with their totals, a date for each one still pending and
/// a table of the statuses beside them. Written once: the dashboard transpiles this file for its <c>/sheet</c> page and
/// the desktop sample compiles the same file for its spreadsheet section, so both targets hold one sheet.
/// <para>
/// A sheet is given a <see cref="FormulaCalculator"/>, the opt-in package that makes <c>=SUM(B2:B41)</c> show a number, and
/// loads its formulas in Excel's own form, the form a cell keeps: a page in pt-BR shows <c>=VLOOKUP(C2,$K$2:$N$3,4,FALSE)</c>
/// as <c>=PROCV(C2;$K$2:$N$3;4;FALSO)</c>, so the same sheet reads in every language.
/// </para>
/// </summary>
public static class LedgerSheet
{
    /// <summary>The entries' rows, under the header's.</summary>
    private const int Entries = 40;

    /// <summary>The columns the ledger fills: the entries', an empty one and the statuses'.</summary>
    public const int Columns = 14;

    /// <summary>The ledger on a sheet of <paramref name="rows"/> by <paramref name="cols"/>.</summary>
    public static SheetController Seed(int rows, int cols)
    {
        var sheet = new SheetController(rows: rows, cols: cols, calculator: new FormulaCalculator());
        var document = sheet.Document;
        Write(document, 0, 0, ["Ledger", "Amount", "Status", "Due", "Paid", "Notes", "Follow up", "Running total", "Chase on"]);
        for (var r = 1; r <= Entries; r++)
        {
            // Written as a person in the app's culture types them, and read as the values they mean: the amounts and
            // the dates stand at the end of their cells, the words at the start, and TRUE and FALSE in the middle.
            document.SetCell(new CellRef(r, 0), $"Entry {r}");
            document.SetCell(new CellRef(r, 1), (r * 7 + r % 100 / 100.0).ToString("F2", CultureInfo.CurrentCulture));
            document.SetCell(new CellRef(r, 2), r % 3 == 0 ? "pending" : "settled");
            document.SetCell(new CellRef(r, 3), new DateTime(2026, 1, 1).AddDays(r * 3).ToString("d", CultureInfo.CurrentCulture));
            document.SetCell(new CellRef(r, 4), r % 3 == 0 ? SdkStrings.SheetFalse : SdkStrings.SheetTrue);
            // What each entry asks of the person, looked up in the table of statuses, what the amounts add up to so far,
            // and the day to chase one that is still pending: five working days after it was due.
            document.SetCell(new CellRef(r, 6), $"=VLOOKUP(C{r + 1},$K$2:$N$3,4,FALSE)");
            document.SetCell(new CellRef(r, 7), $"=SUM($B$2:B{r + 1})");
            document.SetCell(new CellRef(r, 8), $"=IF(C{r + 1}=\"pending\",WORKDAY(D{r + 1},5),\"\")");
        }
        // The totals under the amounts.
        Write(document, Entries + 1, 0, ["Total", "=SUM(B2:B41)"]);
        Write(document, Entries + 2, 0, ["Average", "=AVERAGE(B2:B41)"]);
        // A note longer than its column runs over the empty cells after it.
        document.SetCell(new CellRef(3, 5), "Reconciled against the bank statement of December, two entries pending");

        // The statuses, each with its entries counted and added up, and what it asks for. Under them, the day the first
        // pending entry is due and the names of every one of them.
        Write(document, 0, 10, ["Status", "Entries", "Amount", "Action"]);
        Write(document, 1, 10, ["pending", "=COUNTIF($C$2:$C$41,K2)", "=SUMIFS($B$2:$B$41,$C$2:$C$41,K2)", "Chase"]);
        Write(document, 2, 10, ["settled", "=COUNTIF($C$2:$C$41,K3)", "=SUMIFS($B$2:$B$41,$C$2:$C$41,K3)", "Ok"]);
        Write(document, 4, 10, ["First due", "=INDEX(D2:D41,MATCH(\"pending\",C2:C41,0))"]);
        Write(document, 5, 10, ["To chase", "=TEXTJOIN(\", \",TRUE,IF(C2:C41=\"pending\",A2:A41,\"\"))"]);
        return sheet;
    }

    private static void Write(SheetDocument document, int row, int col, string[] inputs)
    {
        for (var i = 0; i < inputs.Length; i++) document.SetCell(new CellRef(row, col + i), inputs[i]);
    }
}
