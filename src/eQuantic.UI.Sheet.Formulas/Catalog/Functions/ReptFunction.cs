using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>REPT</c>: a text written a count of times, the count cut to a whole number; <c>#VALUE!</c> for a negative
/// count and for a result longer than a cell holds.</summary>
internal static class ReptFunction
{
    public static FormulaFunction Create() =>
        new("REPT", [new FormulaParameter("text"), new FormulaParameter("number_times")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.REPT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var times = args.Integer(1);
        if (times < 0) return SheetValue.FromError(SheetError.Value);
        if (text.Length == 0) return SheetValue.FromText("");
        if (times > FormulaCoercion.TextLimit / text.Length) return SheetValue.FromError(SheetError.Value);
        // The text doubles while the count halves, so what is copied is what is answered and not its square.
        var result = "";
        for (var left = times; left > 0; left /= 2)
        {
            if (left % 2 == 1) result += text;
            if (left > 1) text += text;
        }
        return SheetValue.FromText(result);
    }
}
