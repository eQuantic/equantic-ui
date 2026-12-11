using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TRUNC</c>: a number cut at a count of places (none when left out), toward zero: <c>TRUNC(-2.5)</c> is -2.</summary>
internal static class TruncFunction
{
    public static FormulaFunction Create() =>
        new("TRUNC", [new FormulaParameter("number"), new FormulaParameter("num_digits", Optional: true)], Evaluate, FormulaCategory.Math);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        if (args.Count < 2) return SheetValue.FromNumber(Math.Truncate(number));
        return SheetValue.FromNumber(new FormulaDecimal(number).RoundDown(args.Number(1)));
    }
}
