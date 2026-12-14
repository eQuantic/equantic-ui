namespace eQuantic.UI.Sheet;

/// <summary>What a cell's value is (#987), as Excel types a cell: nothing, a number, a text, a boolean, a date or an
/// error. A date is a number to every sum, and a kind of its own to what a cell shows and to a fill.</summary>
public enum SheetValueKind
{
    Empty,
    Number,
    Text,
    Boolean,
    Date,
    Error,
}
