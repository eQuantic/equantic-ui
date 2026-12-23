namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The arguments a function is called with (#989), read as the function needs them: a number, a text, a boolean, a value,
/// the numbers of every cell of a range, or the reference itself. An argument is evaluated when it is first read, so a
/// branch that is not taken is never evaluated. An argument that cannot be read as asked, or that is an error, is
/// <em>recorded</em>: the read answers a neutral value (0, empty text, false), the first such error is kept in
/// <see cref="Error"/>, and it is the function's result whatever the function answers. Nothing throws: a column of
/// <c>#N/A</c> lookups costs no exception each. A function that must see an error as a value, as <c>IFERROR</c> does,
/// reads it through <see cref="Value"/>, which records nothing.
/// </summary>
public sealed class FormulaArguments
{
    private readonly FormulaCoercion _values;
    private readonly FormulaGrid _grid;
    private readonly CellRef _at;
    private readonly FormulaStep _step;
    private readonly FormulaOperands _operands;

    /// <summary>For a call made once for each place of an array: the value of each argument at that place, null for the
    /// arguments that are not read place by place.</summary>
    private readonly IReadOnlyList<FormulaOperand?>? _place;

    internal FormulaArguments(FormulaCoercion values, FormulaGrid grid, CellRef at, FormulaStep step,
        FormulaOperands operands, IReadOnlyList<FormulaOperand?>? place = null)
    {
        _values = values;
        _grid = grid;
        _at = at;
        _step = step;
        _operands = operands;
        _place = place;
    }

    /// <summary>How many arguments the call has, the ones left out included.</summary>
    public int Count => _operands.Count;

    /// <summary>The first error a read met, <see cref="SheetError.None"/> while there is none.</summary>
    public SheetError Error { get; private set; }

    /// <summary>The date and time, from the sheet's clock: one step of the sheet reads it once, so every function of the
    /// step reads the same. A function that reads it says it is <see cref="FormulaFunction.Volatile"/>.</summary>
    public DateTime Now => _step.Now;

    /// <summary>Whether, where many values are read, an argument that reads one value was read as one while it holds many:
    /// the function is then computed for each place of it.</summary>
    internal bool ReadsPlaceByPlace { get; private set; }

    /// <summary>The cell the formula stands at. A function that reads it says it is <see cref="FormulaFunction.Placed"/>.</summary>
    internal CellRef Cell => _at;

    /// <summary>How a value is read as a number, a text or a boolean, in the sheet's culture.</summary>
    internal FormulaCoercion Coercion => _values;

    /// <summary>The cells the argument refers to, or why it has none: its own error, or <c>#VALUE!</c> for a value that
    /// is no reference, which Excel refuses where a function asks for a range.</summary>
    internal SheetError Area(int index, out SheetRange area)
    {
        area = new SheetRange(new CellRef(0, 0));
        if (Reference(index) is { } cells)
        {
            area = cells;
            return SheetError.None;
        }
        var operand = Argument(index);
        return !operand.IsList && operand.Value.Kind == SheetValueKind.Error ? operand.Value.Error : SheetError.Value;
    }

    /// <summary>How many rows and columns the argument has: the cells it refers to, the places of an array, or one for a
    /// value. The first error it is, <see cref="SheetError.None"/> otherwise.</summary>
    internal SheetError Extent(int index, out int rows, out int cols)
    {
        rows = 1;
        cols = 1;
        var operand = Argument(index);
        if (operand.IsReference)
        {
            rows = operand.Area.RowCount;
            cols = operand.Area.ColCount;
        }
        else if (operand.Array is { } array)
        {
            rows = array.Rows.Length;
            cols = array.Cols.Length;
        }
        else if (operand.Value.Kind == SheetValueKind.Error) return operand.Value.Error;
        return SheetError.None;
    }

    /// <summary>The numbers every argument stands for, each read as <see cref="Numbers"/> reads it.</summary>
    internal List<double> AllNumbers()
    {
        var numbers = new List<double>();
        for (var i = 0; i < Count; i++) numbers.AddRange(Numbers(i));
        return numbers;
    }

    /// <summary>The truths every argument stands for, each read as <see cref="TruthRuns"/> reads it.</summary>
    internal List<FormulaRun> AllTruths()
    {
        var truths = new List<FormulaRun>();
        for (var i = 0; i < Count; i++) truths.AddRange(TruthRuns(i));
        return truths;
    }

    /// <summary>The held cells of <paramref name="area"/>, row by row, read once a step.</summary>
    internal FormulaCells Cells(SheetRange area) => _grid.Cells(area);

    /// <summary>The value a cell holds, read as an argument's cells are.</summary>
    internal SheetValue Read(CellRef cell) => _grid.Read(cell);

    /// <summary>The value a lookup searches for, read as <see cref="Value"/> reads it, an empty cell being the number 0 as
    /// <c>MATCH</c> and <c>VLOOKUP</c> look one up and <c>SWITCH</c> compares one.</summary>
    internal SheetValue LookupValue(int index)
    {
        var value = Value(index);
        return value.Kind == SheetValueKind.Empty ? SheetValue.FromNumber(0) : value;
    }

    /// <summary>A mode or a flag a call may leave out: <paramref name="omitted"/> when it does, and the whole number it
    /// reads otherwise.</summary>
    internal int Option(int index, int omitted) => IsMissing(index) ? omitted : Integer(index);

    /// <summary>The argument's values place by place, null when they are more than an array holds.</summary>
    internal FormulaArray? ArrayAt(int index) => _operands.ArrayOf(Argument(index));

    /// <summary>The next number of the sheet's dice, from 0 up to and without 1. A function that asks for one says it is
    /// <see cref="FormulaFunction.Volatile"/>.</summary>
    public double NextRandom() => _step.NextRandom();

    private void Record(SheetError error)
    {
        if (Error == SheetError.None) Error = error;
    }

    private bool There(int index) => index >= 0 && index < _operands.Count;

    private FormulaOperand At(int index) => _place?[index] ?? _operands.Get(index);

    /// <summary>The argument as it is, a value or a reference, which is what <c>IF</c> and <c>CHOOSE</c> answer. An
    /// argument that is not there is an empty value.</summary>
    public FormulaOperand Argument(int index) => There(index) ? At(index) : SheetValue.Empty;

    /// <summary>The cells the argument refers to, null when it is no reference.</summary>
    public SheetRange? Reference(int index)
    {
        if (!There(index)) return null;
        var operand = At(index);
        return operand.IsReference ? operand.Area : null;
    }

    /// <summary>Whether the argument is not there, or was left out, as the second of <c>=OFFSET(C1,,1)</c> is. An empty
    /// cell given as an argument is not missing.</summary>
    public bool IsMissing(int index) => _operands.IsMissing(index);

    /// <summary>The argument as a value, as it is: an error is returned, not recorded, and a cell that holds nothing is
    /// <see cref="SheetValue.Empty"/>. A range is the value of the cell the formula's own row or column meets, or
    /// <c>#VALUE!</c>. An argument that is not there, or was left out, is empty.</summary>
    public SheetValue Value(int index)
    {
        if (!There(index)) return SheetValue.Empty;
        var operand = At(index);
        if (_place is null && _operands.Many && operand.IsMany && _operands.Reading(index) == FormulaReading.Value)
        {
            // This call's answer is not used: it is made again for each place.
            ReadsPlaceByPlace = true;
            return SheetValue.Empty;
        }
        return operand.Scalar(_grid, _at);
    }

    /// <summary>The argument as a number, as arithmetic reads it; 0, with the error recorded, when it is none.</summary>
    public double Number(int index)
    {
        var error = _values.ToNumber(Value(index), out var number);
        if (error == SheetError.None) return number;
        Record(error);
        return 0;
    }

    /// <summary>The argument as a number, a boolean (<see cref="FormulaCoercion.ToStrictNumber"/>) and a range of more than
    /// one cell being <c>#VALUE!</c>; 0, with the error recorded, when it is none.</summary>
    internal double StrictNumber(int index)
    {
        if (Reference(index) is { IsSingleCell: false })
        {
            Record(SheetError.Value);
            return 0;
        }
        var error = _values.ToStrictNumber(Value(index), out var number);
        if (error == SheetError.None) return number;
        Record(error);
        return 0;
    }

    /// <summary>The argument as a whole number, the number it is read as rounded down (toward minus infinity, so a count of
    /// -0.5 is still below zero); 0, with <c>#VALUE!</c> recorded, when it is no number or does not fit in 32 bits, as
    /// <c>1E+300</c> does not: Excel answers <c>#VALUE!</c> to a position or a count it cannot hold.</summary>
    public int Integer(int index)
    {
        var number = Math.Floor(Number(index));
        if (number >= -2147483648d && number <= 2147483647d) return (int)number;
        Record(SheetError.Value);
        return 0;
    }

    /// <summary>The argument as a text, a number written as the culture writes it; empty, with the error recorded, when it is one.</summary>
    public string Text(int index)
    {
        var error = _values.ToText(Value(index), out var text);
        if (error == SheetError.None) return text;
        Record(error);
        return "";
    }

    /// <summary>The argument as a boolean; false, with the error recorded, when it is none.</summary>
    public bool Boolean(int index)
    {
        var error = _values.ToBoolean(Value(index), out var truth);
        if (error == SheetError.None) return truth;
        Record(error);
        return false;
    }

    /// <summary>
    /// The numbers the argument stands for, a range's cells row by row: only the numbers and dates of a range, its texts,
    /// booleans and empty cells skipped, and the first error it holds recorded; a value written in the call itself is
    /// read as a number as arithmetic reads it, <c>SUM(1,"2",TRUE)</c> being 4.
    /// </summary>
    public List<double> Numbers(int index)
    {
        var numbers = new List<double>();
        if (!IsList(index))
        {
            if (!There(index)) return numbers;
            var error = _values.ToNumber(Value(index), out var number);
            if (error == SheetError.None) numbers.Add(number);
            else Record(error);
            return numbers;
        }
        foreach (var value in Values(index))
        {
            if (value.Kind == SheetValueKind.Error) Record(value.Error);
            else if (value.IsNumeric) numbers.Add(value.Number);
        }
        return numbers;
    }

    /// <summary>The numbers of the argument, read as <see cref="Numbers"/> reads them, from the smallest up. A range's and an
    /// array's are sorted once and shared, so nothing is added to them or taken from them.</summary>
    internal List<double> SortedNumbers(int index)
    {
        // A value written in the call is one number at most.
        return IsList(index) ? Ranking(index).Numbers : Numbers(index);
    }

    /// <summary>The numbers of a range or of an array, which it keeps for whatever ranks them next, and the first error it
    /// holds recorded.</summary>
    internal FormulaRanking Ranking(int index)
    {
        var operand = At(index);
        var ranking = operand.Array is { } array ? array.Ranking() : _grid.Cells(operand.Area).Ranking();
        if (ranking.Error != SheetError.None) Record(ranking.Error);
        return ranking;
    }

    /// <summary>
    /// The truths the argument stands for, a range's cells row by row: only the booleans, numbers and dates of a range
    /// (a number being true unless it is 0), its texts and empty cells skipped, and the first error it holds recorded; a
    /// value written in the call itself is read as a boolean as <see cref="Boolean"/> reads it, a text that is none
    /// skipped too, so <c>AND("x",TRUE)</c> is true.
    /// </summary>
    public List<bool> Booleans(int index)
    {
        var truths = new List<bool>();
        if (!IsList(index))
        {
            if (!There(index)) return truths;
            var written = Value(index);
            var error = _values.ToBoolean(written, out var truth);
            if (error == SheetError.None) truths.Add(truth);
            else if (written.Kind != SheetValueKind.Text) Record(error);
            return truths;
        }
        foreach (var value in Values(index))
        {
            if (value.Kind == SheetValueKind.Error) Record(value.Error);
            else if (value.Kind == SheetValueKind.Boolean || value.IsNumeric) truths.Add(value.Number != 0);
        }
        return truths;
    }

    /// <summary>
    /// The texts the argument stands for, a range's held cells row by row, each as <see cref="Text"/> reads it (a number
    /// as the culture writes it), and the first error it holds recorded; the cells that hold nothing are not in it. A
    /// value written in the call is its own text.
    /// </summary>
    public List<string> Texts(int index)
    {
        var texts = new List<string>();
        foreach (var value in Values(index))
        {
            var error = _values.ToText(value, out var text);
            if (error == SheetError.None) texts.Add(text);
            else Record(error);
        }
        return texts;
    }

    /// <summary>Whether the argument is a reference to cells, a single one or a range, rather than a value written in
    /// the call or the result of another function. A function reads the two differently where Excel does: a text in a
    /// range is skipped, and the same text written in the call is a number or an error.</summary>
    public bool IsReference(int index) => There(index) && At(index).IsReference;

    /// <summary>Whether the argument stands for values one by one, a reference or an array, which a function reads as it
    /// reads a range.</summary>
    internal bool IsList(int index) => There(index) && At(index).IsList;

    /// <summary>Whether <see cref="Number"/> would read the argument without an error, which records nothing.</summary>
    internal bool ReadsAsNumber(int index) => _values.ToNumber(Value(index), out _) == SheetError.None;

    /// <summary>Hands <paramref name="read"/> each value the argument holds with how many places hold it: the held cells of
    /// a range, the places of an array that hold something, or the value alone. No list is made of a range's cells: a
    /// column of running totals reads every cell above each total, and a list a total would cost more than its sum.</summary>
    internal void Each(int index, Action<SheetValue, double> read)
    {
        if (!There(index)) return;
        var operand = At(index);
        if (operand.IsReference) _grid.Each(operand.Area, (_, value) => read(value, 1));
        else if (operand.Array is { } array)
        {
            foreach (var run in array.Runs()) read(run.Value, run.Times);
        }
        else read(operand.Value, 1);
    }

    /// <summary>Hands <paramref name="read"/> each number of the argument, read as <see cref="Numbers"/> reads it, with how
    /// many places hold it.</summary>
    internal void EachNumber(int index, Action<double, double> read)
    {
        if (!IsList(index))
        {
            foreach (var number in Numbers(index)) read(number, 1);
            return;
        }
        Each(index, (value, times) =>
        {
            if (value.Kind == SheetValueKind.Error) Record(value.Error);
            else if (value.IsNumeric) read(value.Number, times);
        });
    }

    /// <summary>The truths of the argument as <see cref="Booleans"/> reads them, each a 1 or a 0 with how many places hold
    /// it.</summary>
    internal List<FormulaRun> TruthRuns(int index)
    {
        var runs = new List<FormulaRun>();
        if (!IsList(index))
        {
            foreach (var truth in Booleans(index)) runs.Add(new FormulaRun(SheetValue.FromBoolean(truth), 1));
            return runs;
        }
        Each(index, (value, times) =>
        {
            if (value.Kind == SheetValueKind.Error) Record(value.Error);
            else if (value.Kind == SheetValueKind.Boolean || value.IsNumeric) runs.Add(new FormulaRun(value, times));
        });
        return runs;
    }

    /// <summary>The values of the cells the argument stands for, a range's held cells row by row: the cells that hold
    /// nothing are not in it (<see cref="Size"/> counts them). Errors are values here and are not recorded, but for the
    /// <c>#NUM!</c> of an array that holds more values than one may.</summary>
    public List<SheetValue> Values(int index)
    {
        if (!There(index)) return new List<SheetValue>();
        var operand = At(index);
        if (operand.IsReference) return _grid.Held(operand.Area);
        if (operand.Array is not { } array) return new List<SheetValue> { operand.Value };
        if (array.Values() is { } values) return values;
        Record(SheetError.Number);
        return new List<SheetValue>();
    }

    /// <summary>The serial of the date or the time of day the argument's text is written as
    /// (<see cref="FormulaCoercion.ToMoment"/>); 0, with the error recorded, when it is no such text.</summary>
    internal double Moment(int index)
    {
        var error = _values.ToMoment(Value(index), out var serial);
        if (error == SheetError.None) return serial;
        Record(error);
        return 0;
    }

    /// <summary>The text at every place the argument covers, row by row, the empty ones too, which <c>TEXTJOIN</c>
    /// writes between its delimiters when it keeps them, and the first error it holds recorded.</summary>
    internal List<string> PlaceTexts(int index)
    {
        var texts = new List<string>();
        foreach (var value in Places(index))
        {
            var error = _values.ToText(value, out var text);
            if (error == SheetError.None) texts.Add(text);
            else Record(error);
        }
        return texts;
    }

    /// <summary>The text at one place of the argument, the places counted row by row from 0, the empty ones too. A place that
    /// holds no text is an empty one, its error recorded by whoever read the argument whole.</summary>
    internal string PlaceText(int index, int place)
    {
        var operand = At(index);
        var value = operand.Value;
        if (operand.IsReference)
        {
            var area = operand.Area;
            value = _grid.Read(new CellRef(area.TopRow + place / area.ColCount, area.LeftCol + place % area.ColCount));
        }
        else if (operand.Array is { } array) value = array.At(place / array.Cols.Length, place % array.Cols.Length);
        var error = _values.ToText(value, out var text);
        return error == SheetError.None ? text : "";
    }

    /// <summary>The value at every place the argument covers, row by row, the empty ones too.</summary>
    private List<SheetValue> Places(int index)
    {
        var places = new List<SheetValue>();
        if (!There(index)) return places;
        var operand = At(index);
        if (operand.IsReference)
        {
            var area = operand.Area;
            for (var row = area.TopRow; row <= area.BottomRow; row++)
                for (var col = area.LeftCol; col <= area.RightCol; col++)
                    places.Add(_grid.Read(new CellRef(row, col)));
        }
        else if (operand.Array is { } array)
        {
            for (var row = 0; row < array.Rows.Length; row++)
                for (var col = 0; col < array.Cols.Length; col++)
                    places.Add(array.At(row, col));
        }
        else places.Add(operand.Value);
        return places;
    }

    /// <summary>Whether two values are the same as <c>=</c> compares them (<see cref="FormulaCoercion.Compare"/>).</summary>
    internal bool AreEqual(SheetValue a, SheetValue b) => _values.Compare(a, b) == 0;

    /// <summary>How many cells the argument covers, the empty ones too: one for a value.</summary>
    public long Size(int index) => There(index) ? (long)At(index).Size : 0;
}
