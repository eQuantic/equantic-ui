namespace eQuantic.UI.Primitives;

/// <summary>
/// Where the selection stands in a field's text, as a reader is told it (#2180): Flutter's <c>textSelection</c> on a
/// semantics node. A caret is a selection whose two ends meet.
/// <para>
/// The offsets count UTF-16 code units of the node's <see cref="SemanticNode.Value"/>, as <see cref="TextReading"/>'s do:
/// a code surface hands a reader the lines around its caret, and the selection is counted in those.
/// </para>
/// </summary>
/// <param name="Anchor">Where the selection starts: the end that stays when it is extended.</param>
/// <param name="Focus">Where it ends: the end that moves, the caret. Equal to <paramref name="Anchor"/> for a caret.</param>
[ServerOnly]
public readonly record struct TextSelection(int Anchor, int Focus)
{
    /// <summary>The selection's low end.</summary>
    public int Start => Math.Min(Anchor, Focus);

    /// <summary>The selection's high end; equal to <see cref="Start"/> for a caret.</summary>
    public int End => Math.Max(Anchor, Focus);

    /// <summary>Whether the two ends meet: a caret and nothing selected.</summary>
    public bool IsCollapsed => Anchor == Focus;
}
