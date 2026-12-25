namespace eQuantic.UI.Sheet;

/// <summary>
/// The clipboard dialect every spreadsheet already speaks: tab-separated cells, newline-separated
/// rows, Excel's quoting for cells that CONTAIN tabs, newlines or quotes. This is what makes
/// copy/paste between this component and Excel/Google Sheets just work.
/// </summary>
public static class TsvCodec
{
    /// <summary>The longest text a copy writes, which is the longest one string holds in Chrome: a selection of more
    /// writes nothing, on every target.</summary>
    private const double MaxLength = 536_870_888;

    /// <summary>The cells of <paramref name="range"/> as the clipboard carries them: what each SHOWS, as Excel and Sheets
    /// copy (#989), which for an input no calculator claims is the input itself. A range that reaches the sheet's last row
    /// is written to the last of its rows that holds something, and one that reaches the last column to the last of its
    /// columns that does, so a whole sheet or a whole column is not thousands of empty lines; a text that ends before its
    /// range does ends with a line break, as Excel's does, which is what tells it from the same words copied elsewhere. So
    /// does one whose last line is empty, a column's empty last cell or an empty cell by itself, which pastes as an empty
    /// cell. Empty when the text would be longer than a string.</summary>
    public static string Serialize(SheetDocument document, SheetRange range) => Written(document, range, document.HeldIn(range));

    /// <summary>The same, for a caller that has read what the range holds: <paramref name="held"/>, in reading order. It
    /// costs what the range holds and one line for each of its rows, however many of its cells are empty.</summary>
    internal static string Written(SheetDocument document, SheetRange range, List<CellRef> held)
    {
        var bottom = range.TopRow;
        var right = range.LeftCol;
        foreach (var cell in held)
        {
            bottom = Math.Max(bottom, cell.Row);
            right = Math.Max(right, cell.Col);
        }
        if (range.BottomRow < document.Rows - 1) bottom = range.BottomRow;
        if (range.RightCol < document.Cols - 1) right = range.RightCol;
        var texts = new List<string>();
        var length = (double)(bottom - range.TopRow + 1) * (right - range.LeftCol + 1);
        foreach (var cell in held)
        {
            var text = Escape(document.Shown(cell));
            texts.Add(text);
            length += text.Length;
        }
        if (length > MaxLength) return "";

        var empty = new string('\t', right - range.LeftCol);
        var lines = new List<string>();
        var at = 0;
        for (var row = range.TopRow; row <= bottom; row++)
        {
            if (at == held.Count || held[at].Row > row)
            {
                lines.Add(empty);
                continue;
            }
            var parts = new List<string>();
            var col = range.LeftCol;
            for (; at < held.Count && held[at].Row == row; at++)
            {
                parts.Add(new string('\t', held[at].Col - col));
                parts.Add(texts[at]);
                col = held[at].Col;
            }
            parts.Add(new string('\t', right - col));
            lines.Add(string.Concat(parts));
        }
        var written = string.Join("\n", lines);
        var shorter = bottom < range.BottomRow || right < range.RightCol;
        // A last line with nothing in it is a row only with a line break after it: a reader takes the one before for the end.
        return shorter || lines[lines.Count - 1].Length == 0 ? written + "\n" : written;
    }

    private static string Escape(string value)
    {
        if (value.IndexOf('\t') < 0 && value.IndexOf('\n') < 0 && value.IndexOf('"') < 0)
            return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>Rows of cells. A single unquoted trailing newline (every real clipboard has one)
    /// is not a row.</summary>
    public static List<List<string>> Parse(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = "";
        var quoted = false;
        var i = 0;
        while (i < text.Length)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { cell += '"'; i += 2; continue; }
                    quoted = false;
                    i++;
                    continue;
                }
                cell += ch;
                i++;
                continue;
            }
            if (ch == '"' && cell.Length == 0) { quoted = true; i++; continue; }
            if (ch == '\t') { row.Add(cell); cell = ""; i++; continue; }
            if (ch == '\r') { i++; continue; }
            if (ch == '\n')
            {
                row.Add(cell);
                rows.Add(row);
                row = new List<string>();
                cell = "";
                i++;
                continue;
            }
            cell += ch;
            i++;
        }
        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell);
            rows.Add(row);
        }
        return rows;
    }
}
