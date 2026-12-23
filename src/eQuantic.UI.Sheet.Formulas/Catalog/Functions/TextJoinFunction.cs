using System.Text;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TEXTJOIN</c>: the texts of its arguments joined with a delimiter between them, the empty ones left out when
/// the second argument is true or left out. A range of delimiters is used in turn, cell by cell, and an empty one of its cells
/// writes nothing in its turn, as Excel's does. <c>#VALUE!</c> past what a cell holds.</summary>
internal static class TextJoinFunction
{
    public static FormulaFunction Create() =>
        new("TEXTJOIN", [new FormulaParameter("delimiter", Reading: FormulaReading.Values), new FormulaParameter("ignore_empty"), new FormulaParameter("text1", Reading: FormulaReading.Values), new FormulaParameter("text2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.TEXTJOIN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        // The held ones say whether any delimiter writes something; the turn is taken among all the places, the empty ones too.
        var delimiters = args.Texts(0);
        var turns = args.Size(0);
        var ignore = args.IsMissing(1) || args.Boolean(1);
        // The empty cells matter only where a delimiter is written around them.
        var keep = !ignore && delimiters.Any(delimiter => delimiter.Length > 0);
        if (keep)
        {
            var places = 0d;
            for (var i = 2; i < args.Count; i++) places += args.Size(i);
            if (places > FormulaCoercion.TextLimit + 1) return SheetValue.FromError(SheetError.Value);
        }
        var joined = new StringBuilder();
        var written = 0;
        for (var i = 2; i < args.Count; i++)
        {
            foreach (var text in keep ? args.PlaceTexts(i) : args.Texts(i))
            {
                if (ignore && text.Length == 0) continue;
                if (written > 0 && delimiters.Count > 0) joined.Append(args.PlaceText(0, (int)((written - 1) % turns)));
                joined.Append(text);
                written++;
                if (joined.Length > FormulaCoercion.TextLimit) return SheetValue.FromError(SheetError.Value);
            }
        }
        return SheetValue.FromText(joined.ToString());
    }
}
