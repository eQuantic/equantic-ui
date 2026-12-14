namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A formula read (#989): an immutable tree whose leaves are what the formula names and whose inner nodes are what it
/// does with them. Each node keeps the white space typed before its first token, so a formula is written back as it
/// was typed, normalised only where Excel normalises it. A tree is walked with <see cref="Children"/> and a stack of
/// its own, never one frame per node: a formula of thousands of terms is a tree thousands deep.
/// </summary>
internal abstract class FormulaNode
{
    private static readonly List<FormulaNode> NoChildren = new();

    /// <summary>The white space typed before the node's first token. A node that starts with another's token has none:
    /// the first token's node holds it.</summary>
    public string Lead { get; internal set; } = "";

    /// <summary>The nodes this one is made of, in the order they are written.</summary>
    public virtual IReadOnlyList<FormulaNode> Children => NoChildren;
}
