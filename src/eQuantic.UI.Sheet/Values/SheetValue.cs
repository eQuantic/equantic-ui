namespace eQuantic.UI.Sheet;

/// <summary>
/// What a cell's input means (#987): a number, a text, a boolean, a date or an error, read once when the input is
/// written and kept, as Excel keeps it, so a sheet holds the same values whatever culture reads it later. A date's
/// <see cref="Number"/> is Excel's serial, 1 for 1 January 1900 and the days since 30 December 1899 from 1 March 1900,
/// with the time of day as its fraction; a boolean's is 1 or 0.
/// </summary>
public readonly record struct SheetValue
{
    private SheetValue(SheetValueKind kind, double number, string text, SheetError error)
    {
        Kind = kind;
        Number = number;
        Text = text;
        Error = error;
    }

    /// <summary>The day a serial counts from, from 1 March 1900 on, Excel's and OLE Automation's day zero.</summary>
    public static readonly DateTime Epoch = new(1899, 12, 30);

    /// <summary>The first day whose serial is the days since <see cref="Epoch"/>. Excel's calendar holds a 29 February
    /// 1900, serial 60, which no calendar had, so the serial of every day before this one is one less: 1 is 1 January
    /// 1900 and 59 is 28 February.</summary>
    private static readonly DateTime March1900 = new(1900, 3, 1);

    public SheetValueKind Kind { get; }

    /// <summary>A number's value, a date's serial, a boolean's 1 or 0; 0 for the other kinds.</summary>
    public double Number { get; }

    /// <summary>A text's characters; empty for the other kinds, and for a value never built. No characters are kept as
    /// none, so <c>default</c> is <see cref="Empty"/>, to equality as to every member. The setter is the way a value the
    /// server loaded gets its text back in the browser, which writes what the wire carries by the names a value shows: kept
    /// in a field of its own, the text arrived and nothing took it (#3001).</summary>
    public string Text
    {
        get => field ?? "";
        private init => field = string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>An error's code; <see cref="SheetError.None"/> for the other kinds.</summary>
    public SheetError Error { get; }

    public static SheetValue Empty => new(SheetValueKind.Empty, 0, "", SheetError.None);

    public static SheetValue FromNumber(double number) => new(SheetValueKind.Number, number, "", SheetError.None);

    public static SheetValue FromText(string text) => new(SheetValueKind.Text, 0, text, SheetError.None);

    public static SheetValue FromBoolean(bool value) => new(SheetValueKind.Boolean, value ? 1 : 0, "", SheetError.None);

    /// <summary>A date and its time of day, as their serial, Excel's.</summary>
    public static SheetValue FromDate(DateTime date)
    {
        var days = (date - Epoch).TotalDays;
        return new(SheetValueKind.Date, date < March1900 ? days - 1 : days, "", SheetError.None);
    }

    /// <summary>A date's serial as it is, a time of day alone being its fraction of a day.</summary>
    public static SheetValue FromSerial(double serial) => new(SheetValueKind.Date, serial, "", SheetError.None);

    public static SheetValue FromError(SheetError error) => new(SheetValueKind.Error, 0, "", error);

    /// <summary>Whether a sum counts it: a number or a date.</summary>
    public bool IsNumeric => Kind == SheetValueKind.Number || Kind == SheetValueKind.Date;

    /// <summary>A boolean's truth; false for every other kind.</summary>
    public bool IsTrue => Kind == SheetValueKind.Boolean && Number != 0;

    /// <summary>A date's day and time, from its serial, to the millisecond, as Excel keeps a time: a serial a step of a
    /// fraction of a day left a tick short of 15:30 is 15:30. Serial 60, Excel's 29 February 1900, is no day of .NET's
    /// and answers 28 February. A serial arithmetic took out of the calendar (<c>=DATE(9999,12,31)+1</c>) answers the
    /// nearest moment in it, and a cell shows it as <c>####</c>.</summary>
    public DateTime Date
    {
        get
        {
            var moment = Math.Round((Number < 60 ? Number + 1 : Number) * DayMilliseconds);
            return Epoch.AddMilliseconds(Math.Min(Math.Max(moment, DayMilliseconds), AfterCalendar * DayMilliseconds - 1));
        }
    }

    /// <summary>Whether the serial is in Excel's calendar, from 0 to the end of 31 December 9999.</summary>
    internal bool IsInCalendar => Number >= 0 && Number < AfterCalendar;

    private const double DayMilliseconds = 86_400_000;

    /// <summary>The serial of 1 January 10000, the first past the calendar.</summary>
    private const double AfterCalendar = 2_958_466;

    /// <summary>The code Excel writes for <paramref name="error"/>, in every culture.</summary>
    public static string CodeOf(SheetError error) =>
        error > SheetError.None && (int)error <= Codes.Length ? Codes[(int)error - 1] : "";

    /// <summary>The error <paramref name="text"/> is the code of, in any case; <see cref="SheetError.None"/> when it
    /// is none.</summary>
    public static SheetError ErrorOf(string text)
    {
        if (text.Length < 4 || text[0] != '#') return SheetError.None;
        var code = text.ToUpperInvariant();
        for (var i = 0; i < Codes.Length; i++)
            if (Codes[i] == code) return ErrorAt(i);
        return SheetError.None;
    }

    /// <summary>The error whose code stands at <paramref name="index"/> of <see cref="Codes"/>. A switch rather than a
    /// cast from the number: the twin types a cast to an enum as a string (#2203).</summary>
    private static SheetError ErrorAt(int index) => index switch
    {
        0 => SheetError.Null,
        1 => SheetError.DivideByZero,
        2 => SheetError.Value,
        3 => SheetError.Reference,
        4 => SheetError.Name,
        5 => SheetError.Number,
        6 => SheetError.NotAvailable,
        _ => SheetError.None,
    };

    /// <summary>The seven codes, in the order of <see cref="SheetError"/> after <see cref="SheetError.None"/>.</summary>
    private static readonly string[] Codes = ["#NULL!", "#DIV/0!", "#VALUE!", "#REF!", "#NAME?", "#NUM!", "#N/A"];
}
