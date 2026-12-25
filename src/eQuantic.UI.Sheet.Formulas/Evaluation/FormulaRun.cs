namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A value a list holds and how many places hold it (#2212), so a function that adds or counts reads the empty
/// rest of a whole column once.</summary>
internal readonly record struct FormulaRun(SheetValue Value, double Times);
