namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A sign before an operand: <see cref="FormulaOperator.Subtract"/> for <c>-</c>, <see cref="FormulaOperator.Add"/>
/// for <c>+</c>. The node's <see cref="FormulaNode.Lead"/> is the white space before the sign.</summary>
internal sealed class FormulaUnary : FormulaNode
{
    public FormulaUnary(FormulaOperator sign, FormulaNode operand)
    {
        Sign = sign;
        Operand = operand;
    }

    public FormulaOperator Sign { get; }

    public FormulaNode Operand { get; }

    public override IReadOnlyList<FormulaNode> Children => new List<FormulaNode> { Operand };
}
