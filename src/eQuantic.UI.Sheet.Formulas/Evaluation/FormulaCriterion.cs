using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A criteria of <c>SUMIF</c> and its family (#989), read once a call: an operator (<c>=</c>, <c>&lt;&gt;</c>,
/// <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c>, or none, which is equality) and what follows it, read as the
/// sheet reads it, a number, a percent or a date in the culture, a boolean, an error, or else a text with Excel's
/// wildcards. A number is equal to a number and to a text that reads as it; an order is between values of one kind only;
/// <c>&lt;&gt;</c> is everything equality is not. A criteria that is an empty cell is the number 0. <c>""</c> meets an
/// empty cell and an empty text, <c>"="</c> an empty cell alone, <c>"&lt;&gt;"</c> every cell that is not empty, and an
/// order with nothing after it (<c>"&gt;"</c>) none. A text with neither a <c>*</c> nor a <c>?</c> is compared as it is
/// written, a <c>~</c> in it included.
/// </summary>
internal sealed class FormulaCriterion
{
    /// <summary>The most characters a criteria holds: Excel answers <c>#VALUE!</c> to a longer one.</summary>
    public const int Limit = 255;

    private readonly FormulaCoercion _values;
    private readonly FormulaOperator _operator = FormulaOperator.Equal;
    private readonly SheetValue _operand;
    private readonly FormulaPattern? _pattern;

    /// <summary>Whether no operator is written, which tells <c>""</c> from <c>"="</c>.</summary>
    private readonly bool _bare = true;

    public FormulaCriterion(SheetValue criteria, FormulaCoercion values)
    {
        _values = values;
        if (criteria.Kind != SheetValueKind.Text)
        {
            _operand = criteria.Kind == SheetValueKind.Empty ? SheetValue.FromNumber(0) : criteria;
            return;
        }
        var text = criteria.Text;
        var length = 0;
        if (text.StartsWith("<>", StringComparison.Ordinal))
        {
            _operator = FormulaOperator.NotEqual;
            length = 2;
        }
        else if (text.StartsWith("<=", StringComparison.Ordinal))
        {
            _operator = FormulaOperator.LessOrEqual;
            length = 2;
        }
        else if (text.StartsWith(">=", StringComparison.Ordinal))
        {
            _operator = FormulaOperator.GreaterOrEqual;
            length = 2;
        }
        else if (text.StartsWith("<", StringComparison.Ordinal))
        {
            _operator = FormulaOperator.Less;
            length = 1;
        }
        else if (text.StartsWith(">", StringComparison.Ordinal))
        {
            _operator = FormulaOperator.Greater;
            length = 1;
        }
        else if (text.StartsWith("=", StringComparison.Ordinal)) length = 1;
        _bare = length == 0;
        _operand = Operand(text.Substring(length));
        if (_operand.Kind == SheetValueKind.Text && FormulaPattern.IsWritten(_operand.Text)) _pattern = new FormulaPattern(_operand.Text);
    }

    private SheetValue Operand(string text)
    {
        var error = SheetValue.ErrorOf(text);
        if (error != SheetError.None) return SheetValue.FromError(error);
        var written = SheetValue.FromText(text);
        if (_values.ToNumber(written, out var number) == SheetError.None) return SheetValue.FromNumber(number);
        if (_values.ToBoolean(written, out var truth) == SheetError.None) return SheetValue.FromBoolean(truth);
        return written;
    }

    /// <summary>Whether an empty cell meets it.</summary>
    public bool MeetsEmpty => Meets(SheetValue.Empty);

    public bool Meets(SheetValue value)
    {
        if (_operator == FormulaOperator.Equal) return IsOperand(value);
        if (_operator == FormulaOperator.NotEqual) return !IsOperand(value);
        if (!Ordered(value)) return false;
        var order = _values.Compare(value, _operand);
        if (_operator == FormulaOperator.Less) return order < 0;
        if (_operator == FormulaOperator.LessOrEqual) return order <= 0;
        if (_operator == FormulaOperator.Greater) return order > 0;
        return order >= 0;
    }

    /// <summary>Whether <paramref name="value"/> is of the kind the operand is ordered among.</summary>
    private bool Ordered(SheetValue value)
    {
        if (_operand.Kind == SheetValueKind.Number || _operand.Kind == SheetValueKind.Date) return value.IsNumeric;
        if (_operand.Kind == SheetValueKind.Error || IsNothing) return false;
        return value.Kind == _operand.Kind;
    }

    /// <summary>Whether nothing follows the operator.</summary>
    private bool IsNothing => _operand.Kind == SheetValueKind.Text && _operand.Text.Length == 0;

    private bool IsOperand(SheetValue value)
    {
        if (value.Kind == SheetValueKind.Empty) return IsNothing;
        if (IsNothing && !_bare) return false;
        switch (_operand.Kind)
        {
            case SheetValueKind.Number:
            case SheetValueKind.Date:
                if (value.IsNumeric) return _values.Compare(value, _operand) == 0;
                if (value.Kind != SheetValueKind.Text || _values.ToNumber(value, out var number) != SheetError.None)
                    return false;
                return _values.Compare(SheetValue.FromNumber(number), _operand) == 0;
            case SheetValueKind.Boolean:
                return value.Kind == SheetValueKind.Boolean && value.Number == _operand.Number;
            case SheetValueKind.Error:
                return value.Kind == SheetValueKind.Error && value.Error == _operand.Error;
            default:
                if (value.Kind != SheetValueKind.Text) return false;
                return _pattern is null
                    ? string.Equals(value.Text, _operand.Text, StringComparison.OrdinalIgnoreCase)
                    : _pattern.Matches(value.Text);
        }
    }
}
