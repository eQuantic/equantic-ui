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

    /// <summary>The words that say a zone, which .NET reads after a date and a cell does not.</summary>
    private static readonly string[] Zones = ["Z", "GMT", "UTC"];

    private readonly string _key;
    private readonly List<string> _months = new();
    private readonly List<string> _shortMonths = new();
    private readonly List<string> _days = new();

    private SheetCalendarNames(string key)
    {
        _key = key;
        for (var month = 1; month <= 12; month++)
        {
            var first = new DateTime(2023, month, 1);
            _months.Add(first.ToString("MMMM", CultureInfo.CurrentCulture));
            _shortMonths.Add(first.ToString("MMM", CultureInfo.CurrentCulture));
        }
        for (var day = 1; day <= 7; day++)
        {
            var date = new DateTime(2023, 10, day);
            _days.Add(FirstWord(date.ToString("dddd", CultureInfo.CurrentCulture)));
            _days.Add(FirstWord(date.ToString("ddd", CultureInfo.CurrentCulture)));
        }
        Morning = new DateTime(2023, 1, 1, 1, 0, 0).ToString("tt", CultureInfo.CurrentCulture);
        Afternoon = Sample.ToString("tt", CultureInfo.CurrentCulture);
        var clock = Sample.ToString("t", CultureInfo.CurrentCulture);
        WritesAfternoon = Afternoon.Length > 0 && clock.IndexOf(Afternoon, StringComparison.Ordinal) >= 0;
        AfternoonFirst = WritesAfternoon && clock.StartsWith(Afternoon, StringComparison.Ordinal);
        ReadOrder(Sample.ToString("d", CultureInfo.CurrentCulture));
    }

    /// <summary>The culture's word for the morning, empty where it has none.</summary>
    public string Morning { get; }

    /// <summary>The culture's word for the afternoon, empty where it has none.</summary>
    public string Afternoon { get; }

    /// <summary>Whether the culture's own clock writes the morning or the afternoon, as the United States' does.</summary>
    public bool WritesAfternoon { get; }

    /// <summary>Whether it writes it before the hour, as Korea's does.</summary>
    public bool AfternoonFirst { get; }

    /// <summary>The order of a short date's numbers, a letter each (<c>mdy</c>), empty where they are not the Gregorian
    /// calendar's.</summary>
    public string Order { get; private set; } = "";

    /// <summary>Whether a short date begins with its year.</summary>
    public bool IsYearFirst => Order.StartsWith("y", StringComparison.Ordinal);

    /// <summary>What a short date ends with after its last number, as Hungary's ends with a point.</summary>
    public string Tail { get; private set; } = "";

    /// <summary>The names of the culture the app runs in now: <paramref name="held"/> while it is still theirs.</summary>
    public static SheetCalendarNames Of(SheetCalendarNames? held)
    {
        var key = Sample.ToString("F", CultureInfo.CurrentCulture) + "|" + Sample.ToString("d", CultureInfo.CurrentCulture);
        return held is not null && held._key == key ? held : new SheetCalendarNames(key);
    }

    /// <summary>The month <paramref name="word"/> names, 1 to 12, in any case: by its whole name, by its short one, or by
    /// the first letters of its name, three of them or more, where no other month begins so. 0 when it names none.</summary>
    public int Month(string word)
    {
        for (var i = 0; i < 12; i++)
            if (Same(word, _months[i]) || Same(word, _shortMonths[i]) || Same(word + ".", _shortMonths[i])) return i + 1;
        if (word.Length < 3) return 0;
        var found = 0;
        for (var i = 0; i < 12; i++)
        {
            if (!_months[i].StartsWith(word, StringComparison.OrdinalIgnoreCase)) continue;
            if (found != 0) return 0;
            found = i + 1;
        }
        return found;
    }

    /// <summary>Whether the culture writes the short name of <paramref name="month"/> with a point after it.</summary>
    public bool EndsWithAPoint(int month) => _shortMonths[month - 1].EndsWith('.');

    /// <summary>Whether <paramref name="word"/> is one that is never in a date a cell reads: the name of a day of the week, a
    /// zone, or the morning's or the afternoon's word, which only follows an hour and a space.</summary>
    public bool IsNoDates(string word)
    {
        foreach (var day in _days)
            if (Same(word, day)) return true;
        foreach (var zone in Zones)
            if (Same(word, zone)) return true;
        return Same(word, "AM") || Same(word, "PM") || Same(word, Morning) || Same(word, Afternoon);
    }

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
        while (end < text.Length && char.IsLetter(text[end])) end++;
        return text.Substring(0, end);
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
