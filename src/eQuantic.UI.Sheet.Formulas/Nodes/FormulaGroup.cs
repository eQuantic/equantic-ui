namespace eQuantic.UI.Sheet.Formulas;

/// <summary>An expression in parentheses. Kept in the tree so the formula is written back with the parentheses it was
/// typed with, and read as the expression it holds: <c>=(A1:A3)</c> is still a reference.</summary>
internal sealed class FormulaGroup : FormulaNode
{
    public FormulaGroup(FormulaNode inner, string closeLead)
    {
        Inner = inner;
        CloseLead = closeLead;
    }

    public FormulaNode Inner { get; }

    /// <summary>The white space typed before the closing parenthesis.</summary>
    public string CloseLead { get; }

    public override IReadOnlyList<FormulaNode> Children => new List<FormulaNode> { Inner };
}
