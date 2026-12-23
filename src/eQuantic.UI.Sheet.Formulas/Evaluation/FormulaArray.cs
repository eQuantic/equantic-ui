namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The values an operator or a function of one value makes of a range (#2212), place by place, where many values are read
/// (<c>SUM((A1:A9="a")*B1:B9)</c>). Its rows and its columns each hold the lines up to the last that differs
/// (<see cref="FormulaAxis"/>). Nothing is written into a cell from it.
/// </summary>
internal sealed class FormulaArray
{
    /// <summary>The most values an array holds; past it the answer is <c>#NUM!</c>.</summary>
    public const int Limit = 4_194_304;

    /// <summary>The most characters the texts of an array hold together, sixteen for each of the most values; past it the answer
    /// is <c>#NUM!</c> too. A text of a cell's whole length beside each row of the sheet would be thirty billion of them, which
    /// a browser answers and .NET has no memory for (#2776).</summary>
    public const int CharacterLimit = 67_108_864;

    private readonly List<SheetValue> _held;
    private FormulaVector? _firstColumn;
    private FormulaVector? _firstRow;
    private FormulaRanking? _ranking;

    /// <param name="rows">The rows.</param>
    /// <param name="cols">The columns.</param>
    /// <param name="held">The values of the lines held, row by row.</param>
    public FormulaArray(FormulaAxis rows, FormulaAxis cols, List<SheetValue> held)
    {
        Rows = rows;
        Cols = cols;
        _held = held;
    }

    public FormulaAxis Rows { get; }

    public FormulaAxis Cols { get; }

    /// <summary>How many places it covers.</summary>
    public double Size => (double)Rows.Length * Cols.Length;

    /// <summary>Whether an array of these axes holds no more than <see cref="Limit"/> values.</summary>
    public static bool Fits(FormulaAxis rows, FormulaAxis cols) => (double)rows.Stored * cols.Stored <= Limit;

    /// <summary>The value at a place, <c>#N/A</c> past an end.</summary>
    public SheetValue At(int row, int col) =>
        Rows.Has(row) && Cols.Has(col)
            ? _held[Rows.At(row) * Cols.Stored + Cols.At(col)]
            : SheetValue.FromError(SheetError.NotAvailable);

    /// <summary>The row at <paramref name="row"/>, as an array of one row.</summary>
    public FormulaArray Row(int row)
    {
        var held = new List<SheetValue>();
        var at = Rows.At(row);
        for (var col = 0; col < Cols.Stored; col++) held.Add(_held[at * Cols.Stored + col]);
        return new FormulaArray(new FormulaAxis(1, 1), Cols, held);
    }

    /// <summary>The column at <paramref name="col"/>, as an array of one column.</summary>
    public FormulaArray Column(int col)
    {
        var held = new List<SheetValue>();
        var at = Cols.At(col);
        for (var row = 0; row < Rows.Stored; row++) held.Add(_held[row * Cols.Stored + at]);
        return new FormulaArray(Rows, new FormulaAxis(1, 1), held);
    }

    /// <summary>The first column as a lookup searches it, made once: a lookup of a thousand values searches one array a
    /// thousand times.</summary>
    public FormulaVector FirstColumn() => _firstColumn ??= FormulaVector.OfArray(Column(0));

    /// <summary>The first row as a lookup searches it, made once.</summary>
    public FormulaVector FirstRow() => _firstRow ??= FormulaVector.OfArray(Row(0));

    /// <summary>The numbers from the smallest up, sorted once.</summary>
    public FormulaRanking Ranking() =>
        _ranking ??= Values() is { } values ? FormulaRanking.Of(values) : FormulaRanking.PastTheLimit();

    /// <summary>The places that hold something, each value once with how many places hold it.</summary>
    public List<FormulaRun> Runs()
    {
        var runs = new List<FormulaRun>();
        for (var row = 0; row < Rows.Stored; row++)
        {
            for (var col = 0; col < Cols.Stored; col++)
            {
                var value = _held[row * Cols.Stored + col];
                if (value.Kind != SheetValueKind.Empty)
                    runs.Add(new FormulaRun(value, (double)Rows.Times(row) * Cols.Times(col)));
            }
        }
        return runs;
    }

    /// <summary>Every value the places hold, row by row, one for each place, the empty ones left out; null when there are
    /// more than <see cref="Limit"/>, since the line that stands for many is written out here.</summary>
    public List<SheetValue>? Values()
    {
        var places = 0d;
        foreach (var run in Runs()) places += run.Times;
        if (places > Limit) return null;
        var values = new List<SheetValue>();
        for (var row = 0; row < Rows.Stored; row++)
        {
            var line = new List<SheetValue>();
            for (var col = 0; col < Cols.Stored; col++)
            {
                var value = _held[row * Cols.Stored + col];
                if (value.Kind == SheetValueKind.Empty) continue;
                for (var i = 0; i < Cols.Times(col); i++) line.Add(value);
            }
            if (line.Count == 0) continue;
            for (var i = 0; i < Rows.Times(row); i++)
                foreach (var value in line) values.Add(value);
        }
        return values;
    }
}
