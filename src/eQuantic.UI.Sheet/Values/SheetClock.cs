using System.Globalization;

namespace eQuantic.UI.Sheet;

/// <summary>
/// A time of day as a text writes one, read as Excel reads it (#2212): hours and minutes, seconds after a second colon, a
/// fraction of a second, or minutes, seconds and their fraction (<c>1:30.5</c>). One of its parts may be past what it
/// counts to, up to four digits (<c>25:00</c> is an hour of the next day, <c>0:90</c> an hour and a half), and never two.
/// The morning's or the afternoon's word stands after a space, and an hour alone is a clock only with it (<c>6 PM</c>).
/// </summary>
internal sealed class SheetClock
{
    private const double MillisecondsInADay = 86_400_000;

    private readonly string _text;
    private readonly SheetCalendarNames _names;

    /// <summary>What the word before the clock says, in a culture that writes it there: the afternoon, the morning, or null
    /// where there is none.</summary>
    private bool? _afternoon;

    private SheetClock(string text, SheetCalendarNames names, int start)
    {
        _text = text;
        _names = names;
        Start = start;
        End = start;
    }

    /// <summary>Where the clock begins in the text.</summary>
    public int Start { get; private set; }

    /// <summary>Where the text goes on after it.</summary>
    public int End { get; private set; }

    /// <summary>Whether what looks like a clock is one.</summary>
    public bool IsRead { get; private set; }

    /// <summary>The time as days, 1 or more where a part is past what it counts to.</summary>
    public double Days { get; private set; }

    /// <summary>The clock in <paramref name="text"/>, read or not, or null when it holds none.</summary>
    public static SheetClock? In(string text, SheetCalendarNames names)
    {
        var colon = text.IndexOf(':');
        if (colon < 0) return AnHour(text, names);
        var start = Back(text, colon);
        while (start > 0 && IsDigit(text[start - 1])) start--;
        var clock = new SheetClock(text, names, start);
        clock.TakeTheWordBefore();
        clock.Read(start, colon);
        return clock;
    }

    /// <summary>An hour and the word after it, wherever it stands: <c>6 PM</c>, <c>1/31/2024 6 PM</c>.</summary>
    private static SheetClock? AnHour(string text, SheetCalendarNames names)
    {
        for (var at = 0; at < text.Length; at++)
        {
            if (!IsDigit(text[at]) || (at > 0 && !char.IsWhiteSpace(text[at - 1]))) continue;
            var hour = Digits(text, at);
            var clock = new SheetClock(text, names, at) { End = at + hour.Length };
            if (hour.Length > 2 || !clock.TakeTheWordAfter()) continue;
            clock.Hold(Number(hour), 0, 0, 0);
            return clock;
        }
        return null;
    }

    public static bool IsDigit(char c) => c >= '0' && c <= '9';

    /// <summary>The digits that stand at <paramref name="at"/>, none where another character does.</summary>
    public static string Digits(string text, int at)
    {
        var end = at;
        while (end < text.Length && IsDigit(text[end])) end++;
        return text.Substring(at, end - at);
    }

    /// <summary>The whole number a few digits are.</summary>
    public static int Number(string digits)
    {
        var number = 0;
        foreach (var c in digits) number = number * 10 + (c - '0');
        return number;
    }

    private static int Back(string text, int at)
    {
        while (at > 0 && char.IsWhiteSpace(text[at - 1])) at--;
        return at;
    }

    private int Forward(int at)
    {
        while (at < _text.Length && char.IsWhiteSpace(_text[at])) at++;
        return at;
    }

