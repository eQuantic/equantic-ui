using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUBSTITUTE</c>: a text with another replaced wherever it stands, or only where it stands for the time the
/// fourth argument says, telling capitals apart; an empty text to replace changes nothing.</summary>
internal static class SubstituteFunction
{
    public static FormulaFunction Create() =>
        new("SUBSTITUTE", [new FormulaParameter("text"), new FormulaParameter("old_text"), new FormulaParameter("new_text"), new FormulaParameter("instance_num", Optional: true)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.SUBSTITUTE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var old = args.Text(1);
        var replacement = args.Text(2);
        var every = args.Count < 4;
        var instance = every ? 0 : args.Integer(3);
        if (!every && instance < 1) return SheetValue.FromError(SheetError.Value);
        if (old.Length == 0) return FormulaCoercion.Held(text);
        var result = "";
        var from = 0;
        var found = 0;
        var at = text.IndexOf(old, StringComparison.Ordinal);
        while (at >= 0 && result.Length <= FormulaCoercion.TextLimit)
        {
            found++;
            result += text.Substring(from, at - from) + (every || found == instance ? replacement : old);
            from = at + old.Length;
            at = text.IndexOf(old, from, StringComparison.Ordinal);
        }
        return FormulaCoercion.Held(result + text.Substring(from));
    }
}
