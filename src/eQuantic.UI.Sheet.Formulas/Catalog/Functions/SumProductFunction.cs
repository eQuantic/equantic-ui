using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUMPRODUCT</c>: the sum of the products of what its arguments hold place by place, all of one shape
/// (<c>#VALUE!</c> otherwise), a text, a boolean or an empty place counting as 0. Two arguments may each hold little and
/// make a large array together, one far down and the other far across, so the places of all of them are what an array's
/// limit is asked of.</summary>
internal static class SumProductFunction
{
    public static FormulaFunction Create() =>
        new("SUMPRODUCT", [new FormulaParameter("array1", Reading: FormulaReading.Values),
            new FormulaParameter("array2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.SUMPRODUCT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var arrays = new List<FormulaArray>();
        for (var i = 0; i < args.Count; i++)
        {
            if (args.ArrayAt(i) is not { } array) return SheetValue.FromError(SheetError.Number);
            arrays.Add(array);
        }
        var rows = arrays[0].Rows;
        var cols = arrays[0].Cols;
        foreach (var array in arrays)
        {
            if (array.Rows.Length != rows.Length || array.Cols.Length != cols.Length)
                return SheetValue.FromError(SheetError.Value);
            rows = new FormulaAxis(rows.Length, Math.Max(rows.Stored, array.Rows.Stored));
            cols = new FormulaAxis(cols.Length, Math.Max(cols.Stored, array.Cols.Stored));
        }
        if (!FormulaArray.Fits(rows, cols)) return SheetValue.FromError(SheetError.Number);
        var total = 0.0;
        for (var row = 0; row < rows.Stored; row++)
        {
            for (var col = 0; col < cols.Stored; col++)
            {
                var product = 1.0;
                foreach (var array in arrays)
                {
                    var value = array.At(row, col);
                    if (value.Kind == SheetValueKind.Error) return value;
                    product *= value.IsNumeric ? value.Number : 0;
                }
                total += product * rows.Times(row) * cols.Times(col);
            }
        }
        return SheetValue.FromNumber(total);
    }
}
