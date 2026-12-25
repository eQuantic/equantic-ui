namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// How a function reads an argument (#2212), which its parameter says (<see cref="FormulaParameter.Reading"/>).
/// </summary>
public enum FormulaReading
{
    /// <summary>One value: a range is the cell on the formula's own row or column, as <c>LEN</c> and a criteria read it.
    /// Where many values are read around the call, the function is computed for each place of the argument.</summary>
    Value,

    /// <summary>As many as it holds: a range, or an operator or a function over ranges computed place by place, as
    /// <c>SUM</c> and <c>SUMPRODUCT</c> read theirs.</summary>
    Values,

    /// <summary>Where the cells are and never what they hold, as <c>ROW</c>, <c>ROWS</c> and <c>OFFSET</c>'s first argument
    /// read it: the formula does not follow their values.</summary>
    Reference,
}
