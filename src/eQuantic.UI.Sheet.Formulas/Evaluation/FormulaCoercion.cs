using System.Globalization;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// How Excel reads a value as a number, a text or a boolean, and how it orders two of them (#989), in the culture the
/// sheet's reader reads in. Nothing throws: a value that cannot be read answers the error it is, or <c>#VALUE!</c>,
/// and the caller returns it, which is how an error propagates. A coercion reads the sheet's <see cref="SheetValueReader"/>
/// at the moment it is made, so a formula evaluates with the words and the culture of its own step.
/// </summary>
internal sealed class FormulaCoercion
{
    /// <summary>The most characters a cell holds in Excel, past which most functions answer <c>#VALUE!</c>.</summary>
    public const int TextLimit = 32767;

    private readonly SheetValueReader _reader;

    /// <summary>The number each text was read as, <see cref="double.NaN"/> for one that is none.</summary>
    private readonly Dictionary<string, double> _numbers;

    /// <param name="reader">What reads an input in the sheet's culture.</param>
    /// <param name="numbers">The texts already read as numbers (<see cref="FormulaStep.Numbers"/>), its own when none is
    /// given.</param>
    public FormulaCoercion(SheetValueReader reader, Dictionary<string, double>? numbers = null)
    {
        _reader = reader;
        _numbers = numbers ?? new Dictionary<string, double>();
    }

    /// <summary>
    /// The number <paramref name="value"/> is in arithmetic: a number or a date as it is, a boolean as 1 or 0, an empty
    /// cell as 0, a text the culture reads as a number or a date as that number, and so is an amount written with the
    /// culture's currency symbol or as an accountant writes a negative one (<c>$1,234</c>, <c>-$5</c>, <c>(5)</c>).
    /// Any other text is <c>#VALUE!</c> (a boolean's word included: <c>="TRUE"+1</c> is an error in Excel), and an error
    /// is itself.
    /// </summary>
    public SheetError ToNumber(SheetValue value, out double number)
    {
        number = 0;
        switch (value.Kind)
        {
            case SheetValueKind.Number:
            case SheetValueKind.Date:
            case SheetValueKind.Boolean:
                number = value.Number;
                return SheetError.None;
            case SheetValueKind.Empty:
                return SheetError.None;
            case SheetValueKind.Error:
                return value.Error;
            default:
                if (!_numbers.TryGetValue(value.Text, out var written))
                {
                    written = Written(value.Text);
                    _numbers[value.Text] = written;
                }
                if (double.IsNaN(written)) return SheetError.Value;
                number = written;
                return SheetError.None;
        }
    }

    /// <summary>The number <paramref name="value"/> is to the functions Excel took from its Analysis ToolPak (<c>EDATE</c>,
    /// <c>WEEKNUM</c>, <c>RANDBETWEEN</c>…): as <see cref="ToNumber"/> reads it, but for a boolean, which they refuse.</summary>
    public SheetError ToStrictNumber(SheetValue value, out double number)
    {
        number = 0;
        return value.Kind == SheetValueKind.Boolean ? SheetError.Value : ToNumber(value, out number);
    }

    /// <summary>The number a text is written as, <see cref="double.NaN"/> when it is none.</summary>
    private double Written(string text)
    {
        var read = _reader.Read(text);
        if (read.IsNumeric) return read.Number;
        return IsMoney(text, out var amount) ? amount : double.NaN;
    }

    /// <summary>
    /// Whether <paramref name="text"/> is an amount of money in the culture, as .NET reads one. .NET takes a group
    /// separator anywhere, so what is left without the symbol, the sign and the parentheses is asked of the reader too,
    /// which is the one judge of how a number is grouped: <c>$7,01</c> is no number, as <c>7,01</c> is none.
    /// </summary>
    private bool IsMoney(string text, out double number)
    {
        if (!double.TryParse(text, NumberStyles.Currency, CultureInfo.CurrentCulture, out number) || double.IsInfinity(number))
        {
            number = 0;
            return false;
        }
        var format = NumberFormatInfo.CurrentInfo;
        var digits = text.Replace(format.CurrencySymbol, "").Replace("(", "").Replace(")", "")
            .Replace(format.NegativeSign, "").Replace(format.PositiveSign, "").Trim();
        if (_reader.Read(digits).Kind == SheetValueKind.Number) return true;
        number = 0;
        return false;
    }

    /// <summary>
    /// The date or the time of day <paramref name="value"/> is written as, as its serial, which is what
    /// <c>DATEVALUE</c> and <c>TIMEVALUE</c> read: a text the culture reads as one. Anything else is <c>#VALUE!</c>, a
    /// date cell included, being a number, and an error is itself.
    /// </summary>
    public SheetError ToMoment(SheetValue value, out double serial)
    {
        serial = 0;
        if (value.Kind == SheetValueKind.Error) return value.Error;
        if (value.Kind != SheetValueKind.Text) return SheetError.Value;
        var read = _reader.Read(value.Text);
        if (read.Kind != SheetValueKind.Date) return SheetError.Value;
        serial = read.Number;
        return SheetError.None;
    }

    /// <summary><paramref name="text"/> as a function's answer: itself, or <c>#VALUE!</c> past what a cell holds.</summary>
    public static SheetValue Held(string text) =>
        text.Length > TextLimit ? SheetValue.FromError(SheetError.Value) : SheetValue.FromText(text);

    /// <summary><paramref name="text"/> cut at what a cell holds, which is what <c>&amp;</c> and <c>CONCATENATE</c>
    /// answer.</summary>
    public static string Cut(string text) => text.Length > TextLimit ? text.Substring(0, TextLimit) : text;

