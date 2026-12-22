namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A moment of Excel's calendar (#2212), read from a serial: serial 1 is 1 January 1900, serial 0 the 0th of January
/// 1900, and serial 60 a 29 February 1900 that no calendar had. Every other day is <see cref="DateOnly"/>'s. The functions
/// that name a part of a moment (<c>DAY</c>, <c>WEEKDAY</c>, <c>HOUR</c>…) read it to the nearest second
/// (<see cref="TryRead"/>), so half a second before midnight is the next day; those that count from a day
/// (<c>EDATE</c>, <c>WEEKNUM</c>, <c>DATEDIF</c>…) read the day it is in (<see cref="TryDay"/>).
/// </summary>
internal sealed class FormulaCalendar
{
    /// <summary>31 December 9999, the last day Excel holds.</summary>
    public const int LastSerial = 2958465;

    private const double MillisecondsInADay = 86_400_000;

    private static readonly int EpochDay = new DateOnly(1899, 12, 30).DayNumber;

    private const double HalfASecond = 0.5 / 86_400;

    private FormulaCalendar(int serial)
    {
        Serial = serial;
        if (serial == 0)
        {
            Year = 1900;
            Month = 1;
            Day = 0;
        }
        else if (serial == 60)
        {
            Year = 1900;
            Month = 2;
            Day = 29;
        }
        else
        {
            // Before the day Excel invented, a serial is one short of the days since the epoch.
            var date = DateOnly.FromDayNumber(EpochDay + (serial < 60 ? serial + 1 : serial));
            Year = date.Year;
            Month = date.Month;
            Day = date.Day;
        }
    }

    /// <summary>The day's serial, the time of day left out.</summary>
    public int Serial { get; }

    public int Year { get; }

    public int Month { get; }

    public int Day { get; }

    public int Hour { get; private set; }

    public int Minute { get; private set; }

    public int Second { get; private set; }

    /// <summary>The day of the week as Excel counts it, 1 for Sunday to 7 for Saturday: serial 1 is a Sunday.</summary>
    public int Weekday => (Serial + 6) % 7 + 1;

    /// <summary>The days since the Monday before, 0 to 6.</summary>
    public int SinceMonday => (Serial + 5) % 7;

    public static bool IsWeekendDay(int serial) => (serial + 6) % 7 is 0 or 6;

    /// <summary>The moment <paramref name="serial"/> is, to the nearest second, half of one going up. False for one below 0
    /// or past 31 December 9999, which Excel answers <c>#NUM!</c> to.</summary>
    public static bool TryRead(double serial, out FormulaCalendar moment)
    {
        moment = new FormulaCalendar(0);
        if (!(serial >= 0 && serial < LastSerial + 1)) return false;
        var day = Math.Floor(serial);
        // Each part is taken off in turn, as Excel takes it: a division by the seconds of a day rounds elsewhere.
        var rest = serial - day + HalfASecond;
        if (rest >= 1)
        {
            day++;
            rest--;
        }
        if (day > LastSerial) return false;
        moment = new FormulaCalendar((int)day);
        rest *= 24;
        moment.Hour = (int)Math.Floor(rest);
        rest = (rest - moment.Hour) * 60;
        moment.Minute = (int)Math.Floor(rest);
        rest = (rest - moment.Minute) * 60;
        moment.Second = (int)Math.Floor(rest);
        return true;
    }

    /// <summary>The day <paramref name="serial"/> is in, its time of day left out, to the millisecond a cell keeps
    /// (<see cref="SheetValue.Date"/>). False outside the calendar, as <see cref="TryRead"/> is.</summary>
    public static bool TryDay(double serial, out FormulaCalendar day)
    {
        day = new FormulaCalendar(0);
        if (!(serial >= 0 && serial < LastSerial + 1)) return false;
        var whole = Math.Floor(Math.Round(serial * MillisecondsInADay) / MillisecondsInADay);
        if (whole > LastSerial) return false;
        day = new FormulaCalendar((int)whole);
        return true;
    }

    /// <summary>The serial of a year, a month and a day, a month past 12 or a day past the month's last rolling over into
    /// the next, and 0 or less into the one before, as Excel's <c>DATE</c> does; false where it falls outside the
    /// calendar.</summary>
    public static bool TrySerial(double year, double month, double day, out int serial)
    {
        serial = 0;
        var months = year * 12 + month - 1;
        var whole = Math.Floor(months / 12);
        if (!(whole >= 1 && whole <= 9999)) return false;
        var y = (int)whole;
        var m = (int)(months - whole * 12) + 1;
        var first = new DateOnly(y, m, 1).DayNumber - EpochDay;
        if (y < 1900 || (y == 1900 && m <= 2)) first--;
        var days = first + day - 1;
        if (!(days >= 0 && days <= LastSerial)) return false;
        serial = (int)days;
        return true;
    }

    /// <summary>The day a week starts on for <paramref name="returnType"/> of <c>WEEKDAY</c> and <c>WEEKNUM</c>, as the
    /// days after Monday, or -1 for a type that names none: 1 and 17 are Sunday, 2 and 11 Monday, 12 to 16 Tuesday to
    /// Saturday.</summary>
    public static int FirstDayOf(double returnType)
    {
        if (returnType == 1 || returnType == 17) return 6;
        if (returnType == 2 || returnType == 11) return 0;
        return returnType >= 12 && returnType <= 16 ? (int)returnType - 11 : -1;
    }

    /// <summary>The serial of the day <paramref name="months"/> months after this one, or before where negative: on the
    /// same day of the month or the last of one that holds fewer, and on its last where <paramref name="monthEnd"/>. False
    /// before 1900 or past 9999. February 1900 has 28 days here, where every other function of Excel gives it a 29th.</summary>
    public bool TryMonthsAfter(double months, bool monthEnd, out int serial)
    {
        serial = 0;
        var total = Year * 12 + Month - 1 + months;
        var year = Math.Floor(total / 12);
        if (!(year >= 1900 && year <= 9999)) return false;
        var month = (int)(total - year * 12) + 1;
        var last = DateTime.DaysInMonth((int)year, month);
        return TrySerial(year, month, monthEnd ? last : Math.Min(Day, last), out serial);
    }
}
