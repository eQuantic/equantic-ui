namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A function called, <c>SUM(A1,2)</c>: its name upper-cased, and its arguments, any of which may be missing.</summary>
internal sealed class FormulaCall : FormulaNode
{
    public FormulaCall(string name, IReadOnlyList<FormulaNode> arguments, IReadOnlyList<string> gaps, string closeLead)
    {
        Name = name;
        Arguments = arguments;
        Gaps = gaps;
        CloseLead = closeLead;
    }

    public string Name { get; }

    public IReadOnlyList<FormulaNode> Arguments { get; }

    /// <summary>For each argument, the white space typed after it, before the separator or the closing parenthesis.</summary>
    public IReadOnlyList<string> Gaps { get; }

    /// <summary>The white space typed before the closing parenthesis of a call with no argument.</summary>
    public string CloseLead { get; }

    public override IReadOnlyList<FormulaNode> Children => Arguments;
}
