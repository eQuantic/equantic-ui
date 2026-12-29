namespace eQuantic.UI.Primitives;

/// <summary>
/// ONE CONTROL OF SEVERAL NODES: the parts inside it follow its states as the parts of a <see cref="Pressable"/>
/// follow its states (#2602). It draws nothing, takes no focus, answers no key and adds no geometry.
///
/// <para>
/// A box's <see cref="BoxStyle.Hover"/>, <see cref="BoxStyle.Focus"/> and <see cref="BoxStyle.Pressed"/> are its
/// control's, and its control is the nearest <see cref="Pressable"/> or <c>Control</c> around it. A field composed of
/// a label, a box and a line of help is a <c>Control</c>, so all three follow the entry's focus.
/// </para>
///
/// <para>
/// It is hovered while the pointer is over anything it holds, focused while a stop it holds shows the focus, and
/// pressed while a press is held on anything it holds. A <see cref="Pressable"/> inside it is a part of it: that
/// press and that focus are the control's too. A <c>Control</c> nested inside it is a control of its own, so its
/// focus and its press are not the outer's. A hover is where the pointer is, so it reaches every control around it.
/// </para>
/// </summary>
public sealed class Control : SingleChildNode
{
    public override string NodeKind => "control";

    public Control(VisualNode child, bool disabled = false)
        : base(child)
    {
        Disabled = disabled;
    }

    /// <summary>A disabled control shows none of its states: no box inside it applies a hover, a focus or a press,
    /// up to an enabled control nested in it. What it looks like disabled is stated by whoever builds it.</summary>
    public bool Disabled { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
