namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A moment of Excel's calendar (#2212), read from a serial: serial 1 is 1 January 1900, serial 0 the 0th of January
/// 1900, and serial 60 a 29 February 1900 that no calendar had. Every other day is <see cref="DateOnly"/>'s, and the
/// time of day is the serial's fraction, rounded to the millisecond as a cell keeps it (<see cref="SheetValue.Date"/>).
/// </summary>
internal sealed class FormulaCalendar
{
    /// <summary>31 December 9999, the last day Excel holds.</summary>
    public const int LastSerial = 2958465;

    private const double MillisecondsInADay = 86_400_000;

    private static readonly int EpochDay = new DateOnly(1899, 12, 30).DayNumber;

    private readonly int _millisecond;

    private FormulaCalendar(int serial, int millisecond)
    {
        Serial = serial;
        _millisecond = millisecond;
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

    public int Hour => _millisecond / 3_600_000;

    public int Minute => _millisecond / 60_000 % 60;

    public int Second => _millisecond / 1000 % 60;

    /// <summary>The day of the week as Excel counts it, 1 for Sunday to 7 for Saturday: serial 1 is a Sunday.</summary>
    public int Weekday => (Serial + 6) % 7 + 1;

    /// <summary>The days since the Monday before, 0 to 6.</summary>
    public int SinceMonday => (Serial + 5) % 7;

    public static bool IsWeekendDay(int serial) => (serial + 6) % 7 is 0 or 6;

    /// <summary>The moment <paramref name="serial"/> is, false for one below 0 or past 31 December 9999, which Excel
    /// answers <c>#NUM!</c> to.</summary>
    public static bool TryRead(double serial, out FormulaCalendar moment)
    {
        moment = new FormulaCalendar(0, 0);
        if (!(serial >= 0 && serial < LastSerial + 1)) return false;
        var total = Math.Round(serial * MillisecondsInADay);
        var day = Math.Floor(total / MillisecondsInADay);
        if (day > LastSerial) return false;
        moment = new FormulaCalendar((int)day, (int)(total - day * MillisecondsInADay));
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
    public static int FirstDayOf(int returnType) => returnType switch
    {
        1 or 17 => 6,
        2 or 11 => 0,
        >= 12 and <= 16 => returnType - 11,
        _ => -1,
    };

    /// <summary>The serial of the day <paramref name="months"/> months after this one, or before where negative: on the
    /// same day of the month or the last of one that holds fewer, and on its last where <paramref name="monthEnd"/>. False
    /// before 1900 or past 9999.</summary>
    public bool TryMonthsAfter(double months, bool monthEnd, out int serial)
    {
        serial = 0;
        var total = Year * 12 + Month - 1 + months;
        var year = Math.Floor(total / 12);
        if (!(year >= 1900 && year <= 9999)) return false;
        var month = (int)(total - year * 12) + 1;
        var last = DaysInMonth((int)year, month);
        return TrySerial(year, month, monthEnd ? last : Math.Min(Day, last), out serial);
    }

    /// <summary>How many days the month holds, Excel's February 1900 holding 29.</summary>
    public static int DaysInMonth(int year, int month) =>
        year == 1900 && month == 2 ? 29 : DateTime.DaysInMonth(year, month);
}
