using System.Globalization;

namespace eQuantic.UI.Sheet;

/// <summary>
/// How the culture the app runs in writes a date and a time of day (#2212): the names of its months and of its days, its
/// words for the morning and the afternoon, and the order of a short date's numbers. Each is read from a date the
/// culture writes, since that is what a browser holds of it.
/// </summary>
internal sealed class SheetCalendarNames
{
    /// <summary>31 October 2023, a Tuesday, at one in the afternoon: no two of its numbers are alike.</summary>
    private static readonly DateTime Sample = new(2023, 10, 31, 13, 0, 0);

    /// <summary>The same day, at one in the morning.</summary>
    private static readonly DateTime Early = new(2023, 10, 31, 1, 0, 0);

    /// <summary>A day of another month, which the culture writes as it writes <see cref="Sample"/> but for the month.</summary>
    private static readonly DateTime OtherMonth = new(2023, 8, 31, 13, 0, 0);

    /// <summary>The words .NET reads beside a date and a cell does not: a zone, and English's own for the years since
    /// Christ, <c>A10-12</c> being a code and no day.</summary>
    private static readonly string[] BesideADate = ["Z", "GMT", "UTC", "A", "AD"];

    private readonly string _key;
    private readonly List<string> _months = new();
    private readonly List<string> _shortMonths = new();
    private readonly List<string> _days = new();
    private readonly string _longDate;

    private SheetCalendarNames(string key)
    {
        _key = key;
        for (var month = 1; month <= 12; month++)
        {
            var first = new DateTime(2023, month, 1);
            _months.Add(Written(first, "MMMM").ToLower());
            _shortMonths.Add(Written(first, "MMM").ToLower());
        }
        for (var day = 1; day <= 7; day++)
        {
            var date = new DateTime(2023, 10, day);
            _days.Add(FirstWord(Written(date, "dddd")).ToLower());
            _days.Add(FirstWord(Written(date, "ddd")).ToLower());
        }
        _longDate = Written(Sample, "D");
        Morning = Written(Early, "tt");
        Afternoon = Written(Sample, "tt");
        var clock = Written(Sample, "t");
        WritesAfternoon = Afternoon.Length > 0 && clock.IndexOf(Afternoon, StringComparison.Ordinal) >= 0;
        AfternoonFirst = WritesAfternoon ? clock.StartsWith(Afternoon, StringComparison.Ordinal) : IsEastAsian(Afternoon);
        ReadOrder(Written(Sample, "d"));
    }

    /// <summary>The culture's word for the morning, empty where it has none.</summary>
    public string Morning { get; }

    /// <summary>The culture's word for the afternoon, empty where it has none.</summary>
    public string Afternoon { get; }

    /// <summary>Whether the culture's own clock writes the morning or the afternoon, as the United States' does.</summary>
    public bool WritesAfternoon { get; }

    /// <summary>Whether the word stands before the hour, as Korean, Chinese and Japanese write it.</summary>
    public bool AfternoonFirst { get; }

    /// <summary>The order of a short date's numbers, a letter each (<c>mdy</c>), empty where they are not the Gregorian
    /// calendar's.</summary>
    public string Order { get; private set; } = "";

    /// <summary>Whether a short date begins with its year.</summary>
    public bool IsYearFirst => Order.StartsWith("y", StringComparison.Ordinal);

    /// <summary>Whether a short date writes its month before its day.</summary>
    public bool IsMonthFirst => Order.IndexOf('m') < Order.IndexOf('d');

    /// <summary>What a short date ends with after its last number, as Hungary's ends with a point.</summary>
    public string Tail { get; private set; } = "";

    /// <summary>The names of the culture the app runs in now: <paramref name="held"/> while it is still theirs.</summary>
    public static SheetCalendarNames Of(SheetCalendarNames? held)
    {
        // Two cultures that write one date alike may name the morning or a month each in its own way.
        var key = Written(Sample, "dddd ddd MMMM MMM tt") + "|" + Written(Early, "g") + "|" + Written(Early, "tt");
        return held is not null && held._key == key ? held : new SheetCalendarNames(key);
    }

