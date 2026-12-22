namespace eQuantic.UI.Sheet;

/// <summary>One cell's address, input and value, captured for undo: the value as it was read, so an undo puts back
/// what the cell meant then, whatever culture reads the sheet now.</summary>
public readonly record struct SheetCellSnapshot(CellRef Cell, string Input, SheetValue Value);
