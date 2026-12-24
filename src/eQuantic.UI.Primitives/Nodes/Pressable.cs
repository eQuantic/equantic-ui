namespace eQuantic.UI.Primitives;

/// <summary>
/// A press-interaction surface: wraps a child, exposes an activation callback, and guarantees the
/// spec §08 hit contract — the hit rect is expanded symmetrically to at least 48×48dp even when the
/// visual is smaller (realizers register it; overlapping hit rects assert in debug).
/// </summary>
public sealed class Pressable : SingleChildNode
{
    public override string NodeKind => "pressable";

    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2143).</summary>
    public Pressable(VisualNode child, Action? onPressed = null, string? label = null, bool? selected = null,
        bool disabled = false, bool? expanded = null, PressableRole role = PressableRole.Button,
        bool canRequestFocus = true, bool initialFocus = false, bool mixed = false, TreePlace? treePlace = null)
        : base(child)
    {
        OnPressed = onPressed;
        Label = label;
        Selected = selected;
        Disabled = disabled;
        Expanded = expanded;
        Role = role;
        CanRequestFocus = canRequestFocus;
        InitialFocus = initialFocus;
        Mixed = mixed;
        TreePlace = treePlace;
    }

    public Action? OnPressed { get; }
    public bool Disabled { get; }

    /// <summary>Accessible name (role: button). Required when the child carries no text.</summary>
    public string? Label { get; }

    /// <summary>
    /// SELECTION state for a button that toggles or picks one of a set — a segmented control's
    /// segment, a filter chip, a page dot. Selection that lives only in a fill colour is invisible
    /// to assistive tech, so this states it: web lowers to <c>aria-pressed</c> (or
    /// <c>aria-checked</c> when <see cref="Role"/> says Radio, Checkbox or Switch), native reports
    /// it as the node's selected state. <c>null</c> = the button does not carry selection at all,
    /// which is NOT the same as <c>false</c> ("selectable, currently not selected").
    /// </summary>
    public bool? Selected { get; }

    /// <summary>
    /// When a focus trap opens around this pressable, the INITIAL focus lands here rather than on
    /// the first focusable — §10's rule for a confirm dialog: the SAFE action (Ghost) takes the
    /// focus, so Enter pressed on reflex cancels instead of destroying. A static marker the trap
    /// controller prefers; meaningless outside a modal layer.
    /// </summary>
    public bool InitialFocus { get; }

    /// <summary>
    /// Whether a press may take the keyboard. True, the default, focuses the pressable as a press on
    /// any control does. False leaves the keyboard where it is (Flutter's <c>canRequestFocus</c>): a
    /// row of the list a code editor shows at its caret, pointed at while the person types, whose
    /// press would otherwise take the keyboard from the code and close the list it stands in. On the
    /// web the press is cancelled before the browser moves the focus, and the pressable leaves the
    /// Tab order; on Photon a press ends no editing and focuses nothing. The press itself still runs. It
    /// speaks for this pressable alone: a control inside it keeps its place in the Tab order and takes the
    /// keyboard on a press of its own (#2646).
    /// </summary>
    public bool CanRequestFocus { get; }

    /// <summary>
    /// This pressable OPENS something, and whether it is open right now — an accordion header, a
    /// select's field, a menu's trigger. Painted state (a rotated chevron) says nothing to
    /// assistive tech; this lowers to <c>aria-expanded</c> on the web and the expanded bit of the
    /// native semantics node. <c>null</c> = the button does not control a disclosure at all,
    /// which is NOT the same as <c>false</c> ("controls one, currently closed").
    /// </summary>
    public bool? Expanded { get; }

    /// <summary>
    /// PARTLY selected — the "select all" checkbox over a mixed set. Only a
    /// <see cref="PressableRole.Checkbox"/> can say it (ARIA's own rule: <c>aria-checked="mixed"</c>
    /// exists for checkboxes and nothing else), and it wins over <see cref="Selected"/>, because
    /// "partly" is a statement about the whole set. It is a separate flag rather than a third value
    /// of Selected so the forty callers that answer a yes/no question keep answering one.
    /// </summary>
    public bool Mixed { get; }

    /// <summary>
    /// What this pressable IS when it stands inside a composite control. <see cref="PressableRole.Radio"/>
    /// is one choice of an exclusive set (a RadioGroup row, a SegmentedControl segment): the web
    /// lowers it as a radio — <c>role="radio"</c>, <see cref="Selected"/> as <c>aria-checked</c> —
    /// and takes it OUT of the tab order, because the composite's <see cref="Adjustable"/> wrapper
    /// is the one Tab stop and the arrows do the walking. Still pressable by pointer. Native fence:
    /// the semantics tree carries no checked bit yet; the role joins its expansion.
    /// </summary>
    public PressableRole Role { get; }

    /// <summary>
    /// Where a <see cref="PressableRole.TreeItem"/> stands in its tree: its level, its position among
    /// its siblings and their count, all from one. The web lowers them to <c>aria-level</c>,
    /// <c>aria-posinset</c> and <c>aria-setsize</c>, Photon to the item's semantics. Null states nothing,
    /// and every other role ignores it: ARIA admits a level on a tree item and not on a button.
    /// </summary>
    public TreePlace? TreePlace { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
