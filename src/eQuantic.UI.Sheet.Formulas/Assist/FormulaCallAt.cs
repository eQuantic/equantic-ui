namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The innermost call open around a place of a formula's text (#989): the name it calls, where that name starts
/// in the text, and the argument the place is on inside it, from 0.</summary>
internal sealed record FormulaCallAt(string Name, int Start, int Argument);
