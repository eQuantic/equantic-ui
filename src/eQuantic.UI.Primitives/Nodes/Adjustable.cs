namespace eQuantic.UI.Primitives;

/// <summary>
/// ADJUSTMENT semantics in the vocabulary: the child is a control whose value the arrow keys
/// nudge — a slider, a tab strip, a segmented choice, and whatever else answers to "a little
/// more / a little less". One Tab stop for the whole control (its inner press targets stay
/// pointer-only), arrows call <see cref="OnAdjust"/> with the direction, and the web twin is
/// <see cref="Role"/> with a keydown handler — the reason this is a NODE and not component
/// wiring: both realizers need to agree on what focus means here.
/// </summary>
public sealed class Adjustable : SingleChildNode
{
    public override string NodeKind => "adjustable";

    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2149).</summary>
    public Adjustable(VisualNode child, Action<int> onAdjust, RangeValue? value = null,
        AdjustableRole role = AdjustableRole.Slider, string? valueText = null, DragAxis axis = DragAxis.Horizontal,
        string label = "")
        : base(child)
    {
        OnAdjust = onAdjust;
        Value = value;
        Role = role;
        ValueText = valueText;
        Axis = axis;
        Label = label;
    }


    /// <summary>+1 for the increasing arrow, −1 for the decreasing one. The horizontal arrows are
    /// the NEXT and the PREVIOUS along the reading, so on the web ArrowRight is +1 where the element reads
    /// left to right and −1 where it reads right to left (Photon lays out left to right for 1.0 and binds
    /// ArrowRight to +1); ArrowUp and ArrowDown keep their meaning. The CONTROL owns what a
    /// step is worth — the keyboard only says which way; whether the ends WRAP is the control's
    /// call too (a radio group wraps like the native one, a slider clamps).</summary>
    public Action<int> OnAdjust { get; init; }

    /// <summary>Announced by assistive tech, exactly as <see cref="Pressable.Label"/> is.</summary>
    public string Label { get; }

    /// <summary>
    /// The ARIA identity the web twin ASKS FOR. It is honoured wherever ARIA allows it to be: the
    /// slider role requires <see cref="Value"/>, so a node that asks for it without one is announced
    /// as a group instead — the realizer settles the pair, because that rule is ARIA's and the
    /// realizer is where the SDK speaks ARIA.
    /// <para>
    /// The keyboard is the same for all three, one stop whose arrows adjust. What a READER meets is
    /// not: on every target a slider is one stop that says its value, and a tab list and a radio
    /// group are containers whose tabs and radios are each a stop of their own, the native
    /// semantics tree's <see cref="SemanticRole.TabBar"/> and <see cref="SemanticRole.RadioGroup"/>
    /// (#500).
    /// </para>
    /// </summary>
    public AdjustableRole Role { get; }

    /// <summary>
    /// The axis the value moves along, which a reader hears as the control's orientation (#1538): a slider
    /// moved up and down is vertical, and a <see cref="AdjustableRole.Separator"/> is the LINE between two
    /// things, across the axis it moves on, so a column's edge moved sideways is a vertical separator. The
    /// arrows are the same either way. Horizontal by default, which a horizontal slider never says.
    /// </summary>
    public DragAxis Axis { get; }

    /// <summary>
    /// WHERE the value sits, for a role that has one (spec C7). Without it a slider is announced by
    /// NAME and nothing else: <c>role="slider"</c> requires <c>aria-valuenow</c>, so a host that
    /// emits the role and no value is invalid ARIA, and a screen-reader user hears what the control
    /// is for and never what it holds.
    /// <para>
    /// Null for the roles that have no such number — a tablist and a radiogroup announce a SELECTION
    /// (their items carry <c>aria-selected</c> / <c>aria-checked</c>), not a position on a range, and
    /// a value on those would be a second answer to a question their children already answer.
    /// </para>
    /// </summary>
    public RangeValue? Value { get; }

    /// <summary>
    /// The value IN WORDS, when the number is not what a person would say — "3 of 7 files",
    /// "2 minutes left", "R$ 400", "Large". A reader that has this says it INSTEAD of the number.
    /// <para>
    /// On the NODE rather than inside <see cref="RangeValue"/>, which is #243: the words used to
    /// ride on the value, so a node with no value had no words either. A slider always has one, so nothing was lost here — it moves for the same reason a shared type carries only what both share: the words are the NODE's, and putting them back on the value would give <see cref="Progress"/> two places to look.
    /// </para>
    /// </summary>
    public string? ValueText { get; }

    /// <summary>
    /// What a reader announces — the words when there are any, the number otherwise, and nothing
    /// at all when there is neither. ONE place to look, determinate or not.
    /// </summary>
    public string? Spoken => ValueText is { Length: > 0 } text ? text : Value?.Number;


    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
