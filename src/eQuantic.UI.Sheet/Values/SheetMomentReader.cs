using System.Globalization;

namespace eQuantic.UI.Sheet;

/// <summary>
/// Reads the date, the time of day or both that a text is written as, in the culture the app runs in and in the shapes
/// Excel reads (#2212). A date is two or three numbers with a mark between each two, in the culture's order or from the
/// year down, or a day, a month's name and a year: <c>31 Jan 2024</c>, or <c>Jan 31, 2024</c> with its comma and its
/// space. A year of two digits is of this century below 30 and of the last from there on, two numbers that are no day of
/// this year are a month and a year (<c>1/32</c>), and 29 February 1900 is the day Excel's calendar has and no other
/// does. A time of day (<see cref="SheetClock"/>) stands before the date or after it, a space between them, and is written
/// with a colon or with the mark of the culture's own clock (<c>13.30</c> in Finnish).
/// </summary>
/// <remarks>
/// .NET takes more than Excel does, <c>January 31 2024</c>, <c>Wednesday, January 31, 2024</c> and <c>1:30PM</c> among
/// them, and less, <c>25:00</c> and <c>Sept 5, 2024</c>, so what is written as one of the shapes above is read here. What
/// is not, a date with the words of a language in it (<c>31 de janeiro de 2024</c>) or of another calendar, is .NET's to
/// read.
/// </remarks>
internal sealed class SheetMomentReader
{
    /// <summary>The first year of two digits that is of the last century.</summary>
    private const int LastCenturyFrom = 30;

    /// <summary>What Excel numbers its 29 February 1900.</summary>
    private const double LeapDayOf1900 = 60;

    /// <summary>The names of the culture the last text was read in.</summary>
    private SheetCalendarNames? _held;

    /// <summary>Whether <paramref name="text"/>, which holds a digit and no space at either end, is a date, a time or both,
    /// and its serial.</summary>
    public bool TryRead(string text, out double serial)
    {
        serial = 0;
        text = SheetDateParts.Plain(text).Trim();
        var names = SheetCalendarNames.Of(_held);
        _held = names;
        if (SheetClock.In(text, names) is not { } clock) return TryCulturesClock(text, names, out serial) || TryDay(text, names, out serial);
        if (!clock.IsRead) return false;
        var before = text.Substring(0, clock.Start);
        var after = text.Substring(clock.End);
        serial = clock.Days;
        if (before.Length == 0 && after.Length == 0) return true;
        if (before.Length > 0 && after.Length > 0) return false;
        if (before.Length > 0 && !char.IsWhiteSpace(before[before.Length - 1])) return false;
        if (after.Length > 0 && !char.IsWhiteSpace(after[0])) return false;
        if (!TryDay((before + after).Trim(), names, out var day)) return false;
        serial = day + clock.Days;
        return true;
    }

    /// <summary>A time written with the mark of the culture's own clock where that is no colon, alone or at either end of a
    /// date. The mark is often the date's too (<c>31.1.2024 13.30</c>), so what is a time is .NET's to say.</summary>
    private static bool TryCulturesClock(string text, SheetCalendarNames names, out double serial)
    {
        serial = 0;
        var mark = DateTimeFormatInfo.CurrentInfo.TimeSeparator;
        if (mark == ":" || text.IndexOf(mark, StringComparison.Ordinal) < 0) return false;
        if (TryTime(text, mark, out serial)) return true;
        for (var at = text.Length - 1; at > 0; at--)
        {
            if (!char.IsWhiteSpace(text[at])) continue;
            var before = text.Substring(0, at).TrimEnd();
            var after = text.Substring(at + 1);
            if ((TryTime(after, mark, out var time) && TryDay(before, names, out var day))
                || (TryTime(before, mark, out time) && TryDay(after, names, out day)))
            {
                serial = day + time;
                return true;
            }
        }
        return false;
    }

