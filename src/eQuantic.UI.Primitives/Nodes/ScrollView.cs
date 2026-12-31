namespace eQuantic.UI.Primitives;

/// <summary>
/// A scrolling viewport (spec A6) — BOUNDED content only (virtualized lists are the List component).
/// The child lays out UNBOUNDED on the scroll axis and is clipped to the viewport. v1 fences: the
/// platform physics (decay/fling/rubber-band), gesture capture and the fading scrollbar pill join
/// with the native interaction system; today the scroll position is the programmatic
/// <see cref="Offset"/> (web realizes as native browser scrolling, which owns its own physics).
/// </summary>
public sealed class ScrollView : SingleChildNode
{
    public sealed override string NodeKind => "scrollView";

    public ScrollView(VisualNode child, ScrollAxis axis = ScrollAxis.Vertical, SizeValue width = default,
        SizeValue height = default, float? offsetCorrection = null, float offset = 0, ScrollRequest? request = null,
        Action<float>? onScrolled = null, Action<Size>? onViewportChanged = null, bool fillViewport = false)
        : base(child)
    {
        Axis = axis;
        Width = width;
        Height = height;
        OffsetCorrection = offsetCorrection;
        Offset = offset;
        Request = request;
        OnScrolled = onScrolled;
        OnViewportChanged = onViewportChanged;
        FillViewport = fillViewport;
    }

    public ScrollAxis Axis { get; }
    public SizeValue Width { get; }
    public SizeValue Height { get; }

    /// <summary>Where the view starts, in dp (≥ 0, toward the content end): read when it is first drawn, or
    /// when it turns to the other <see cref="Axis"/>, and never again. A component that moves its view later asks with <see cref="Request"/>. On a
    /// horizontal axis it counts from the reading START, so 0 is the right edge of a view that reads right
    /// to left on the web, as Flutter's <c>ScrollPosition.pixels</c> does.</summary>
    public float Offset { get; }

    /// <summary>
    /// Where the view is asked to go, honoured once per version (Flutter's <c>ScrollController.jumpTo</c>):
    /// an editor bringing a line to the middle of its view, a list going back to its top. Null asks for
    /// nothing, and a version already honoured moves nothing, so the reader's own scrolling stays.
    /// </summary>
    public ScrollRequest? Request { get; }

    /// <summary>
    /// How much the content before the view's offset has grown, as a RUNNING TOTAL (Flutter's
    /// <c>scrollOffsetCorrection</c>, as data): the view moves its offset by each change of it, once, so what
    /// the person is reading stays where it is while something above it resizes. Null, the default, takes none. The
    /// first value a view states moves nothing, so it states 0 while nothing has grown. A scroll in flight goes on,
    /// its destination moved by the same amount, and a <see cref="Request"/> the same build makes is applied after
    /// it, so the request has the last word.
    /// <para>
    /// A total and not a step, because two builds may pass before one is drawn and a step would be lost. A browser
    /// holds whole pixels, so the rest of a fraction goes with the next change. What an end of the content refuses is
    /// let go, as Flutter clamps a corrected offset: it never moves the view later.
    /// </para>
    /// <para>
    /// Content that shrinks brings its end nearer, which can pull the view back before the correction arrives. The
    /// change is counted from where the view stood before that, and only then kept inside the content.
    /// </para>
    /// </summary>
    public float? OffsetCorrection { get; }

    /// <summary>
    /// Where it IS, as it comes on screen and whenever that changes — the out channel to the in channel above. A component
    /// that has to know: a list that only builds the rows you can see, a header that shrinks, a
    /// "back to top" that appears past a fold. Without it the offset lives in the host and no
    /// component can ask, which is the difference between a list that scrolls and a list that
    /// can be long. A horizontal view reports its distance from the reading start, which grows toward
    /// the end in both directions.
    /// </summary>
    public Action<float>? OnScrolled { get; }

    /// <summary>
    /// The size the viewport turned out to be, reported once it is known and again whenever its width or
    /// its height changes. Both extents are the room INSIDE the scroller: a scrollbar that takes space is
    /// not in it. A window over a long document is (offset, extent along the axis), and a sliver that lays
    /// tiles across the view needs the other extent too (Flutter's <c>crossAxisExtent</c>); none of them is
    /// knowable before layout.
    /// </summary>
    public Action<Size>? OnViewportChanged { get; }

    /// <summary>
    /// Whether the content fills the viewport: it is stretched to the viewport on both
    /// axes, as a stretched child is, and scrolls past it only when it is longer. A size the content
    /// states on an axis stands, a fixed one or the window's, so a box of 40 stays 40. The room
    /// under a short document is then the document's own, which is what a code editor's press under its
    /// last line needs. The viewport is the room INSIDE the scroller: a scrollbar that takes space is
    /// not in it, so content that fills it never makes the scroller around it scroll.
    /// <para>
    /// Decided by layout, in the pass that sizes the viewport, on both targets. Flutter writes it with
    /// a <c>LayoutBuilder</c> and a <c>ConstrainedBox(minHeight:)</c> around the content; a size
    /// reported from layout and built back would lag a frame and count a scrollbar the content cannot
    /// use.
    /// </para>
    /// </summary>
    public bool FillViewport { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
