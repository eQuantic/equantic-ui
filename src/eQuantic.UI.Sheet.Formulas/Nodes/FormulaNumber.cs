namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A number the formula writes, <c>1.5</c>.</summary>
internal sealed class FormulaNumber : FormulaNode
{
    public FormulaNumber(double value) => Value = value;

    public double Value { get; }
}
