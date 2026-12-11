namespace eQuantic.UI.Sheet.Formulas;

/// <summary>What a piece of a formula's text is (#989). A top-level enum read through a <c>switch</c>, never an
/// array of it or a cast from a number: the browser's twin of those is a string (#2203).</summary>
internal enum FormulaTokenKind
{
    /// <summary>A number, <c>1.5</c>, <c>.5</c>, <c>1E3</c>.</summary>
    Number,
    /// <summary>A text between double quotes, <c>""</c> inside it being one quote.</summary>
    Text,
    /// <summary>A word that is no cell: a function's name, a boolean, a name the sheet does not define, a whole column.</summary>
    Name,
    /// <summary>A cell, <c>A1</c>, <c>$A$1</c>, <c>A$1</c>, <c>$A1</c>.</summary>
    Cell,
    /// <summary>One of Excel's seven error codes.</summary>
    Error,
    /// <summary>An operator, which <see cref="FormulaOperator"/> says.</summary>
    Operator,
    /// <summary><c>%</c>, which follows its operand.</summary>
    Percent,
    /// <summary><c>:</c>, between the two ends of a range.</summary>
    Colon,
    /// <summary><c>(</c></summary>
    Open,
    /// <summary><c>)</c></summary>
    Close,
    /// <summary>What separates a call's arguments: the list separator.</summary>
    Separator,
    /// <summary>The end of the text.</summary>
    End,
}
