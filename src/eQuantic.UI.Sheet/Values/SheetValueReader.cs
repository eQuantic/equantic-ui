using System.Globalization;

namespace eQuantic.UI.Sheet;

/// <summary>
/// Reads what an input means (#987), in the culture the app runs in, by .NET's own reading and as Excel reads it: one of Excel's error
/// codes; the culture's word for true or for false, in any case; a number, its group separator taken only where the
/// culture groups, and a trailing percent dividing it by a hundred; a date, a time or both, a date before 1 January 1900
/// being text, as Excel holds no serial for one; text otherwise.
/// </summary>
/// <remarks>
/// .NET reads <c>7,01</c> as 701 in English and <c>7.01</c> as 701 in Portuguese, where Excel reads both as text, so
/// a number written with a group separator is read again as the culture writes it: its whole part must split in the
/// groups <c>N0</c> writes for a number of its digits. The groups are compared rather than read from the culture's group sizes, which
/// the browser's twin does not carry. A number misgrouped is text, unless the group separator is also the culture's
/// date separator, as in German, where <c>1.5</c> is the first of May. A date is tried only for an input whose
/// marks are the ones a date is written with, so .NET's leniency (<c>7,01</c> as the first of July, <c>1 2</c> as the
/// second of January) stays out of a cell, and a clock alone is a time of day, its fraction of a day.
/// </remarks>
public sealed class SheetValueReader
{
    private const NumberStyles NumberStyle = NumberStyles.Float | NumberStyles.AllowThousands;

    /// <summary>The reader a document starts with: English's words, until a component hands the app's language's.</summary>
    public static SheetValueReader Default { get; } = new();

    public SheetValueReader(string trueWord = "TRUE", string falseWord = "FALSE")
    {
        TrueWord = trueWord;
        FalseWord = falseWord;
    }

    /// <summary>The word read as true, in any case: the culture's, which the component hands from its strings.</summary>
    public string TrueWord { get; }

    /// <summary>The word read as false, in any case.</summary>
    public string FalseWord { get; }

