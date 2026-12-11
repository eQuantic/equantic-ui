namespace eQuantic.UI.Sheet;

/// <summary>
/// What the sheet last copied or cut (#989, 7c): the cells' inputs and where they stood, beside the text the clipboard was
/// given, which is what the cells SHOW. A paste of that same text is the sheet's own, and writes the inputs it remembers,
/// each formula with its relative references moved by the distance from its source cell (a copy), or as it was (a cut, which
/// moves a formula and leaves its text); a paste of any other text is written as it was typed.
/// <para>
/// The copy lives as Excel's copy mode does, and the controller ends it where Excel does: Escape, an entry committed or
/// cancelled, an insert, a delete, a move, and the next copy. After it ends a paste is text, whatever the clipboard holds.
/// While it lives, a paste is the sheet's own only when the clipboard's text is the text the copy gave it. What remains is
/// a copy made in another application of text identical to that, with no action in the sheet between: the platforms'
/// clipboards tell the page nothing of who wrote them, so the sheet cannot see it and takes that paste for its own.
/// </para>
/// </summary>
internal sealed class SheetCopy
{
    private readonly CellRef _origin;
    private readonly bool _cut;

    public SheetCopy(SheetDocument document, SheetRange source, string text, bool cut)
    {
        _origin = source.TopLeft;
        _cut = cut;
        Text = text;
        for (var row = source.TopRow; row <= source.BottomRow; row++)
        {
            var line = new List<string>();
            for (var col = source.LeftCol; col <= source.RightCol; col++) line.Add(document.GetCell(new CellRef(row, col)));
            Inputs.Add(line);
        }
    }

    /// <summary>The text the clipboard was given.</summary>
    public string Text { get; }

    /// <summary>The inputs of the copied cells, row by row.</summary>
    public List<List<string>> Inputs { get; } = new();

    /// <summary>Whether <paramref name="pasted"/> is the text this copy gave the clipboard, as a clipboard hands it back:
    /// with its line breaks as the platform writes them and a last one it may add.</summary>
    public bool Matches(string pasted) => Plain(pasted) == Plain(Text);

    /// <summary>What the cell the copy remembers at <paramref name="row"/> and <paramref name="col"/> (counted from its
    /// first) is written as when pasted into <paramref name="to"/>.</summary>
    public string Written(SheetDocument document, int row, int col, CellRef to) =>
        _cut
            ? Inputs[row][col]
            : document.Relocated(Inputs[row][col], new CellRef(_origin.Row + row, _origin.Col + col), to);

    private static string Plain(string text)
    {
        var plain = text.Replace("\r", "");
        var end = plain.Length;
        while (end > 0 && plain[end - 1] == '\n') end--;
        return plain.Substring(0, end);
    }
}
