namespace eQuantic.UI.Sheet;

/// <summary>Excel's seven errors (#987), which a cell holds when its input is one of their codes or a calculator
/// answers one. <see cref="None"/> is what a value that is not an error carries.</summary>
public enum SheetError
{
    None,
    /// <summary><c>#NULL!</c></summary>
    Null,
    /// <summary><c>#DIV/0!</c></summary>
    DivideByZero,
    /// <summary><c>#VALUE!</c></summary>
    Value,
    /// <summary><c>#REF!</c></summary>
    Reference,
    /// <summary><c>#NAME?</c></summary>
    Name,
    /// <summary><c>#NUM!</c></summary>
    Number,
    /// <summary><c>#N/A</c></summary>
    NotAvailable,
}
