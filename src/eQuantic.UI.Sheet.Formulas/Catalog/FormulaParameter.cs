namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A parameter of a function (#989): its name, whether it may be left out, and whether it repeats, taking every
/// argument from its place to the end, as <c>number2</c> of <c>SUM</c> does.</summary>
public sealed record FormulaParameter(string Name, bool Optional = false, bool Repeating = false);