    /// <summary>Reads the parts, the first of them at <paramref name="hour"/>: a word before it moves the clock's start.</summary>
    private void Read(int hour, int colon)
    {
        var first = Digits(_text, hour);
        var second = Part(colon + 1);
        var third = "";
        var seconds = false;
        var next = Forward(End);
        if (second.Length > 0 && next < _text.Length && _text[next] == ':')
        {
            seconds = true;
            third = Part(next + 1);
        }
        var fraction = "";
        var point = NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;
        if (_text.Substring(End).StartsWith(point, StringComparison.Ordinal))
        {
            fraction = Digits(_text, End + point.Length);
            End += point.Length + fraction.Length;
        }
        TakeTheWordAfter();
        // "12:" is noon and "1:30:" half past one, unless a fraction or the afternoon's word follows.
        var ended = seconds ? third.Length > 0 : second.Length > 0;
        if (!ended && (_afternoon is not null || fraction.Length > 0)) return;
        if (!IsPart(first) || (second.Length > 0 && !IsPart(second)) || (third.Length > 0 && !IsPart(third))) return;
        // A fraction after two parts makes them minutes and seconds.
        if (fraction.Length > 0 && !seconds) Hold(0, Number(first), Number(second), Thousandths(fraction));
        else Hold(Number(first), Number(second), Number(third), Thousandths(fraction));
    }

    /// <summary>The digits after a colon, with the space before them, and none of either where there are no digits.</summary>
    private string Part(int at)
    {
        var from = Forward(at);
        var digits = Digits(_text, from);
        End = digits.Length > 0 ? from + digits.Length : at;
        return digits;
    }

    /// <summary>Whether a part is written as one: up to four digits, and with a zero before them no more than two.</summary>
    private static bool IsPart(string digits) =>
        digits.Length > 0 && digits.Length <= 4 && (digits.Length <= 2 || digits[0] != '0');

    /// <summary>A second's fraction as milliseconds, which is all a cell keeps of it.</summary>
    private static int Thousandths(string fraction)
    {
        var thousandths = Number((fraction + "000").Substring(0, 3));
        return fraction.Length > 3 && fraction[3] >= '5' ? thousandths + 1 : thousandths;
    }

    private void Hold(int hour, int minute, int second, int millisecond)
    {
        var past = (hour > 23 ? 1 : 0) + (minute > 59 ? 1 : 0) + (second > 59 ? 1 : 0);
        if (_afternoon is { } afternoon)
        {
            if (hour > 12 || past > 0) return;
            hour = hour % 12 + (afternoon ? 12 : 0);
        }
        else if (past > 1) return;
        Days = (((hour * 60d + minute) * 60 + second) * 1000 + millisecond) / MillisecondsInADay;
        IsRead = true;
    }

    /// <summary>Takes the morning's or the afternoon's word where one stands after a space: the culture's, English's, and
    /// their first letter where the culture's own clock writes one.</summary>
    private bool TakeTheWordAfter()
    {
        var at = Forward(End);
        if (at == End || at == _text.Length) return false;
        return Take(at, _names.Afternoon, true) || Take(at, _names.Morning, false)
            || Take(at, "PM", true) || Take(at, "AM", false)
            || (_names.WritesAfternoon && (Take(at, "P", true) || Take(at, "A", false)));
    }

    private bool Take(int at, string word, bool afternoon)
    {
        var end = at + word.Length;
        if (word.Length == 0 || end > _text.Length) return false;
        if (end < _text.Length && !char.IsWhiteSpace(_text[end])) return false;
        if (!string.Equals(_text.Substring(at, word.Length), word, StringComparison.OrdinalIgnoreCase)) return false;
        _afternoon = afternoon;
        End = end;
        return true;
    }

    /// <summary>Takes the word before the hour, in a culture that writes it there.</summary>
    private void TakeTheWordBefore()
    {
        if (!_names.AfternoonFirst) return;
        var before = _text.Substring(0, Start).TrimEnd();
        foreach (var word in new[] { _names.Morning, _names.Afternoon })
        {
            if (word.Length == 0 || !before.EndsWith(word, StringComparison.OrdinalIgnoreCase)) continue;
            _afternoon = word == _names.Afternoon;
            Start = before.Length - word.Length;
            return;
        }
    }
}