    /// <summary>The time a text is, in the culture's own marks. .NET takes the words of a date for midnight
    /// (<c>31. januar</c> in Danish), so the mark has to stand between two numbers, and it passes over one more at the
    /// end.</summary>
    private static bool TryTime(string text, string mark, out double days)
    {
        days = 0;
        var at = text.IndexOf(mark, StringComparison.Ordinal);
        var next = at + mark.Length;
        if (at < 1 || next >= text.Length || !SheetClock.IsDigit(text[at - 1]) || !SheetClock.IsDigit(text[next])) return false;
        if (text.EndsWith(mark, StringComparison.Ordinal)) return false;
        if (!TimeOnly.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var time)) return false;
        days = time.ToTimeSpan().TotalDays;
        return true;
    }

    private static bool TryDay(string text, SheetCalendarNames names, out double serial)
    {
        serial = 0;
        var format = DateTimeFormatInfo.CurrentInfo;
        var parts = SheetDateParts.Of(text);
        if (parts.Words.Count == 0)
        {
            if (!parts.AreMarked(format.DateSeparator)) return false;
            if (names.Order.Length == 0 || parts.Numbers.Count > 3) return TryDotNet(text, out serial);
            return parts.Tail.Length == 0 || parts.Tail == names.Tail
                ? TryNumbers(parts.Numbers, names, text, out serial)
                : false;
        }
        var month = parts.Words.Count == 1 ? names.Month(parts.Words[0]) : 0;
        if (month > 0 && names.Order.Length > 0 && !names.IsYearFirst)
            return TryNamed(text, parts, month, names, format.DateSeparator, out serial);
        // .NET passes over a comma at the end, and reads one number and its character (1月) as a date.
        if (parts.Tail.EndsWith(',')) return false;
        foreach (var word in parts.Words)
            if (names.IsNoDates(word) || (parts.Numbers.Count < 2 && SheetCalendarNames.IsEastAsian(word))) return false;
        return TryDotNet(text, out serial);
    }

    /// <summary>Two or three numbers.</summary>
    private static bool TryNumbers(List<string> numbers, SheetCalendarNames names, string text, out double serial)
    {
        serial = 0;
        if (numbers.Count < 2) return false;
        var first = numbers[0];
        var last = numbers[numbers.Count - 1];
        if (numbers.Count == 3)
        {
            if (first.Length > 2) return TryDate(Year(first), Day(numbers[1]), Day(last), out serial);
            // A year written last where the culture writes it first says nothing of which of the others is the month.
            if (names.IsYearFirst && last.Length > 2) return TryDotNet(text, out serial);
            return TryDate(Year(numbers[names.Order.IndexOf('y')]), Day(numbers[names.Order.IndexOf('m')]),
                Day(numbers[names.Order.IndexOf('d')]), out serial);
        }
        if (first.Length > 2) return names.IsYearFirst && TryDate(Year(first), Day(last), 1, out serial);
        if (last.Length <= 2)
        {
            var month = names.IsMonthFirst ? first : last;
            if (TryDate(DateTime.Today.Year, Day(month), Day(names.IsMonthFirst ? last : first), out serial)) return true;
        }
        return TryDate(Year(last), Day(first), 1, out serial);
    }

    /// <summary>A month's name with a day, a year or both.</summary>
    private static bool TryNamed(string text, SheetDateParts parts, int month, SheetCalendarNames names, string separator, out double serial)
    {
        serial = 0;
        if (parts.Numbers.Count == 1 && SheetCalendarNames.IsAMonthAndItsYear(text, Year(parts.Numbers[0]), month))
            return TryDate(Year(parts.Numbers[0]), month, 1, out serial);
        var at = parts.WordAt;
        var after = parts.MarkAfter(at);
        // The point of a short name the culture itself writes with one.
        if (names.EndsWithAPoint(month) && after.StartsWith('.')) after = after.Substring(1);
        if (parts.HasLead || parts.Numbers.Count == 0 || parts.Numbers.Count > 2) return false;
        if (at == parts.Numbers.Count)
        {
            // A month's name comes last only after a day alone.
            return at == 1 && after.Length == 0 && Joins(parts.MarkAfter(0), separator)
                && TryDate(DateTime.Today.Year, month, Day(parts.Numbers[0]), out serial);
        }
        if ((parts.Tail.Length > 0 && parts.Tail != names.Tail) || !Joins(after, separator)) return false;
        if (at == 1)
            return Joins(parts.MarkAfter(0), separator) && TryDate(Year(parts.Numbers[1]), month, Day(parts.Numbers[0]), out serial);
        if (parts.Numbers.Count == 2)
        {
            var comma = parts.MarkAfter(1);
            return comma.Trim() == "," && char.IsWhiteSpace(comma[comma.Length - 1])
                && TryDate(Year(parts.Numbers[1]), month, Day(parts.Numbers[0]), out serial);
        }
        // The number after a month's name is its day or its year (jan/24 in Portuguese) by the culture's own patterns.
        if (SheetCalendarNames.TakesADayAfterAName() && TryDate(DateTime.Today.Year, month, Day(parts.Numbers[0]), out serial)) return true;
        return TryDate(Year(parts.Numbers[0]), month, 1, out serial);
    }

    /// <summary>Whether what stands between a number and a month's name may stand there: nothing, spaces, or one mark of a
    /// date.</summary>
    private static bool Joins(string between, string separator)
    {
        var mark = between.Trim();
        return mark.Length == 0 || SheetDateParts.IsMark(mark, separator);
    }

    /// <summary>A day or a month's number, -1 for one of more than two digits.</summary>
    private static int Day(string digits) => digits.Length > 2 ? -1 : SheetClock.Number(digits);

    /// <summary>The year a number is, -1 for one of three digits or of more than four.</summary>
    private static int Year(string digits)
    {
        if (digits.Length == 4) return SheetClock.Number(digits);
        if (digits.Length > 2) return -1;
        var year = SheetClock.Number(digits);
        return year < LastCenturyFrom ? 2000 + year : 1900 + year;
    }

    private static bool TryDate(int year, int month, int day, out double serial)
    {
        serial = 0;
        if (year < 1900 || month < 1 || month > 12 || day < 1) return false;
        if (year == 1900 && month == 2 && day == 29)
        {
            serial = LeapDayOf1900;
            return true;
        }
        if (day > DateTime.DaysInMonth(year, month)) return false;
        serial = SheetValue.FromDate(new DateTime(year, month, day)).Number;
        return true;
    }

    /// <summary>The date .NET reads, one before 1900 being none, as Excel holds no serial for it. What .NET finds an hour in
    /// is a time alone it lays over today (<c>13時30分</c>), since the clock beside a date was taken before.</summary>
    private static bool TryDotNet(string text, out double serial)
    {
        serial = 0;
        if (!DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date)
            || date.Year < 1900 || date.TimeOfDay != TimeSpan.Zero) return false;
        serial = SheetValue.FromDate(date).Number;
        return true;
    }
}
