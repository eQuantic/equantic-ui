using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>NOT</c>: the opposite truth.</summary>
internal static class NotFunction
{
    public static FormulaFunction Create() =>
        new("NOT", [new FormulaParameter("logical")], Evaluate, FormulaCategory.Logic);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(!args.Boolean(0));
    }
}
