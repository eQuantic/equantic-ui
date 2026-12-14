namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Two operands and the operator between them. Operators of one precedence nest to the left, so a formula of a
/// thousand terms is a thousand nodes down <see cref="Left"/>: whatever walks it follows that spine in a loop.
/// </summary>
internal sealed class FormulaBinary : FormulaNode
{
    public FormulaBinary(FormulaOperator op, FormulaNode left, FormulaNode right, string operatorLead)
    {
        Operator = op;
        Left = left;
        Right = right;
        OperatorLead = operatorLead;
    }

    public FormulaOperator Operator { get; }

    public FormulaNode Left { get; }

    public FormulaNode Right { get; }

    /// <summary>The white space typed before the operator; none for an intersection, whose operator is the white space
    /// before <see cref="Right"/>.</summary>
    public string OperatorLead { get; }

    public override IReadOnlyList<FormulaNode> Children => new List<FormulaNode> { Left, Right };
}
