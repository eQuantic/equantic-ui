using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>EXP</c>: e raised to a number; <c>#NUM!</c> past what a number holds.</summary>
internal static class ExpFunction
{
    public static FormulaFunction Create() =>
        new("EXP", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.EXP,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(Math.Exp(args.Number(0)));
    }
}
