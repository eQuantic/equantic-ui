using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The numbers of a range or of an array, which <c>LARGE</c> and <c>SMALL</c> count along from the smallest up and
/// <c>RANK.EQ</c> looks for a number in (#2212). The range or the array keeps it, so a <c>LARGE</c> of a thousand places,
/// or a column of them over one range, sorts its numbers once.
/// </summary>
internal sealed class FormulaRanking
{
    private readonly List<double> _numbers;
    private int _walk;

    private FormulaRanking(List<double> numbers, SheetError error)
    {
        _numbers = numbers;
        _walk = numbers.Count;
        Error = error;
    }

    /// <summary>The numbers and dates from the smallest up, the texts, booleans and empty places left out.</summary>
    public List<double> Numbers
    {
        get
        {
            if (!IsSorted) _numbers.Sort((a, b) => a.CompareTo(b));
            IsSorted = true;
            return _numbers;
        }
    }

    /// <summary>Whether the numbers stand from the smallest up.</summary>
    public bool IsSorted { get; private set; }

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
        return new FormulaRanking(numbers, error);
    }

    /// <summary>
    /// Where <paramref name="number"/> stands among the numbers, 1 being the largest, or the smallest when
    /// <paramref name="ascending"/>; 0 when it is none of them. A sort reads each number about as many times as their count
    /// can be halved, so the numbers are walked that many times before they are sorted: a range that grows with each
    /// formula of a running rank answers one of them and is never sorted, and a range a column ranks in is sorted once.
    /// </summary>
    public int RankOf(double number, bool ascending)
    {
        var below = 0;
        var above = 0;
        if (!IsSorted && _walk > 1)
        {
            _walk /= 2;
            foreach (var other in _numbers)
            {
                if (other < number) below++;
                else if (other > number) above++;
            }
        }
        else
        {
            below = CountUpTo(number, inclusive: false);
            above = _numbers.Count - CountUpTo(number, inclusive: true);
        }
        if (below + above == _numbers.Count) return 0;
        return 1 + (ascending ? below : above);
    }

    /// <summary>How many of the numbers are below <paramref name="number"/>, those equal to it counted too when
    /// <paramref name="inclusive"/>.</summary>
    private int CountUpTo(double number, bool inclusive)
    {
        var numbers = Numbers;
        var from = 0;
        var to = numbers.Count;
        while (from < to)
        {
            var middle = (from + to) / 2;
            if (numbers[middle] < number || (inclusive && numbers[middle] == number)) from = middle + 1;
            else to = middle;
        }
        return from;
    }

    /// <summary>The ranking of what holds more values than an array may.</summary>
    public static FormulaRanking PastTheLimit() => new(new List<double>(), SheetError.Number);
}
