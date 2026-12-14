namespace eQuantic.UI.Sheet;

/// <summary>What a calculator makes of an entry typed into a cell (#989): the input the cell stores, or the problem
/// that keeps the entry open, in which case <see cref="Input"/> is what was typed.</summary>
public readonly record struct SheetEntryReading(string Input, SheetEntryProblem Problem);
