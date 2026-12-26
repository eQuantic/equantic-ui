using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>CONCATENATE</c>: the texts of its arguments joined, each argument being one value (a range is read at the formula's own row or column, as an operator reads it).
/// <c>#VALUE!</c> past what a cell holds.</summary>
internal static class ConcatenateFunction
{
    public static FormulaFunction Create() =>
        new("CONCATENATE", [new FormulaParameter("text1"), new FormulaParameter("text2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.CONCATENATE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var joined = "";
        for (var i = 0; i < args.Count; i++) joined += args.Text(i);
        return SheetValue.FromText(FormulaCoercion.Cut(joined));
    }
}
