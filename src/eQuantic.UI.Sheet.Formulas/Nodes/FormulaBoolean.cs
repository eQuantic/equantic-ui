namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TRUE</c> or <c>FALSE</c>, the dialect's word read.</summary>
internal sealed class FormulaBoolean : FormulaNode
{
    public FormulaBoolean(bool value) => Value = value;

    public bool Value { get; }
}
