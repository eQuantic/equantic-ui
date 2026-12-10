namespace eQuantic.UI.Sheet;

/// <summary>
/// What a cell's input means (#987): a number, a text, a boolean, a date or an error, read once when the input is
/// written and kept, as Excel keeps it, so a sheet holds the same values whatever culture reads it later. A date's
/// <see cref="Number"/> is Excel's serial, the days since 30 December 1899, with the time of day as its fraction; a
/// boolean's is 1 or 0.
/// </summary>
public readonly record struct SheetValue
{
    private SheetValue(SheetValueKind kind, double number, string text, SheetError error)
    {
        Kind = kind;
        Number = number;
        _text = text;
        Error = error;
    }

    /// <summary>The day a serial counts from, Excel's and OLE Automation's day zero.</summary>
    public static readonly DateTime Epoch = new(1899, 12, 30);

    public SheetValueKind Kind { get; }

    /// <summary>A number's value, a date's serial, a boolean's 1 or 0; 0 for the other kinds.</summary>
    public double Number { get; }

    private readonly string? _text;

    /// <summary>A text's characters; empty for the other kinds, and for a value never built.</summary>
    public string Text => _text ?? "";

    /// <summary>An error's code; <see cref="SheetError.None"/> for the other kinds.</summary>
    public SheetError Error { get; }

    public static SheetValue Empty => new(SheetValueKind.Empty, 0, "", SheetError.None);

    public static SheetValue FromNumber(double number) => new(SheetValueKind.Number, number, "", SheetError.None);

    public static SheetValue FromText(string text) => new(SheetValueKind.Text, 0, text, SheetError.None);

    public static SheetValue FromBoolean(bool value) => new(SheetValueKind.Boolean, value ? 1 : 0, "", SheetError.None);

    /// <summary>A date and its time of day, as their serial.</summary>
    public static SheetValue FromDate(DateTime date) =>
        new(SheetValueKind.Date, (date - Epoch).TotalDays, "", SheetError.None);

    /// <summary>A date's serial as it is, a time of day alone being its fraction of a day.</summary>
    public static SheetValue FromSerial(double serial) => new(SheetValueKind.Date, serial, "", SheetError.None);

    public static SheetValue FromError(SheetError error) => new(SheetValueKind.Error, 0, "", error);

    /// <summary>Whether a sum counts it: a number or a date.</summary>
    public bool IsNumeric => Kind == SheetValueKind.Number || Kind == SheetValueKind.Date;

    /// <summary>A boolean's truth; false for every other kind.</summary>
    public bool IsTrue => Kind == SheetValueKind.Boolean && Number != 0;

    /// <summary>A date's day and time, from its serial, to the millisecond, as Excel keeps a time: a serial a step of a
    /// fraction of a day left a tick short of 15:30 is 15:30.</summary>
    public DateTime Date => Epoch.AddMilliseconds(Math.Round(Number * 86_400_000));

    /// <summary>The code Excel writes for <paramref name="error"/>, in every culture.</summary>
    public static string CodeOf(SheetError error) => error switch
    {
        SheetError.Null => "#NULL!",
        SheetError.DivideByZero => "#DIV/0!",
        SheetError.Value => "#VALUE!",
        SheetError.Reference => "#REF!",
        SheetError.Name => "#NAME?",
        SheetError.Number => "#NUM!",
        SheetError.NotAvailable => "#N/A",
        _ => "",
    };

    /// <summary>The error <paramref name="text"/> is the code of, in any case; <see cref="SheetError.None"/> when it
    /// is none.</summary>
    public static SheetError ErrorOf(string text)
    {
        if (text.Length < 4 || text[0] != '#') return SheetError.None;
        var code = text.ToUpperInvariant();
        foreach (var error in Errors)
            if (CodeOf(error) == code) return error;
        return SheetError.None;
    }

    private static readonly SheetError[] Errors =
    [
        SheetError.Null, SheetError.DivideByZero, SheetError.Value, SheetError.Reference, SheetError.Name,
        SheetError.Number, SheetError.NotAvailable,
    ];
}
