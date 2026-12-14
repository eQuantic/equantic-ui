using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>IF</c>: the second argument when the first is true and the third when it is false, <c>FALSE</c> when the third is left out. The argument it does not take is never read, so an error in it is no result.</summary>
internal static class IfFunction
{
    public static FormulaFunction Create() =>
        new("IF", [new FormulaParameter("logical_test"), new FormulaParameter("value_if_true"), new FormulaParameter("value_if_false", Optional: true)], Evaluate, FormulaCategory.Logic);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        if (args.Boolean(0)) return args.Value(1);
        return args.Count > 2 ? args.Value(2) : SheetValue.FromBoolean(false);
    }
}
