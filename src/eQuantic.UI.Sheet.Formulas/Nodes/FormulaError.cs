namespace eQuantic.UI.Sheet.Formulas;

/// <summary>One of Excel's error codes the formula writes, <c>#N/A</c>.</summary>
internal sealed class FormulaError : FormulaNode
{
    public FormulaError(SheetError error) => Error = error;

    public SheetError Error { get; }
}
