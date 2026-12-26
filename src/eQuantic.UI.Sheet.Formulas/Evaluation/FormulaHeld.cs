using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A cell of a range that holds something (#989): its place in the range, counted from the top-left cell, and
/// its value.</summary>
internal readonly record struct FormulaHeld(int Row, int Col, SheetValue Value);
