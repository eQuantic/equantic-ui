using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Everything the paint walk carries. ALL of it, which is the point: <see cref="EmitVisitor"/> holds
/// no state at all, so one instance serves every frame and every layer and the walk allocates
/// nothing to dispatch.
///
/// <para>
/// The first arrangement gave the visitor six fields and this struct three. It cost ONE object per
/// frame — 64 bytes — and <c>PerfHarnessTests</c> refused it at 75,778 against a 75,776 ceiling, by
/// two bytes. The budget was right to refuse: a visitor with fields is a visitor with identity, and
/// this one has none. Moving the six here made it a singleton and the cost zero rather than small.
/// </para>
///
/// <para>
/// A struct, so a node's visit costs a copy on the stack and nothing on the heap. It is passed by
/// value because <c>IVisualNodeVisitor</c> takes its state that way; a door that changes something
/// for its children spells the change (<c>s with { Node = child, Input = scrolled }</c>) instead of
/// mutating what its siblings will read.
/// </para>
///
/// <para>
/// <see cref="Press"/> is the exception that proves it: a mutable scope, ONE PER LAYER, pushed and
/// restored down a subtree. <see cref="PhotonRealizer"/> builds a fresh one for the page and for
/// each overlay, so a leftover cannot cross between them.
/// </para>
/// </summary>
internal readonly record struct EmitState(
    LayoutNode Node,
    InputSink Input,
    PressScope Press,
    IAppTheme Theme,
    ThemeMode Mode,
    ContrastLevel Contrast,
    DisplayListBuilder Builder,
    MotionScope Motion,
    List<QueuedLayer> Overlays)
{
    /// <summary>The foreground of the nearest box above that states one, resolved for its state: what
    /// a text, an icon or a vector with no colour of its own is drawn in (#614), Flutter's
    /// <c>DefaultTextStyle</c> and <c>IconTheme</c>. Null = none stated, the TextPrimary of <see cref="Section"/>.</summary>
    public ColorToken? Foreground { get; init; }

    /// <summary>The look the boxes above state, each laid over the one around it
    /// (<see cref="BoxStyle.Content"/>, <see cref="ContentStyle.Merge"/>, #1577): the role, the type style,
    /// the line limit and the alignment of a text that names none, and the size of an icon that names
    /// none, beside <see cref="Foreground"/>'s colour. The measure pass carried the same look down the same
    /// tree, so a node is painted in the look it was measured in. Null = none stated.</summary>
    public ContentStyle? Content { get; init; }

    /// <summary>
    /// Whether a transform is drawn around this node (#1937): a box's <c>Transform</c>, or a motion that
    /// moves its subtree by one (a loop, an entrance's rise, a drag, a carried item's copy). Under one, a
    /// window-attached pattern is placed in its own box, as CSS Transforms 1 §6 paints a fixed background
    /// under a transform as a scrolling one. A scroll is no transform here, as in a browser: layout moves
    /// the scrolled boxes, and the window stays where it is.
    /// </summary>
    public bool UnderTransform { get; init; }

    /// <summary>
    /// The theme of the section the node stands in: the nearest <see cref="Primitives.Theme"/> above it, set by that
    /// node for its subtree, and the host's (<see cref="Theme"/>) where none is. What the realizer picks for itself comes
    /// from it: the face a text, a run or a field that names none is painted in (#2300), which the measure pass measured it
    /// in, and every colour no component named (#2310, #2311), the ink, the focus ring, a field's text, caret, selection and
    /// placeholder, a surface's carets, a pattern's tint and a table's scrollbars. A role is still cut by the host's (#2585),
    /// and so is an elevation's shadow (#2482), as on the web.
    /// </summary>
    public IAppTheme Section
    {
        get => _section ?? Theme;
        init => _section = value;
    }

    private readonly IAppTheme? _section;

    /// <summary>
    /// This state for a subtree drawn apart from the frame's, into <paramref name="builder"/>: a picture, or a tree of
    /// its own. Nothing of the frame hears of it: no input, no press, focus or hover, no clock that remembers, no
    /// layer queued over the page. It is drawn again wherever it is carried, as a moved picture is (#1937).
    /// </summary>
    public EmitState Apart(DisplayListBuilder builder) => this with
    {
        Input = new InputSink(new FrameRegions()),
        // Drawn apart, it is touched by nobody: no press, no focus, no pointer.
        Press = new PressScope(new FrameInput { Density = Press.Density, Window = Press.Window }) { Surface = Press.Surface },
        Motion = Motion.Still(),
        Builder = builder,
        Overlays = [],
        UnderTransform = true,
        Ring = null,
        Room = null,
    };

    /// <summary>The focus ring of the control whose subtree is being drawn; null while no focused control's is.</summary>
    public PendingRing? Ring { get; init; }

    /// <summary>The clip around what is being drawn, or null where the window is the only one: whether the focused control
    /// has room for its ring (#2807). A frame with no focus keeps none.</summary>
    public ClipRoom? Room { get; init; }

    /// <summary>The clip around what is being drawn, the window's at the root.</summary>
    public ClipRoom RoomHere() =>
        Room ?? new ClipRoom(Press.Window, default, ScrollsAcross: false, ScrollsDown: false, Under: null, Around: null);

    /// <summary>
    /// What a clip at <paramref name="bounds"/> is to the focus rings: what is drawn under it. A control it holds has the
    /// room the clip leaves (a frame with no focus asks nothing). And the ring of a control around it is drawn by nothing it
    /// holds: a scroll view whose list is as large as itself had its ring drawn by the list, under the scroll view's own
    /// clip, which cut all of it.
    /// </summary>
    public EmitState UnderClip(Rect bounds, CornerRadii radii, bool across = false, bool down = false) => this with
    {
        Ring = null,
        Room = Press.Focused is not null || Press.FocusedId != 0
            ? new ClipRoom(bounds, radii, across, down, Input.Transform, RoomHere())
            : null,
    };

    /// <summary>What a node that names <paramref name="own"/> (or no colour) is drawn in: its own, the foreground stated
    /// above it, inside its section or outside it, and the section's ink where none is.</summary>
    public ColorToken Ink(ColorToken? own) => own ?? Foreground ?? Section.TextPrimary;
}
