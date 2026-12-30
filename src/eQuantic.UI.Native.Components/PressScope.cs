using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>Carries the held press through the emit walk: entering the pressed Pressable arms the
/// token swap, and the FIRST descendant Box consumes it (the component convention: Pressable → Box
/// carries the fill — the spec's "token swap on the same rrect").</summary>
/// <para>Top-level rather than nested since S6, for the reason <see cref="MotionScope"/> is: the walk
/// that threads it is <c>EmitVisitor</c>'s now. ONE PER LAYER — <see cref="PhotonRealizer"/> builds a fresh
/// scope for the page and for each overlay, because the fields below are pushed and restored down a
/// subtree and a leftover must not cross between layers. What is the same for the whole frame is not one of
/// them: it is the <see cref="FrameInput"/> every layer's scope reads.</para>
internal sealed class PressScope(FrameInput frame) : ControlStates(frame)
{
    // What the host says for the whole frame, read here so that the walk asks one thing.
    public Density Density => Frame.Density;
    public Pressable? Focused => Frame.Focused;
    public int FocusedId => Frame.FocusedId;
    public int HoveredPart => Frame.HoveredPart;
    public Element? TextAt => Frame.TextAt;
    public int CaretIndex => Frame.CaretIndex;
    public bool CaretUpstream => Frame.CaretUpstream;
    public bool CaretMoved => Frame.CaretMoved;
    public bool CaretVisible => Frame.CaretVisible;
    public int SelectionStart => Frame.SelectionStart;
    public int SelectionEnd => Frame.SelectionEnd;
    public string MarkedText => Frame.MarkedText;
    public (int Start, int End, string Text)? Composing => Frame.Composing;
    public Rect Window => Frame.Window;
    public bool ReportsInView => Frame.ReportsInView;

    /// <summary>The surface an <see cref="Primitives.InView"/> is measured against: the window, until a scroller
    /// narrows it for what it holds.</summary>
    public InViewSurface Surface { get; set; } = InViewSurface.Of(frame.Window);

    /// <summary>How deep the paint walk is in this layer: back at zero, the layer's root is drawn and its
    /// <see cref="Fixed"/> chrome follows it.</summary>
    public int EmitDepth { get; set; }

    /// <summary>The fixed chrome kept for the end of this layer (#2161), in the order it was written; null while
    /// there is none.</summary>
    public List<EmitVisitor.FixedChrome>? Fixed { get; set; }

    /// <summary>
    /// How far the nearest COLLAPSING header around the subtree being drawn has collapsed, 0 to 1, or null where none is
    /// around it: the boxes in it blend into their <see cref="BoxStyle.Collapsed"/> look by it (#1558). Set by a header's visit
    /// from the fraction layout published for it (<see cref="LayoutNode.CollapseFraction"/>) and restored after. A header
    /// that collapses nothing publishes none and leaves the one around it in force, so the NEAREST COLLAPSING header decides,
    /// where <see cref="ControlStates.InScrolledHeader"/> is the nearest header's. The web twin is the <c>--eq-collapse</c> a collapsing
    /// header writes, which a box inherits.
    /// </summary>
    public float? CollapseFraction { get; set; }

    /// <summary>The states that stand here, and what makes them stand again.</summary>
    public PlaceLook Look
    {
        get => new(SurfaceScrolled, InScrolledHeader, CollapseFraction, Scope);
        set
        {
            (SurfaceScrolled, InScrolledHeader, CollapseFraction) =
                (value.SurfaceScrolled, value.InScrolledHeader, value.CollapseFraction);
            Leave(value.Control);
        }
    }
}
