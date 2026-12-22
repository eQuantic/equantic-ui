using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SWITCH</c>: the result beside the first value equal to the expression, as <c>=</c> compares them; else the
/// last argument, when it stands alone, and <c>#N/A</c> when there is none. An empty cell as the expression is 0. A value after the matching one is never read.</summary>
internal static class SwitchFunction
{
    public static FormulaFunction Create() =>
        new("SWITCH", [new FormulaParameter("expression"), new FormulaParameter("value", Repeating: true), new FormulaParameter("result", Repeating: true)], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.SWITCH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var expression = args.LookupValue(0);
        if (expression.Kind == SheetValueKind.Error) return expression;
        var i = 1;
        for (; i + 1 < args.Count; i += 2)
        {
            var value = args.LookupValue(i);
            if (value.Kind == SheetValueKind.Error) return value;
            if (args.AreEqual(expression, value)) return args.Argument(i + 1);
        }
        return i < args.Count ? args.Argument(i) : SheetValue.FromError(SheetError.NotAvailable);
    }
}
