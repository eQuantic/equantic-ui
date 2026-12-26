using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One recalculation as an evaluation sees it (#989): the clock, which the document's step reads once so two
/// <c>=NOW()</c> agree (<see cref="SheetRecalculation.Now"/>), the dice, and which cells the walk still owes a value. A
/// formula whose references are computed (<c>OFFSET</c>, <c>INDIRECT</c>) reads cells no edge of the graph names, and one
/// let go from a ring of names may read a cell the walk has not reached, so before either reads any it asks whether the
/// walk is still to compute them (<see cref="Awaits"/>). Where it is, the evaluation's answer is worth nothing: the walk
/// settles those cells (<see cref="Awaited"/>) and evaluates the formula again.
/// </summary>
internal sealed class FormulaStep
{
    private readonly Func<DateTime> _clock;
    private readonly Func<double> _dice;
    private readonly List<CellRef> _awaited = new();

    public FormulaStep(Func<DateTime> clock, Func<double> dice)
    {
        _clock = clock;
        _dice = dice;
    }

    /// <summary>The cells of a range the walk still owes a value, asked while it evaluates a formula whose references are
    /// computed or that it let go from a ring of names; null while it evaluates any other, whose cells the graph has
    /// already put before it.</summary>
    public Func<SheetRange, IReadOnlyList<CellRef>>? Owed { get; set; }

    /// <summary>The step's moment.</summary>
    public DateTime Now => _clock();

    /// <summary>The next number of the dice, from 0 up to and without 1.</summary>
    public double NextRandom() => _dice();

    /// <summary>The ranges whose held cells a formula of the step has read, kept for the others.</summary>
    public FormulaRangeCache Ranges { get; } = new();

    /// <summary>The number each text a formula of the step read as one is, <see cref="double.NaN"/> for one that is none: a
    /// column of conditional sums asks it of the same texts in every formula, and reading a text in the culture costs a
    /// thousand times what looking it up does.</summary>
    public Dictionary<string, double> Numbers { get; } = new();

    /// <summary>The cells the evaluation in hand found the walk still owes, empty when its answer stands.</summary>
    public IReadOnlyList<CellRef> Awaited => _awaited;

    /// <summary>An evaluation begins: it awaits nothing yet.</summary>
    public void Begin() => _awaited.Clear();

    /// <summary>Whether a cell of <paramref name="cells"/> is still owed its value, asked before any of them is read. Those
    /// that are become <see cref="Awaited"/>, and the reader answers nothing for them: the evaluation is thrown away. So
    /// what it reads after them is asked of nobody, since the value that chose it was not there: in
    /// <c>=IF(INDIRECT("B1"),C1,INDIRECT("D1"))</c> an owed B1 reads as empty and D1 is not one of its cells yet, and a D1
    /// that follows the formula would make a cycle of nothing.</summary>
    public bool Awaits(SheetRange cells)
    {
        if (Owed is not { } owed) return false;
        if (_awaited.Count > 0) return true;
        var found = owed(cells);
        foreach (var cell in found) _awaited.Add(cell);
        return found.Count > 0;
    }
}
