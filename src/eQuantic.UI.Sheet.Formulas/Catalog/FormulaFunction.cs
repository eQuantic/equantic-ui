using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A function a formula may call (#989): its name, its parameters and what computes it from its arguments. A record of
/// a delegate, so an app's own function is one expression in C# that crosses to the browser as it is, the built-ins being
/// a table of the same records. <see cref="Evaluate"/> reads its arguments through <see cref="FormulaArguments"/>, which
/// answers the first error an argument holds as the function's result. A function that is <see cref="Volatile"/> (<c>NOW</c>,
/// <c>RAND</c>) answers something else each time it is asked, so every cell that calls it is calculated in every step.
/// </summary>
public sealed record FormulaFunction(string Name, IReadOnlyList<FormulaParameter> Parameters,
    Func<FormulaArguments, SheetValue> Evaluate, bool Volatile = false);
