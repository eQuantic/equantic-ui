using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The numbers of a range or of an array from the smallest up, which <c>LARGE</c> and <c>SMALL</c> count along and
/// <c>RANK.EQ</c> halves (#2212). The range or the array keeps it, so a <c>LARGE</c> of a thousand places, or a column of
/// them over one range, sorts its numbers once.
/// </summary>
internal sealed class FormulaRanking
{
    private FormulaRanking(List<double> numbers, SheetError error)
    {
        Numbers = numbers;
        Error = error;
    }

    /// <summary>The numbers and dates, the texts, booleans and empty places left out.</summary>
    public List<double> Numbers { get; }

    /// <summary>The first error met among the values, which is the answer of whatever reads the ranking.</summary>
    public SheetError Error { get; }

    /// <summary>The ranking of <paramref name="values"/>.</summary>
    public static FormulaRanking Of(IEnumerable<SheetValue> values)
    {
        var numbers = new List<double>();
        var error = SheetError.None;
        foreach (var value in values)
        {
            if (value.IsNumeric) numbers.Add(value.Number);
            else if (error == SheetError.None && value.Kind == SheetValueKind.Error) error = value.Error;
        }
        numbers.Sort((a, b) => a.CompareTo(b));
        return new FormulaRanking(numbers, error);
    }

    /// <summary>The ranking of what holds more values than an array may.</summary>
    public static FormulaRanking PastTheLimit() => new(new List<double>(), SheetError.Number);
}
