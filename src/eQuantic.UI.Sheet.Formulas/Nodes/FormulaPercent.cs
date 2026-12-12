namespace eQuantic.UI.Sheet.Formulas;

/// <summary>An operand followed by <c>%</c>: its hundredth.</summary>
internal sealed class FormulaPercent : FormulaNode
{
    public FormulaPercent(FormulaNode operand, string operatorLead)
    {
        Operand = operand;
        OperatorLead = operatorLead;
    }

    public FormulaNode Operand { get; }

    /// <summary>The white space typed before the <c>%</c>.</summary>
    public string OperatorLead { get; }

    public override IReadOnlyList<FormulaNode> Children => new List<FormulaNode> { Operand };
}
