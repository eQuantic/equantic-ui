namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A text the formula writes between double quotes; <see cref="Value"/> is its characters, the doubled quotes
/// one each.</summary>
internal sealed class FormulaText : FormulaNode
{
    public FormulaText(string value) => Value = value;

    public string Value { get; }
}
