namespace eQuantic.UI.Primitives;

/// <summary>
/// Tells you the size its child was laid out at: once it is first laid out, and again each time its width or
/// its height changes.
/// <para>
/// The question a component cannot answer for itself. It builds before anything is laid out, so the height of
/// a wrapped paragraph, a form or a card is a number it would have to invent. A scroll view reports its
/// viewport (<see cref="ScrollView.OnViewportChanged"/>) and a custom layout's delegate is handed its child's
/// size; this is the same answer for any child, where it already stands.
/// </para>
/// <para>
/// The first size is reported too, which Flutter's <c>SizeChangedLayoutNotifier</c> does not do: a window of
/// rows built after a box needs it. The size is the laid-out one, fractions included and transforms left out,
/// and nothing is reported while the child is not laid out: in a page rendered on the server, or in a part of
/// the page that is not displayed.
/// </para>
/// <para>
/// Layout-transparent: it takes no space of its own, draws nothing and is nothing to a reader. A size arrives
/// after the layout that produced it, so a build that answers it changes a later frame: what the callback
/// changes must not change the size it was told, or every report asks for another.
/// </para>
/// </summary>
public sealed class Measured : SingleChildNode
{
    public override string NodeKind => "measured";

    public Measured(VisualNode child, Action<Size> onChanged)
        : base(child)
    {
        OnChanged = onChanged;
    }

    /// <summary>The child's size, when it is first known and again whenever it changes: never for a layout that
    /// left it as it was.</summary>
    public Action<Size> OnChanged { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
