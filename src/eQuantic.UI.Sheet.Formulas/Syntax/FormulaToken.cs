using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A piece of a formula's text: its kind, where it stands, the white space before it and what it reads as.</summary>
internal sealed class FormulaToken
{
    public FormulaToken(FormulaTokenKind kind, int start, int length, string gap)
    {
        Kind = kind;
        Start = start;
        Length = length;
        Gap = gap;
    }

    public FormulaTokenKind Kind { get; }

    /// <summary>Where the token starts in the formula's text, the leading <c>=</c> counted.</summary>
    public int Start { get; }

    public int Length { get; }

    /// <summary>The white space between the token before it and this one, as it was typed.</summary>
    public string Gap { get; }

    /// <summary>A text's characters, the quotes taken off; a name's or a number's as typed.</summary>
    public string Text { get; init; } = "";

    public FormulaOperator Operator { get; init; }

    public double Number { get; init; }

    public SheetError Error { get; init; }

    /// <summary>A cell token's cell.</summary>
    public FormulaCell? Cell { get; init; }
}
