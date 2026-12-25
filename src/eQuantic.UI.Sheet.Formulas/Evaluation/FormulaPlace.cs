using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A value along a row or a column a lookup searches (#989): the first place of it that holds the value and the
/// last, which differ only for the last line an array holds, standing for every line after it.</summary>
internal readonly record struct FormulaPlace(int At, int Until, SheetValue Value);