    /// <summary>What <paramref name="input"/> means in the culture the app runs in now: the page's in a browser, the
    /// current one in .NET, the only cultures a browser holds.</summary>
    public SheetValue Read(string input)
    {
        if (input.Length == 0) return SheetValue.Empty;
        var text = input.Trim();
        if (text.Length == 0) return SheetValue.FromText(input);
        var error = SheetValue.ErrorOf(text);
        if (error != SheetError.None) return SheetValue.FromError(error);
        if (string.Equals(text, TrueWord, StringComparison.OrdinalIgnoreCase)) return SheetValue.FromBoolean(true);
        if (string.Equals(text, FalseWord, StringComparison.OrdinalIgnoreCase)) return SheetValue.FromBoolean(false);

        var misgrouped = false;
        if (HasDigit(text))
        {
            var body = text;
            var percent = body.EndsWith('%');
            if (percent) body = body.Substring(0, body.Length - 1).TrimEnd();
            if (double.TryParse(body, NumberStyle, CultureInfo.CurrentCulture, out var number) && !double.IsInfinity(number))
            {
                if (GroupedAsTheCultureWrites(body))
                    return SheetValue.FromNumber(percent ? number / 100 : number);
                misgrouped = true;
            }
            if (percent) return SheetValue.FromText(input);
        }

        if (misgrouped && NumberFormatInfo.CurrentInfo.NumberGroupSeparator != DateTimeFormatInfo.CurrentInfo.DateSeparator)
            return SheetValue.FromText(input);
        if (!WrittenAsADate(text)) return SheetValue.FromText(input);
        if (HasClock(text) && TimeOnly.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var time))
            return SheetValue.FromSerial(time.ToTimeSpan().TotalDays);
        if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date) && date.Year >= 1900)
            return SheetValue.FromDate(date);
        return SheetValue.FromText(input);
    }

    /// <summary>
    /// What <paramref name="value"/> shows as Excel's General format writes it in the culture the app runs in: a
    /// number in up to fifteen significant digits, a date in the culture's short date, a time of day alone in its short
    /// time and a date with a time in both, a serial outside the calendar as <c>####</c>, which Excel fills the cell with,
    /// a boolean as this reader's word, an error as its code.
    /// </summary>
    public string Write(SheetValue value)
    {
        switch (value.Kind)
        {
            case SheetValueKind.Number:
                return value.Number.ToString("G15", CultureInfo.CurrentCulture);
            case SheetValueKind.Date:
                if (!value.IsInCalendar) return "####";
                var date = value.Date;
                if (value.Number < 1) return date.ToString("t", CultureInfo.CurrentCulture);
                return date.TimeOfDay == TimeSpan.Zero
                    ? date.ToString("d", CultureInfo.CurrentCulture)
                    : date.ToString("g", CultureInfo.CurrentCulture);
            case SheetValueKind.Boolean:
                return value.IsTrue ? TrueWord : FalseWord;
            case SheetValueKind.Error:
                return SheetValue.CodeOf(value.Error);
            case SheetValueKind.Text:
                return value.Text;
            default:
                return "";
        }
    }

    private static bool HasDigit(string text)
    {
        foreach (var c in text)
            if (c >= '0' && c <= '9') return true;
        return false;
    }

    /// <summary>
    /// Whether the whole part of a number .NET read splits in the groups the culture writes for it, when it holds a
    /// group separator at all: <c>1,000</c> in English, <c>1.000,5</c> in Portuguese and <c>1,00,000</c> in Indian
    /// English do, and <c>7,01</c> in English does not. The first group may be longer, for leading zeros.
    /// </summary>
    private static bool GroupedAsTheCultureWrites(string body)
    {
        var format = NumberFormatInfo.CurrentInfo;
        var start = 0;
        if (body.StartsWith(format.NegativeSign, StringComparison.Ordinal)) start = format.NegativeSign.Length;
        else if (body.StartsWith(format.PositiveSign, StringComparison.Ordinal)) start = format.PositiveSign.Length;
        var end = body.IndexOf(format.NumberDecimalSeparator, start, StringComparison.Ordinal);
        if (end < 0) end = body.Length;
        for (var i = start; i < end; i++)
        {
            if (body[i] == 'e' || body[i] == 'E')
            {
                end = i;
                break;
            }
        }
        var whole = body.Substring(start, end - start).Trim();
        // .NET takes a separator anywhere in the whole part (5, and 1,,000 are 5 and 1000), and the culture
        // writes one only between two digits.
        for (var i = 0; i < whole.Length; i++)
        {
            var digit = whole[i] >= '0' && whole[i] <= '9';
            if (digit) continue;
            if (i == 0 || i == whole.Length - 1) return false;
            var before = whole[i - 1] >= '0' && whole[i - 1] <= '9';
            if (!before) return false;
        }
        var groups = Groups(whole);
        if (groups.Count < 2) return true;
        // The groups the culture writes for a number of this many digits, read from a probe of the same count and
        // never from the number itself: a double of 18 digits or more rounds to a power of ten (999,999,999,999,999,999
        // is 1e18), which N0 writes with one more group.
        var written = Groups(Math.Pow(10, SignificantDigits(whole) - 1).ToString("N0", CultureInfo.CurrentCulture));
        if (written.Count != groups.Count) return false;
        for (var i = 1; i < groups.Count; i++)
            if (groups[i] != written[i]) return false;
        return true;
    }

    /// <summary>How many digits <paramref name="whole"/> holds from its first one that is not zero: the length of the
    /// number it is, one for zero.</summary>
    private static int SignificantDigits(string whole)
    {
        var digits = 0;
        foreach (var c in whole)
        {
            if (c < '0' || c > '9') continue;
            if (digits == 0 && c == '0') continue;
            digits++;
        }
        return Math.Max(digits, 1);
    }

    /// <summary>The lengths of the runs of digits in <paramref name="text"/>, in order.</summary>
    private static List<int> Groups(string text)
    {
        var groups = new List<int>();
        var run = 0;
        foreach (var c in text)
        {
            if (c >= '0' && c <= '9') run++;
            else if (run > 0)
            {
                groups.Add(run);
                run = 0;
            }
        }
        if (run > 0) groups.Add(run);
        return groups;
    }

    /// <summary>
    /// Whether an input is written with a date's marks: with a letter anywhere (a month's name, a clock's AM), .NET decides;
    /// without one, its numbers must be separated by the culture's date or time separator, a slash, a hyphen or a
    /// colon, white space alone separating none.
    /// </summary>
    private static bool WrittenAsADate(string text)
    {
        foreach (var c in text)
            if (char.IsLetter(c)) return true;
        var format = DateTimeFormatInfo.CurrentInfo;
        var marked = false;
        foreach (var c in text)
        {
            if ((c >= '0' && c <= '9') || char.IsWhiteSpace(c)) continue;
            if (c == '/' || c == '-' || c == ':' || format.DateSeparator.IndexOf(c) >= 0 || format.TimeSeparator.IndexOf(c) >= 0)
                marked = true;
            else return false;
        }
        return marked;
    }

    /// <summary>Whether a text holds a clock's marks: a colon, the culture's time separator, or its AM or PM at the end
    /// (<c>3 PM</c>). .NET's <c>TimeOnly</c> also reads a date's words as midnight, so a text without them is no
    /// time of day.</summary>
    private static bool HasClock(string text)
    {
        if (text.IndexOf(':') >= 0 || text.IndexOf(DateTimeFormatInfo.CurrentInfo.TimeSeparator, StringComparison.Ordinal) >= 0)
            return true;
        // The culture's designators, as a time's picture writes them: the browser holds no AMDesignator.
        var am = new DateTime(2023, 1, 1, 1, 0, 0).ToString("tt", CultureInfo.CurrentCulture);
        var pm = new DateTime(2023, 1, 1, 13, 0, 0).ToString("tt", CultureInfo.CurrentCulture);
        return (am.Length > 0 && text.EndsWith(am, StringComparison.OrdinalIgnoreCase))
            || (pm.Length > 0 && text.EndsWith(pm, StringComparison.OrdinalIgnoreCase));
    }
}
