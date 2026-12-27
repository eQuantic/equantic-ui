namespace eQuantic.UI.Sheet;

/// <summary>
/// One recalculation, as a document hands it to its calculator once a step ends (#989,
/// <see cref="ISheetCalculator.Recalculate"/>): what the step changed, which cells it left owing a value, the
/// document's clock, and the one door a computed value goes in by (<see cref="Hold"/>), so the document stays the one
/// writer of its values. It is the step's own: a calculator reads it and lets it go.
/// </summary>
public sealed class SheetRecalculation
{
    /// <summary>For each written cell, whether it was written with no value.</summary>
    private readonly Dictionary<long, bool> _owed;

    private bool _read;
    private DateTime _now;

    internal SheetRecalculation(SheetDocument document, IReadOnlyList<CellRef> written, Dictionary<long, bool> owed)
    {
        Document = document;
        Written = written;
        _owed = owed;
    }

    /// <summary>The sheet the step wrote, whose cells a formula reads.</summary>
    public SheetDocument Document { get; }

    /// <summary>The cells the step wrote, moved or took out, each once, in the order they were first written.</summary>
    public IReadOnlyList<CellRef> Written { get; }

    /// <summary>Whether <paramref name="cell"/> was written with no value, an input the calculator claims: it holds
    /// none until it is given one, and a calculator owes it one. A cell written with its value given
    /// (<see cref="SheetDocument.SetValue"/>), one that only moved and one the step did not write owe nothing.</summary>
    public bool Owed(CellRef cell) => _owed.TryGetValue(cell.Key, out var owed) && owed;

    /// <summary>The document's clock (<see cref="SheetDocument.Now"/>), read the first time it is asked and kept, so
    /// every formula of one step reads the same moment.</summary>
    public DateTime Now
    {
        get
        {
            if (_read) return _now;
            _now = Document.Now();
            _read = true;
            return _now;
        }
    }

    /// <summary>Gives <paramref name="cell"/> the value its input computes to. A cell that holds no input holds no
    /// value, and is left as it is.</summary>
    public void Hold(CellRef cell, SheetValue value) => Document.Hold(cell, value, Owed(cell));
}
