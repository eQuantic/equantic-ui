namespace eQuantic.UI.Sheet;

/// <summary>
/// Why a calculator refuses an entry typed into a cell (#989): a formula that cannot be read is not committed, and
/// the entry stays open, marked invalid, until it is corrected or cancelled. The component says it in the page's
/// words; <see cref="None"/> is an entry that reads.
/// </summary>
public enum SheetEntryProblem
{
    None,
    /// <summary>Something is missing or out of place: an operand where an operator belongs, or the other way round.</summary>
    Misplaced,
    /// <summary>The parentheses do not match.</summary>
    Parentheses,
    /// <summary>A text is never closed.</summary>
    Text,
    /// <summary>The formula is longer or nested deeper than Excel allows.</summary>
    Size,
}
