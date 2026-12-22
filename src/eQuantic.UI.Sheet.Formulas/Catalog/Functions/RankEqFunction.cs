using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>RANK.EQ</c>: where a number stands among the numbers of a range, the largest being first, or the
/// smallest when the order is not 0; numbers that are equal to the last binary digit share the best place, and one the range
/// does not hold is <c>#N/A</c>. An error in the range is the answer.</summary>
internal static class RankEqFunction
{
    public static FormulaFunction Create() =>
        new("RANK.EQ", [new FormulaParameter("number"),
            new FormulaParameter("ref", Reading: FormulaReading.Values),
            new FormulaParameter("order", Optional: true)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.RANK_EQ,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        var error = args.Area(1, out _);
        if (error != SheetError.None) return SheetValue.FromError(error);
        var ascending = args.Count > 2 && !args.IsMissing(2) && args.Number(2) != 0;
        var rank = 1;
        var found = false;
        foreach (var value in args.Values(1))
        {
            if (value.Kind == SheetValueKind.Error) return value;
            if (!value.IsNumeric) continue;
            if (value.Number == number) found = true;
            else if (ascending ? value.Number < number : value.Number > number) rank++;
        }
        return found ? SheetValue.FromNumber(rank) : SheetValue.FromError(SheetError.NotAvailable);
    }
}
