namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A parameter of a function (#989): its name, whether it may be left out, whether it repeats, taking every
/// argument from its place to the end, as <c>number2</c> of <c>SUM</c> does, and how the function reads it (#2212).
/// Parameters that repeat one after another at the end repeat together, in turn, as the pairs of <c>SUMIFS</c> do.</summary>
public sealed record FormulaParameter(string Name, bool Optional = false, bool Repeating = false,
    FormulaReading Reading = FormulaReading.Value);
