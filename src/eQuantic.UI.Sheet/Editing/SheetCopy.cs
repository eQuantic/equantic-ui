namespace eQuantic.UI.Sheet;

/// <summary>
/// What the sheet last copied or cut (#989, 7c): the inputs of the cells that held something and where they stood, and the
/// range they were copied from, beside the text the clipboard was given, which is what the cells SHOW. A paste of that same
/// text is the sheet's own, and writes the inputs it remembers, each formula with its relative references moved by the
/// distance from its source cell (a copy), or as it was (a cut, which moves a formula and leaves its text), and empties the
/// rest of the range's size; a paste of any other text is written as it was typed.
/// <para>
/// The copy lives as Excel's copy mode does, and the controller ends it where Excel does: Escape, an entry committed or
/// cancelled, every other edit of the cells (a clear, a fill, Ctrl+Enter, a paste of other text), an insert, a delete, a
/// move, an undo, a redo, and the next copy. The paste of a copy does not end it, as Excel's copy mode serves more than one
/// paste; the first paste of a cut spends it, since Excel consumes a cut, and a paste of its text after that does nothing,
/// as Excel's emptied clipboard does, until a copy, a cut or another edit replaces the memory. After it ends a paste is
/// text, whatever the clipboard holds. What remains is that the platform clipboard still holds the cut's text, so a paste
/// of it into another application works.
/// While it lives, a paste is the sheet's own only when the clipboard's text is the text the copy gave it. What remains is
/// a copy made in another application of text identical to that, with no action in the sheet between: the platforms'
/// clipboards tell the page nothing of who wrote them, so the sheet cannot see it and takes that paste for its own.
/// </para>
/// </summary>
internal sealed class SheetCopy
{
    private readonly SheetRange _source;
    private readonly bool _cut;
    private readonly List<SheetCellInput> _cells = new();

    /// <summary>Remembers what <paramref name="source"/> holds. It reads the cells that hold something, once, for the text
    /// and for itself: a copy of a whole sheet costs what the sheet holds.</summary>
    public SheetCopy(SheetDocument document, SheetRange source, bool cut)
    {
        _source = source;
        _cut = cut;
        var held = document.HeldIn(source);
        Text = TsvCodec.Written(document, source, held);
        foreach (var cell in held) _cells.Add(new SheetCellInput(cell, document.GetCell(cell)));
    }

    /// <summary>Whether it is a cut, which Excel consumes with its first paste.</summary>
    public bool IsCut => _cut;

    /// <summary>Whether a cut has been pasted: the sheet still remembers it, so a paste of its text does nothing.</summary>
    public bool Consumed { get; private set; }

    /// <summary>Spends a cut with its first paste; a copy is never spent.</summary>
    public void Consume() => Consumed = _cut;

    /// <summary>The text the clipboard is given; empty when the selection is more than a text holds, and nothing was copied.</summary>
    public string Text { get; }

    /// <summary>The rows the copy spans, and pastes over.</summary>
    public int Rows => _source.RowCount;

    /// <summary>The columns the copy spans, and pastes over.</summary>
    public int Cols => _source.ColCount;

    /// <summary>Whether <paramref name="pasted"/> is the text this copy gave the clipboard, as a clipboard hands it back:
    /// with its line breaks as the platform writes them and a last one it may add. A text with fewer is another's: <c>x</c>
    /// is a word, and a whole column that holds it copies as <c>x</c> and a line break. An empty text is no copy's.</summary>
    public bool Matches(string pasted)
    {
        var (given, plain) = (Plain(Text), Plain(pasted));
        return plain.Length > 0 && (plain == given || plain == given + "\n");
    }

    /// <summary>Writes the copy with its first cell at <paramref name="landed"/>'s, as far as <paramref name="landed"/>
    /// reaches: the cells it remembers, and emptied every other one that holds something, since an empty cell copied clears
    /// the cell it lands on, as Excel's does.</summary>
    public void PasteInto(SheetDocument document, SheetRange landed, SheetWrite write)
    {
        var kept = new HashSet<long>();
        foreach (var held in _cells)
        {
            var to = new CellRef(landed.TopRow + held.Cell.Row - _source.TopRow, landed.LeftCol + held.Cell.Col - _source.LeftCol);
            if (!landed.Contains(to)) continue;
            kept.Add(to.Key);
            write.Put(to, _cut ? held.Input : document.Relocated(held.Input, held.Cell, to));
        }
        foreach (var cell in document.HeldIn(landed))
            if (!kept.Contains(cell.Key)) write.Put(cell, "");
    }

    private static string Plain(string text) => text.Replace("\r", "");
}
