using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>VALUE</c>: the number a text is, as arithmetic reads it: a number, a percentage, an amount, a date or a
/// time in the culture. A boolean, and a text that is none of them, is <c>#VALUE!</c>.</summary>
internal static class ValueFunction
{
    public static FormulaFunction Create() =>
        new("VALUE", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.VALUE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (args.Value(0).Kind == SheetValueKind.Boolean) return SheetValue.FromError(SheetError.Value);
        return SheetValue.FromNumber(args.Number(0));
    }
}