    /// <summary>
    /// The text <paramref name="value"/> is when it is joined or asked for as text: a number as General writes it in
    /// the culture, a date as its serial (Excel joins the number a date is), a boolean as the culture's word, an empty
    /// cell as nothing. An error is itself.
    /// </summary>
    public SheetError ToText(SheetValue value, out string text)
    {
        text = "";
        switch (value.Kind)
        {
            case SheetValueKind.Number:
            case SheetValueKind.Date:
                text = _reader.Write(SheetValue.FromNumber(value.Number));
                return SheetError.None;
            case SheetValueKind.Boolean:
                text = _reader.Write(value);
                return SheetError.None;
            case SheetValueKind.Text:
                text = value.Text;
                return SheetError.None;
            case SheetValueKind.Error:
                return value.Error;
            default:
                return SheetError.None;
        }
    }

    /// <summary>
    /// The truth <paramref name="value"/> is: a boolean as it is, a number or a date true unless it is 0, an empty cell
    /// false, a text true or false when it is the culture's word for one, in any case, and <c>#VALUE!</c> otherwise.
    /// </summary>
    public SheetError ToBoolean(SheetValue value, out bool truth)
    {
        truth = false;
        switch (value.Kind)
        {
            case SheetValueKind.Boolean:
            case SheetValueKind.Number:
            case SheetValueKind.Date:
                truth = value.Number != 0;
                return SheetError.None;
            case SheetValueKind.Empty:
                return SheetError.None;
            case SheetValueKind.Error:
                return value.Error;
            default:
                if (string.Equals(value.Text, _reader.TrueWord, StringComparison.OrdinalIgnoreCase))
                {
                    truth = true;
                    return SheetError.None;
                }
                if (string.Equals(value.Text, _reader.FalseWord, StringComparison.OrdinalIgnoreCase)) return SheetError.None;
                return SheetError.Value;
        }
    }

    /// <summary>
    /// Orders two values as Excel compares them: numbers (dates among them) before texts before <c>FALSE</c> before
    /// <c>TRUE</c>, texts without regard to case and by the culture's collation (<c>"é"</c> before <c>"f"</c>), numbers as equal when they are the same in fifteen significant digits,
    /// and an empty cell as the zero, the empty text or the <c>FALSE</c> of what it is compared with. Answers a negative
    /// number, 0 or a positive one. Neither value is an error: the caller propagates those first.
    /// </summary>
    public int Compare(SheetValue a, SheetValue b)
    {
        // The pair a condition compares thousands of times a formula.
        if (a.Kind == SheetValueKind.Number && b.Kind == SheetValueKind.Number) return CompareNumbers(a.Number, b.Number);
        var left = a.Kind == SheetValueKind.Empty ? Neutral(b) : a;
        var right = b.Kind == SheetValueKind.Empty ? Neutral(a) : b;
        var rankLeft = Rank(left);
        var rankRight = Rank(right);
        if (rankLeft != rankRight) return rankLeft < rankRight ? -1 : 1;
        if (rankLeft == 1) return Math.Sign(string.Compare(left.Text, right.Text, StringComparison.CurrentCultureIgnoreCase));
        if (rankLeft == 2) return left.Number.CompareTo(right.Number);
        return CompareNumbers(left.Number, right.Number);
    }

    /// <summary>
    /// Orders two values as a lookup does: numbers by every bit they hold, <c>0.1+0.2</c> being above <c>0.3</c>, then texts,
    /// <c>FALSE</c>, <c>TRUE</c>, the errors, all of them alike, and an empty cell above them all.
    /// </summary>
    public int Order(SheetValue a, SheetValue b)
    {
        var rankLeft = OrderRank(a);
        var rankRight = OrderRank(b);
        if (rankLeft != rankRight) return rankLeft < rankRight ? -1 : 1;
        if (rankLeft == 0 || rankLeft == 2) return a.Number < b.Number ? -1 : a.Number > b.Number ? 1 : 0;
        return rankLeft == 1 ? Math.Sign(string.Compare(a.Text, b.Text, StringComparison.CurrentCultureIgnoreCase)) : 0;
    }

    private static int OrderRank(SheetValue value)
    {
        if (value.IsNumeric) return 0;
        if (value.Kind == SheetValueKind.Error) return 3;
        return value.Kind == SheetValueKind.Empty ? 4 : Rank(value);
    }

    /// <summary>What an empty cell is beside <paramref name="other"/>: its zero, its empty text or its false.</summary>
    private static SheetValue Neutral(SheetValue other)
    {
        if (other.Kind == SheetValueKind.Text) return SheetValue.FromText("");
        if (other.Kind == SheetValueKind.Boolean) return SheetValue.FromBoolean(false);
        return SheetValue.FromNumber(0);
    }

    private static int Rank(SheetValue value)
    {
        if (value.Kind == SheetValueKind.Text) return 1;
        if (value.Kind == SheetValueKind.Boolean) return 2;
        return 0;
    }

    /// <summary>Two numbers are equal when they agree to the fifteen digits Excel keeps: <c>0.1+0.2</c> is <c>0.3</c>.</summary>
    private static int CompareNumbers(double x, double y)
    {
        if (x == y) return 0;
        var near = Math.Abs(x - y) <= Math.Max(Math.Abs(x), Math.Abs(y)) * 1e-14;
        if (near && x.ToString("G15", CultureInfo.InvariantCulture) == y.ToString("G15", CultureInfo.InvariantCulture))
            return 0;
        return x < y ? -1 : 1;
    }
}
