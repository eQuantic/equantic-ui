using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A function a formula may call (#989): its name, its parameters and what computes it from its arguments. A record of
/// a delegate, so an app's own function is one expression in C# that crosses to the browser as it is, the built-ins being
/// a table of the same records. <see cref="Evaluate"/> reads its arguments through <see cref="FormulaArguments"/>, which
/// answers the first error an argument holds as the function's result. A number it answers that is no finite number is
/// <c>#NUM!</c>, as it is for an operator. A function that is <see cref="Volatile"/> (<c>NOW</c>, <c>RAND</c>) answers
/// something else each time it is asked, so every cell that calls it is calculated in every step.
/// </summary>
/// <param name="Name">The name a formula calls it by, in any case; the catalogue holds it upper-cased.</param>
/// <param name="Parameters">What the call must hold: every parameter that is not optional, and no more than are named
/// unless one repeats.</param>
/// <param name="Evaluate">The value of a call, from its arguments.</param>
/// <param name="Category">The family the function is listed in.</param>
/// <param name="Volatile">Whether its value can change with nothing it reads having changed, as <c>NOW</c> and
/// <c>RAND</c> do: a volatile function's cell is calculated in every step.</param>
public sealed record FormulaFunction(string Name, IReadOnlyList<FormulaParameter> Parameters,
    Func<FormulaArguments, SheetValue> Evaluate, FormulaCategory Category = FormulaCategory.Custom, bool Volatile = false);
