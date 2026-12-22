using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The numbers and dates among the values a conditional function met (#989): how many, their sum, the largest and the
/// smallest, or the first error among them. Texts, booleans and empty cells count for nothing. Each answer of the family
/// is one of these, an error before any of them.
/// </summary>
internal sealed class FormulaTally
{
    private SheetError _error = SheetError.None;
    private int _count;
    private double _sum;
    private double _largest;
    private double _smallest;

    public FormulaTally(List<SheetValue> values)
    {
        foreach (var value in values)
        {
            if (value.Kind == SheetValueKind.Error)
            {
                _error = value.Error;
                return;
            }
            if (!value.IsNumeric) continue;
            if (_count == 0 || value.Number > _largest) _largest = value.Number;
            if (_count == 0 || value.Number < _smallest) _smallest = value.Number;
            _sum += value.Number;
            _count++;
        }
    }

    /// <summary>A tally that could not be taken: every answer is the error.</summary>
    public static FormulaTally Failed(SheetError error)
    {
        var tally = new FormulaTally([]);
        tally._error = error;
        return tally;
    }

    public SheetValue Sum() => Answer(_sum);

    /// <summary>The mean, <c>#DIV/0!</c> of no number.</summary>
    public SheetValue Mean()
    {
        if (_error == SheetError.None && _count == 0) return SheetValue.FromError(SheetError.DivideByZero);
        return Answer(_sum / _count);
    }

    /// <summary>The largest number, 0 of no number.</summary>
    public SheetValue Largest() => Answer(_largest);

    /// <summary>The smallest number, 0 of no number.</summary>
    public SheetValue Smallest() => Answer(_smallest);

    private SheetValue Answer(double number) =>
        _error == SheetError.None ? SheetValue.FromNumber(number) : SheetValue.FromError(_error);
}
