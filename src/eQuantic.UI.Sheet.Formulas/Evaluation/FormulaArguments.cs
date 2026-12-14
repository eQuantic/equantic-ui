namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The arguments a function is called with (#989), read as the function needs them: a number, a text, a boolean, a value
/// or the numbers of every cell of a range. An argument that cannot be read as asked, or that is an error, is
/// <em>recorded</em>: the read answers a neutral value (0, empty text, false), the first such error is kept in
/// <see cref="Error"/>, and it is the function's result whatever the function answers. Nothing throws: a column of
/// <c>#N/A</c> lookups costs no exception each. A function that must see an error as a value, as <c>IFERROR</c> does,
/// reads it through <see cref="Value"/>, which records nothing.
/// </summary>
public sealed class FormulaArguments
{
    private readonly FormulaCoercion _values;
    private readonly SheetDocument _document;
    private readonly CellRef _at;
    private readonly IReadOnlyList<FormulaOperand> _operands;

    internal FormulaArguments(FormulaCoercion values, SheetDocument document, CellRef at, IReadOnlyList<FormulaOperand> operands)
    {
        _values = values;
        _document = document;
        _at = at;
        _operands = operands;
    }

    /// <summary>How many arguments the call has, the ones left out included.</summary>
    public int Count => _operands.Count;

    /// <summary>The first error a read met, <see cref="SheetError.None"/> while there is none.</summary>
    public SheetError Error { get; private set; }

    private void Record(SheetError error)
    {
        if (Error == SheetError.None) Error = error;
    }

    /// <summary>The argument as a value, as it is: an error is returned, not recorded, and a cell that holds nothing is
    /// <see cref="SheetValue.Empty"/>. A range is the value of the cell the formula's own row or column meets, or
    /// <c>#VALUE!</c>. An argument that is not there, or was left out, is empty.</summary>
    public SheetValue Value(int index) =>
        index < 0 || index >= _operands.Count ? SheetValue.Empty : _operands[index].Scalar(_document, _at);

    /// <summary>The argument as a number, as arithmetic reads it; 0, with the error recorded, when it is none.</summary>
    public double Number(int index)
    {
        var error = _values.ToNumber(Value(index), out var number);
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
        if (index < 0 || index >= _operands.Count) return numbers;
        var operand = _operands[index];
        if (!operand.IsArea)
        {
            var error = _values.ToNumber(operand.Scalar(_document, _at), out var number);
            if (error == SheetError.None) numbers.Add(number);
            else Record(error);
            return numbers;
        }
        foreach (var value in operand.Held(_document))
        {
            if (value.Kind == SheetValueKind.Error) Record(value.Error);
            else if (value.Kind == SheetValueKind.Number || value.Kind == SheetValueKind.Date) numbers.Add(value.Number);
        }
        return numbers;
    }

    /// <summary>
    /// The truths the argument stands for, a range's cells row by row: only the booleans, numbers and dates of a range
    /// (a number being true unless it is 0), its texts and empty cells skipped, and the first error it holds recorded; a
    /// value written in the call itself is read as a boolean as <see cref="Boolean"/> reads it.
    /// </summary>
    public List<bool> Booleans(int index)
    {
        var truths = new List<bool>();
        if (index < 0 || index >= _operands.Count) return truths;
        var operand = _operands[index];
        if (!operand.IsArea)
        {
            var error = _values.ToBoolean(operand.Scalar(_document, _at), out var truth);
            if (error == SheetError.None) truths.Add(truth);
            else Record(error);
            return truths;
        }
        foreach (var value in operand.Held(_document))
        {
            if (value.Kind == SheetValueKind.Error) Record(value.Error);
            else if (value.Kind == SheetValueKind.Boolean || value.Kind == SheetValueKind.Number || value.Kind == SheetValueKind.Date)
                truths.Add(value.Number != 0);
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
        if (index < 0 || index >= _operands.Count) return texts;
        var operand = _operands[index];
        if (!operand.IsArea)
        {
            var error = _values.ToText(operand.Scalar(_document, _at), out var text);
            if (error == SheetError.None) texts.Add(text);
            else Record(error);
            return texts;
        }
        foreach (var value in operand.Held(_document))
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
    public bool IsReference(int index) => index >= 0 && index < _operands.Count && _operands[index].IsArea;

    /// <summary>Whether <see cref="Number"/> would read the argument without an error, which records nothing.</summary>
    internal bool ReadsAsNumber(int index) => _values.ToNumber(Value(index), out _) == SheetError.None;

    /// <summary>The values of the cells the argument stands for, a range's held cells row by row: the cells that hold
    /// nothing are not in it (<see cref="Size"/> counts them). Errors are values here and are not recorded.</summary>
    public List<SheetValue> Values(int index) =>
        index < 0 || index >= _operands.Count ? new List<SheetValue>() : _operands[index].Held(_document);

    /// <summary>How many cells the argument covers, the empty ones too: one for a value.</summary>
    public long Size(int index) => index < 0 || index >= _operands.Count ? 0 : _operands[index].Size;
}
