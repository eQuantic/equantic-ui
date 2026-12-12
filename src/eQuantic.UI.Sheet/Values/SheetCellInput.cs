namespace eQuantic.UI.Sheet;

/// <summary>A cell and the input it is to hold: what a calculator answers when a structure change, a fill or a move
/// rewrites the text of a formula it computes (#989).</summary>
public readonly record struct SheetCellInput(CellRef Cell, string Input);