    /// <summary>The month <paramref name="word"/> names, 1 to 12, in any case: by its whole name, by its short one, or by
    /// the first letters of its name, three of them or more, where no other month begins so. 0 when it names none.</summary>
    public int Month(string word)
    {
        word = word.ToLower();
        for (var i = 0; i < 12; i++)
            if (word == _months[i] || word == _shortMonths[i] || word + "." == _shortMonths[i]) return i + 1;
        if (word.Length < 3) return 0;
        var found = 0;
        for (var i = 0; i < 12; i++)
        {
            if (!_months[i].StartsWith(word, StringComparison.Ordinal)) continue;
            if (found != 0) return 0;
            found = i + 1;
        }
        return found;
    }

    /// <summary>Whether the culture writes the short name of <paramref name="month"/> with a point after it.</summary>
    public bool EndsWithAPoint(int month) => _shortMonths[month - 1].EndsWith('.');

    /// <summary>Whether one number after a month's name is its day, in the culture the app runs in now, by the rule .NET
    /// takes it by: it is a year only where the culture writes a day before its month (<c>31 de outubro</c>) and a month
    /// before its year (<c>outubro de 2023</c>). The order of a short date's numbers says neither: Welsh writes
    /// <c>31/10/2023</c> and <c>Hydref 31</c>.</summary>
    public static bool TakesADayAfterAName() => WritesTheMonthBefore("m", "31") || !WritesTheMonthBefore("y", "23");

    /// <summary>Whether <paramref name="text"/> is what the culture itself writes of a month and its year, whatever its order
    /// and its marks: the year comes first in Malayalam, and Georgian puts a comma between them.</summary>
    public static bool IsAMonthAndItsYear(string text, int year, int month) =>
        year >= 1900 && Same(text, Written(new DateTime(year, month, 1), "y"));

    /// <summary>Whether the culture writes the month before <paramref name="number"/> in <paramref name="format"/>. The
    /// month stands where two dates that differ in nothing else begin to differ.</summary>
    private static bool WritesTheMonthBefore(string format, string number)
    {
        var written = Written(Sample, format);
        var other = Written(OtherMonth, format);
        var at = 0;
        while (at < written.Length && at < other.Length && written[at] == other[at]) at++;
        return at < written.IndexOf(number, StringComparison.Ordinal);
    }

    /// <summary>Whether <paramref name="word"/> is one that is never in a date a cell reads: the name of a day of the week, a
    /// word .NET alone reads there, or the morning's or the afternoon's, which only stands beside an hour.</summary>
    /// <remarks>Chinese, Japanese and Korean write a character after each of a date's numbers, and two of them name a day of
    /// the week as well: 月, the month and Monday, and 日, the day and Sunday. A name of one character is so no refusal,
    /// and a character the culture's own long date does not hold is no date's, though .NET reads each of them
    /// everywhere.</remarks>
    public bool IsNoDates(string word)
    {
        if (IsEastAsian(word) && _longDate.IndexOf(word, StringComparison.Ordinal) < 0) return true;
        var lower = word.ToLower();
        foreach (var day in _days)
            if (day.Length > 1 && lower == day) return true;
        foreach (var beside in BesideADate)
            if (Same(word, beside)) return true;
        return Same(word, "AM") || Same(word, "PM") || Same(word, Morning) || Same(word, Afternoon);
    }

    /// <summary>What the culture writes of a date, as a person types it.</summary>
    private static string Written(DateTime date, string format) =>
        SheetDateParts.Plain(date.ToString(format, CultureInfo.CurrentCulture));

    /// <summary>Whether a word is written in Chinese, Japanese or Korean.</summary>
    public static bool IsEastAsian(string word) => word.Length > 0 && word[0] >= '\u3040' && word[0] <= '\uD7A3';

    private void ReadOrder(string written)
    {
        var order = "";
        var at = 0;
        while (at < written.Length)
        {
            if (!SheetClock.IsDigit(written[at]))
            {
                at++;
                continue;
            }
            var digits = SheetClock.Digits(written, at);
            at += digits.Length;
            Tail = written.Substring(at).Trim();
            if (digits == "31") order += "d";
            else if (digits == "10") order += "m";
            else if (digits == "2023" || digits == "23") order += "y";
        }
        if (order.Length == 3) Order = order;
    }

    private static string FirstWord(string text)
    {
        var end = 0;
        while (end < text.Length && SheetDateParts.IsOfAWord(text[end])) end++;
        return text.Substring(0, end);
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
