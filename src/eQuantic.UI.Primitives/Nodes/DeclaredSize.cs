namespace eQuantic.UI.Primitives;

/// <summary>
/// THE ONE STATEMENT of the size a node declares for itself, for every node type of the vocabulary that declares one: a
/// <see cref="SizeValue"/> it carries (a box's style, a flex container, a grid, a stack, a scroller, a canvas, a web frame,
/// a drawing's width, an image's two), or a size its constructor demands (an icon, a vector, a spinner, a camera preview, a
/// drawing's height, which follows from its width). Anything else declares nothing of its own, which reads as Hug.
/// <para>
/// ONE classifier for both axes and for every realizer. Photon's flex pass asks it of its main axis, whether a
/// <see cref="Flexible"/>'s child keeps its size in the slot, and of its cross axis, whether a stretch may override the
/// child; the web asks it whether what a wrapper holds in a slot fills it (#2590). The cross axis had a hand-kept list of its
/// own, and it missed five of the fourteen node types, so a fixed-height Stack, Canvas, CameraPreview, ScrollView or WebFrame
/// was stretched where a Box kept its height (#744); the main axis's list had missed a camera preview the same way. A list
/// does not stand alone: <c>DeclaredSizeCoverageTests</c> enumerates the vocabulary's node types by reflection and fails on
/// any that declares a size of its own this does not read.
/// </para>
/// <para>
/// It is asked of the node that is laid out, never of a component or a wrapper around it: see
/// <see cref="LayoutTransparency"/>.
/// </para>
/// </summary>
/// <remarks>
/// HOST ONLY, as <see cref="LayoutTransparency"/> is: a question a realizer asks about a node, never something a page names.
/// </remarks>
[ServerOnly]
public static class DeclaredSize
{
    /// <summary>The size kind <paramref name="node"/> declares along an axis: its width when
    /// <paramref name="horizontal"/>, its height otherwise.</summary>
    public static SizeKind KindOf(VisualNode node, bool horizontal) => node switch
    {
        Box box => (horizontal ? box.Style.Width : box.Style.Height).Kind,
        FlexNode flex => (horizontal ? flex.Width : flex.Height).Kind,
        Grid grid => (horizontal ? grid.Width : grid.Height).Kind,
        Stack stack => (horizontal ? stack.Width : stack.Height).Kind,
        ScrollView scroll => (horizontal ? scroll.Width : scroll.Height).Kind,
        // A window onto a grid takes the room it is given unless it says how large it is: its hug IS
        // a fill, because the grid behind it is no size a window should take.
        TableViewport table => (horizontal ? table.Width : table.Height).Kind is SizeKind.Fixed or SizeKind.WindowMinus
            ? (horizontal ? table.Width : table.Height).Kind
            : SizeKind.Fill,
        Canvas canvas => (horizontal ? canvas.Width : canvas.Height).Kind,
        // A builder's box fills on both axes, whatever it built inside it.
        LayoutBuilder => SizeKind.Fill,
        // A custom layout takes its room as a builder does.
        CustomMultiChildLayout or CustomSingleChildLayout => SizeKind.Fill,
        // A Hero's picture covers the room it is given.
        HeroPicture => SizeKind.Fill,
        WebFrame frame => (horizontal ? frame.Width : frame.Height).Kind,
        Icon or Vector or Spinner or CameraPreview => SizeKind.Fixed,
        // An image fills each axis it was given a fill on, and is sized on every other: a stretching line never
        // stretches the axis its aspect decides (#682).
        Image image => (horizontal ? image.Width : image.Height).Kind == SizeKind.Fill ? SizeKind.Fill : SizeKind.Fixed,
        // A drawing's width is dp or a fill of what its parent offers; its height always follows
        // from that width, so the drawing is sized on that axis whatever its width is.
        Drawing drawing => horizontal ? drawing.Width.Kind : SizeKind.Fixed,
        _ => SizeKind.Hug,
    };

    /// <summary>
    /// Whether <paramref name="node"/> keeps its own size on an axis where what holds it would fill it: a size in dp, or the
    /// window's. A Hug is filled, and a Fill asks for that.
    /// </summary>
    public static bool IsKept(VisualNode node, bool horizontal) =>
        KindOf(node, horizontal) is SizeKind.Fixed or SizeKind.WindowMinus;
}
