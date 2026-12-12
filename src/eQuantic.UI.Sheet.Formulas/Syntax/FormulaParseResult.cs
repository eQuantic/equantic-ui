namespace eQuantic.UI.Sheet.Formulas;

/// <summary>What reading a formula's text gave (#989): its tree, or the problem that refused it and where.</summary>
internal sealed class FormulaParseResult
{
    public FormulaParseResult(FormulaNode? root, SheetEntryProblem problem, int at)
    {
        Root = root;
        Problem = problem;
        At = at;
    }

    /// <summary>The formula, null when it did not read.</summary>
    public FormulaNode? Root { get; }

    public SheetEntryProblem Problem { get; }

    /// <summary>Where in the text the problem stands.</summary>
    public int At { get; }
}
