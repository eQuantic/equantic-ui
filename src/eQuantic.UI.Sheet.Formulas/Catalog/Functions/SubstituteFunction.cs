using System.Text;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUBSTITUTE</c>: a text with another replaced wherever it stands, or only where it stands for the time the
/// fourth argument says, telling capitals apart; an empty text to replace changes nothing. The times are counted wherever the
/// text begins, one inside another included: the second <c>aa</c> of <c>aaaa</c> begins at its second letter.</summary>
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
        var instance = args.Count < 4 ? 0 : args.Integer(3);
        if (args.Count > 3 && instance < 1) return SheetValue.FromError(SheetError.Value);
        if (old.Length == 0) return FormulaCoercion.Held(text);
        if (instance > 0) return FormulaCoercion.Held(One(text, old, replacement, instance));
        var result = new StringBuilder();
        var from = 0;
        var at = text.IndexOf(old, StringComparison.Ordinal);
        while (at >= 0 && result.Length <= FormulaCoercion.TextLimit)
        {
            result.Append(text.Substring(from, at - from)).Append(replacement);
            from = at + old.Length;
            at = text.IndexOf(old, from, StringComparison.Ordinal);
        }
        return FormulaCoercion.Held(result.Append(text.Substring(from)).ToString());
    }

    /// <summary>The text with <paramref name="old"/> replaced only where it stands for the time
    /// <paramref name="instance"/> says, from 1; the text as it is when it stands fewer times.</summary>
    private static string One(string text, string old, string replacement, int instance)
    {
        var at = text.IndexOf(old, StringComparison.Ordinal);
        for (var time = 1; at >= 0 && time < instance; time++) at = text.IndexOf(old, at + 1, StringComparison.Ordinal);
        return at < 0 ? text : text.Substring(0, at) + replacement + text.Substring(at + old.Length);
    }
}
