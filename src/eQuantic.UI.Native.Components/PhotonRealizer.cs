using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>A pressable region registered by the realizer — hit rect expanded to the §08 contract.</summary>
/// <param name="Bounds">The hit rect, already expanded to the §08 minimum target.</param>
/// <param name="Drawn">Where the pressable is drawn: its own box, without the slop that grows its
/// target. A press inside it is this pressable's before it is a neighbour's slop (#630).</param>
/// <param name="Node">The pressable this region belongs to.</param>
/// <param name="Element">The pressable's position. A press outlives the frame it began in — the
/// pressed state repaints, and the next Build makes fresh nodes — so the target is remembered by its
/// position, which a rebuild keeps while the same control stands there. Remembering the node meant
/// every press that spanned a frame quietly did nothing, and remembering its path meant a press could
/// land on whatever control took the place.</param>
public readonly record struct HitRegion(Rect Bounds, Rect Drawn, Pressable Node, Element Element)
{
    /// <summary>The id the focus, an activation and a held press know this region by: its position's
    /// own, or for an input shape of a <see cref="Drawing"/> the id its position keeps for that shape
    /// (<see cref="NodeElement.PartId"/>), since every shape of one drawing stands at one position.</summary>
    public int Id { get; init; } = Element.Id;

    /// <summary>Where it was drawn among all a press may land on, the pressables, the fields, the code and sheet surfaces and the links (<see cref="InputSink"/>): of two
    /// under one point the greater is in front, whatever their kinds (#2747).</summary>
    internal int Order { get; init; }

    /// <summary>The path a press must land inside, for an input shape: its box holds its neighbours'
    /// corners, so the box alone would take their presses (#674). Null for a control, whose box is its
    /// shape.</summary>
    internal ShapeHit? Shape { get; init; }

    /// <summary>The control this pressable lent itself to (<see cref="LentControl"/>, #2494): the host runs its press
    /// before this one's when a key, a reader or a pointer on the control asks for it, as the control's click reaches the
    /// pressable on the web. Null for a pressable that lent itself to nothing.</summary>
    internal LentPress? Lent { get; init; }

    /// <summary>The position of the link this pressable's content is (<see cref="LentControl.LinkOf"/>, #2747): its press
    /// runs and the link is followed, whichever of the two is asked. Null for any other pressable.</summary>
    internal Element? OnlyLink { get; init; }

    /// <summary>Whether Tab may stop here: the control this pressable lent itself to answers, and the pressable for itself
    /// when it lent itself to none. One that may not take the keyboard, around a button that may, is that button's stop,
    /// and a press on what it shows around the button still leaves the keyboard where it is (#2646).</summary>
    internal bool IsStop => Lent?.TakesKeyboard ?? Node.CanRequestFocus;
}

/// <summary>Spec S5/gestures: a hover-reactive region — a Box carrying a Hover diff. The host's
/// pointer tracking resolves the TOPMOST region under the pointer (paint order = registration
/// order, so last-contains wins). <paramref name="Element"/> is the node's position, which the hover
/// chain holds across rebuilds.</summary>
public readonly record struct HoverRegion(Rect Bounds, VisualNode Node, Element Element);

/// <summary>Scroll compositor v1: a scrollable viewport — the host routes wheel/drag input to the
/// TOPMOST region under the pointer and moves the offset its <paramref name="Element"/> keeps
/// (clamped to MaxOffset).</summary>
/// <param name="Bounds">The viewport, where the pointer scrolls it.</param>
/// <param name="Element">The view's position, which keeps its offset: what the host scrolls, and what
/// the host walks up from a focus stop or a caret to find the views that hold it.</param>
/// <param name="MaxOffset">How far the content scrolls in this frame.</param>
/// <param name="Axis">The axis it scrolls along.</param>
public readonly record struct ScrollRegion(Rect Bounds, Element Element, float MaxOffset, ScrollAxis Axis)
{
    /// <summary>The offset this frame drew the view at. The view may have been scrolled since, by a key pressed before the
    /// next frame, and every box the frame kept inside it stands where this says.</summary>
    internal float Drawn { get; init; }
}

/// <summary>
/// W3: a <see cref="Canvas"/> the host routes pointer events to, in the canvas's OWN coordinates.
/// The engine knows only that a point landed in the box — what was drawn there, and therefore what
/// was hit, is the app's arithmetic.
/// </summary>
public readonly record struct CanvasRegion(Rect Bounds, Canvas Node, Element Element);

/// <summary>
/// A surface the host routes a drag to: a press that travels past the slop drags the TOPMOST region
/// under where it started (paint-order last-wins). <see cref="Node"/> is the gesture node itself — a
/// <see cref="DragDismiss"/> or a <see cref="Draggable"/> — because the RULES (axis, limits, what a
/// release means) belong to it, and duplicating them here would be a second place to get them wrong.
/// <see cref="Element"/> is its position, which keeps the drag: the host moves it by that, so a drag
/// in flight never passes to a node drawn at its place next.
/// </summary>
public readonly record struct DragRegion(Rect Bounds, Element Element, VisualNode Node);

/// <summary>
/// A navigation surface: a tap no pressable claims resolves to the TOPMOST link region under the
/// point, through the host's navigation seam.
/// <para>
/// It carries the DESTINATION rather than the <see cref="Link"/> node, because a link is not always
/// a node: a linked run inside a sentence is a rectangle the layout computed and a string, and the
/// destination was the only thing the host ever asked the node for.
/// </para>
/// <para>
/// The <paramref name="Id"/> is what the KEYBOARD and a screen reader name it by: its node's
/// position's where there is a node. A linked run has none, so <see cref="RichTextRuns"/> names it by
/// the id its paragraph's position keeps for it (<see cref="NodeElement.PartId"/>), and the region,
/// the focus stop and the semantic node all carry that same id (#255). A link that wraps registers
/// one region per line under ONE id: the pointer needs both rectangles, the keyboard needs one stop.
/// </para>
/// <para>
/// The <paramref name="Element"/> is the position it was drawn in, its paragraph's for a linked run: where its tap stands
/// among the gestures of the nodes around it and inside it (#2756).
/// </para>
/// </summary>
public readonly record struct LinkRegion(Rect Bounds, string Destination, int Id, Element Element, bool OpensBeside = false)
{
    /// <inheritdoc cref="HitRegion.Order"/>
    internal int Order { get; init; }
}

/// <summary>Spec S8: a keyboard binding that is live because its subtree is on screen — the host
/// dispatches a key press to the LAST registered match (the dialog on top wins the chord). A
/// <see cref="Scope"/> is the position of the subtree a focus-scoped binding answers for: it is live
/// only while the focus is inside it. A <see cref="Convention"/> is the keyboard tradition the chord belongs to,
/// null for both: the host compares it with its own.</summary>
public readonly record struct ShortcutBinding(KeyChord Chord, Action OnPressed, Element? Scope = null,
    KeyboardConvention? Convention = null);

/// <summary>An editable field. A text entry is not a pressable — a click puts a CARET in it and the
/// keys that follow belong to it — so it registers its own kind of region, and the host keeps the
/// caret against its <paramref name="Element"/> for the same reason the press does: the tree is
/// rebuilt on every keystroke. <paramref name="Visible"/> is the part of <paramref name="Bounds"/> the clips
/// around the field leave on screen, which is all a press can land on, as a code surface's. Null where
/// nothing clips it. <paramref name="Around"/> is the look the boxes around the field hand down, which the field is set
/// in (#3010).</summary>
public readonly record struct TextRegion(Rect Bounds, TextEntry Entry, Element Element, Rect? Visible = null,
    ContentStyle? Around = null)
{
    /// <inheritdoc cref="HitRegion.Order"/>
    internal int Order { get; init; }
}

/// <summary>An editable SPREADSHEET surface: a click takes the selection (a cell resolved by
/// prefix-sum arithmetic over the window), a drag extends it, and the keys that follow speak
/// Excel through the shared controller. <paramref name="Visible"/> is the part of
/// <paramref name="Bounds"/> on screen, which is all a press can land on. Null where nothing clips
/// it.</summary>
public readonly record struct SheetRegion(Rect Bounds, SheetSurface Surface, Element Element, Rect? Visible = null)
{
    /// <inheritdoc cref="HitRegion.Order"/>
    internal int Order { get; init; }
}

/// <summary>A surface that changes what the mouse pointer looks like (BoxStyle.Cursor — the CSS
/// cursor mirror). The host answers CursorAt from these, topmost first.</summary>
public readonly record struct CursorRegion(Rect Bounds, PointerCursor Cursor)
{
    /// <summary>The position of the box that says it.</summary>
    internal Element? Element { get; init; }
}

/// <summary>An editable CODE surface. Like a text region it takes the caret on a click and the keys
/// that follow, but what those keys mean lives in its controller, so the region only has to carry
/// its position and the geometry that turns a point into a (line, column).
/// <paramref name="Visible"/> is the part of <paramref name="Bounds"/> the clips around the surface
/// leave on screen, which is all a press can land on: a long file's surface runs far past the viewport
/// that shows it. Null where nothing clips it.</summary>
public readonly record struct CodeRegion(Rect Bounds, CodeSurface Surface, Element Element, Rect? Visible = null)
{
    /// <inheritdoc cref="HitRegion.Order"/>
    internal int Order { get; init; }
}

/// <summary>
/// One stop on the Tab route. Buttons and fields are different kinds of region and are dispatched
/// differently, but they are ONE sequence to the person pressing Tab — a form whose traversal skips
/// its own text fields is not a form. Stops are appended as they are registered, so the order is
/// paint order, which is tree order.
/// <para>
/// Registered whether or not the control is on screen, which is the one place the clip rule is
/// deliberately NOT applied. Clipping exists so nobody can click what they cannot see; the keyboard
/// wants the opposite — Tab reaches the field below the fold and the view scrolls to it. Applying
/// the pointer's rule here made the seven fields under a 200dp viewport unreachable without a
/// mouse, with the tab order quietly looping over the five that showed.
/// </para>
/// <para>
/// A LINK registers one of these too, so Tab reaches it — but what FOLLOWING it takes lives on
/// <see cref="LinkRegion"/> rather than here. A stop is suppressed inside a composite and a region
/// is not, and a link inside a grid still has to be followable by the reader that announces it.
/// </para>
/// <para>
/// <see cref="Id"/> is what the focus is held by, and <see cref="Element"/> the position the stop sits
/// in, which the host walks up from to find what holds it: the same position's id for a control, and
/// for a linked run the id its paragraph keeps for it, inside the paragraph's position.
/// </para>
/// <para>
/// <see cref="FocusChain"/> names the <see cref="Focus"/> and <see cref="FocusScope"/> nodes the stop stands under,
/// outermost first, as the paint walk kept them (#1897): zero for a stop under none, and otherwise the place of a list in
/// the frame's table, one list shared by every stop under the same nodes, which <see cref="RealizeResult.ChainOf"/> reads
/// and the host hands the <see cref="FocusManager"/> beside the stop. A place and not the list, so a stop grows by
/// nothing: the frame's allocation is pinned byte by byte.
/// </para>
/// </summary>
public readonly record struct FocusStop(int Id, Element Element, Pressable? Pressable, TextEntry? Entry, Rect Bounds,
    Adjustable? Adjustable = null, CodeSurface? Code = null, Navigable? Grid = null,
    SheetSurface? Sheet = null, TableViewport? Table = null, ScrollRegion? Scroller = null, int FocusChain = 0);

/// <summary>The realized frame: the laid-out tree (absolute bounds) and the interactive hit regions.</summary>
public sealed class RealizeResult
{
    public RealizeResult(LayoutNode root, IReadOnlyList<HitRegion> hitRegions, bool hasActiveMotion,
        IReadOnlyList<HoverRegion>? hoverRegions = null, IReadOnlyList<ScrollRegion>? scrollRegions = null,
        IReadOnlyList<DragRegion>? dragRegions = null, IReadOnlyList<LinkRegion>? linkRegions = null,
        IReadOnlyList<ShortcutBinding>? shortcuts = null, IReadOnlyList<TextRegion>? textRegions = null,
        IReadOnlyList<FocusStop>? focusStops = null, IReadOnlyList<CodeRegion>? codeRegions = null,
        IReadOnlyList<LayoutNode>? overlayRoots = null, IReadOnlyList<Overlay>? overlayLayers = null,
        IReadOnlyList<SheetRegion>? sheetRegions = null,
        IReadOnlyList<CursorRegion>? cursorRegions = null,
        IReadOnlyList<CanvasRegion>? canvasRegions = null,
        IReadOnlyList<TableRegion>? tableRegions = null)
    {
        Root = root;
        OverlayRoots = overlayRoots ?? Array.Empty<LayoutNode>();
        OverlayLayers = overlayLayers ?? Array.Empty<Overlay>();
        SheetRegions = sheetRegions ?? Array.Empty<SheetRegion>();
        CursorRegions = cursorRegions ?? Array.Empty<CursorRegion>();
        CanvasRegions = canvasRegions ?? Array.Empty<CanvasRegion>();
        TableRegions = tableRegions ?? Array.Empty<TableRegion>();
        HitRegions = hitRegions;
        HasActiveMotion = hasActiveMotion;
        HoverRegions = hoverRegions ?? Array.Empty<HoverRegion>();
        ScrollRegions = scrollRegions ?? Array.Empty<ScrollRegion>();
        DragRegions = dragRegions ?? Array.Empty<DragRegion>();
        LinkRegions = linkRegions ?? Array.Empty<LinkRegion>();
        Shortcuts = shortcuts ?? Array.Empty<ShortcutBinding>();
        TextRegions = textRegions ?? Array.Empty<TextRegion>();
        FocusStops = focusStops ?? Array.Empty<FocusStop>();
        CodeRegions = codeRegions ?? Array.Empty<CodeRegion>();
    }

    /// <summary>Canvases the pointer can reach, in paint order (topmost last).</summary>
    public IReadOnlyList<CanvasRegion> CanvasRegions { get; }

    /// <summary>
    /// The live regions this frame holds, in tree order. INTERNAL, unlike every list beside it: a
    /// mark carries a <c>LayoutNode</c> belonging to this frame, and this frame's tree is recycled
    /// the moment the next one lands. What crosses to a shell is the ANNOUNCEMENT
    /// (<see cref="LiveAnnouncement"/>), which is strings and outlives anything.
    /// </summary>
    internal IReadOnlyList<LiveRegionMark> LiveRegions { get; init; } = Array.Empty<LiveRegionMark>();

    /// <summary>The regions registered under a transform, and what turns a point on screen back into
    /// each one's own space (#513). Empty in a frame that transforms nothing interactive.</summary>
    internal IReadOnlyList<TransformedRegion> TransformedRegions { get; init; } = Array.Empty<TransformedRegion>();

    /// <summary>The panels the overlay pass drew, an anchored node's and what a surface offers and explains, with where
    /// their layers' hit regions end: a press inside one that no control of it takes is the panel's. Empty in a frame that
    /// shows none.</summary>
    internal IReadOnlyList<PanelLayer> PanelLayers { get; init; } = Array.Empty<PanelLayer>();

    /// <summary>What a person may ask the menu of, in tree order, an outer target before what it holds (#1531).
    /// Empty in a frame with no target.</summary>
    internal IReadOnlyList<ContextRegion> ContextRegions { get; init; } = Array.Empty<ContextRegion>();
    /// <summary>Where files may be dropped, in tree order, an outer target before what it holds (#1216). Empty in a
    /// frame with no target.</summary>
    internal IReadOnlyList<DropRegion> DropRegions { get; init; } = Array.Empty<DropRegion>();
    /// <summary>The nodes the listeners' hit test reads (#1562), and a press looks for its control in (#2602), in paint
    /// order from the frame's first listener or control. Empty in a frame with neither.</summary>
    internal IReadOnlyList<PointerTarget> PointerTargets { get; init; } = Array.Empty<PointerTarget>();

    /// <summary>The lists this frame's regions live in, which a host that recycles its frames hands to the frame
    /// two after this one (<see cref="FrameRegions.Reuse"/>, #2008).</summary>
    internal FrameRegions? Regions { get; init; }
    /// <summary>The sortable lists and their items, in tree order, a list before what it holds (#1537). Empty
    /// in a frame with nothing to sort.</summary>
    internal IReadOnlyList<SortRegion> SortRegions { get; init; } = Array.Empty<SortRegion>();

    /// <summary>The fields and surfaces inside a composite, which are no stops of the frame and take the keyboard all the
    /// same (#1900).</summary>
    internal IReadOnlyList<ApartStop> ApartStops { get; init; } = Array.Empty<ApartStop>();

    /// <summary>What holds the keyboard under <paramref name="id"/>: a stop, or a field or a surface a composite keeps out
    /// of the Tab order. Null when the frame has neither.</summary>
    internal FocusStop? HolderOf(int id)
    {
        for (var i = 0; i < FocusStops.Count; i++)
            if (FocusStops[i].Id == id) return FocusStops[i];
        for (var i = 0; i < ApartStops.Count; i++)
            if (ApartStops[i].Stop.Id == id) return ApartStops[i].Stop;
        return null;
    }

    /// <summary>The chains of focus nodes the frame's stops stand under, each kept once (#1897): <see cref="ChainOf"/>
    /// reads them. Empty in a frame with no <see cref="Focus"/>, <see cref="FocusScope"/> or modal layer.</summary>
    internal IReadOnlyList<IReadOnlyList<FocusAttachment>> FocusChains { get; init; } = Array.Empty<IReadOnlyList<FocusAttachment>>();

    /// <summary>The <see cref="Focus"/> and <see cref="FocusScope"/> nodes <paramref name="stop"/> stands under, outermost
    /// first, a modal layer's scope among them; null for a stop under none (#1897).</summary>
    public IReadOnlyList<FocusAttachment>? ChainOf(FocusStop stop) =>
        stop.FocusChain == 0 ? null : FocusChains[stop.FocusChain - 1];

    /// <summary>The modal and open layers of the frame, bottom to top, put into <paramref name="layers"/> as the focus
    /// manager takes them (#1899). Each one's scope, which every stop under the layer stands under, is kept at the position
    /// that holds the layer, the parent of the layer's own, so it is the same for as long as the layer stays.</summary>
    internal void ModalLayers(List<ModalLayer> layers)
    {
        layers.Clear();
        for (var i = 0; i < OverlayLayers.Count; i++)
            if (OverlayLayers[i] is { Modal: true, Open: true }
                && NodeStates.Find<FocusNodeState>(OverlayRoots[i].Element?.Parent)?.Layer is { } scope)
                layers.Add(new ModalLayer(scope, null, true));
    }

    /// <summary>Editable code surfaces, in paint order (topmost last).</summary>
    public IReadOnlyList<CodeRegion> CodeRegions { get; }

    /// <summary>Editable spreadsheet surfaces, in paint order (topmost last).</summary>
    public IReadOnlyList<SheetRegion> SheetRegions { get; }

    /// <summary>Table viewports the wheel, a pan and a scrollbar press reach, in paint order (topmost
    /// last).</summary>
    public IReadOnlyList<TableRegion> TableRegions { get; }

    /// <summary>Pointer-shape surfaces (BoxStyle.Cursor), in paint order (topmost last).</summary>
    public IReadOnlyList<CursorRegion> CursorRegions { get; }

    /// <summary>The overlay layers' laid-out trees, in paint order — retained so the semantics
    /// walk sees what a dialog shows, not just the page beneath it.</summary>
    public IReadOnlyList<LayoutNode> OverlayRoots { get; }

    /// <summary>
    /// The <see cref="Overlay"/> NODES behind those roots, index for index — what each layer IS,
    /// beside where it landed. The root's own source is the overlay's CHILD (the realizer lays that
    /// out against the viewport), so without this the semantics walk reaches a dialog's contents
    /// with no way to know it is in one.
    /// </summary>
    public IReadOnlyList<Overlay> OverlayLayers { get; }

    /// <summary>The look in effect where each of those layers was queued, index for index
    /// (<see cref="ContentStyle"/>, #1577): what the semantics walk reads a layer's texts under, as the
    /// layout measured and the paint drew them. Empty for a frame made without the realizer.</summary>
    internal IReadOnlyList<ContentStyle?> OverlayLooks { get; init; } = Array.Empty<ContentStyle?>();

    /// <summary>Everything Tab visits, in tree order: buttons and fields in one sequence.</summary>
    public IReadOnlyList<FocusStop> FocusStops { get; }

    /// <summary>
    /// Where the topmost modal and open layer of this frame was built, or null when none is shown: the
    /// focus a modal layer holds (#1066), which the web's focus trap finds as the last layer marked
    /// <c>data-eq-trap</c>. A layer opened from inside it, a menu in a dialog, is built under it, so its
    /// stops are the trap's too; a toast queued by the page is not. Gated on modal and open exactly as
    /// the semantics walk announces a dialog.
    /// </summary>
    internal Element? ModalLayerRoot()
    {
        for (var i = OverlayLayers.Count - 1; i >= 0; i--)
            if (OverlayLayers[i] is { Modal: true, Open: true }) return OverlayRoots[i].Element;
        return null;
    }

    /// <summary>Editable fields, in paint order (topmost last).</summary>
    public IReadOnlyList<TextRegion> TextRegions { get; }

    public LayoutNode Root { get; }
    public IReadOnlyList<HitRegion> HitRegions { get; }

    /// <summary>Hover-reactive regions (Boxes with a Hover diff), in paint order.</summary>
    public IReadOnlyList<HoverRegion> HoverRegions { get; }

    /// <summary>Scrollable viewports, in paint order (topmost last).</summary>
    public IReadOnlyList<ScrollRegion> ScrollRegions { get; }

    /// <summary>The scroll views with somewhere to move that nothing of is on screen: what the focus is brought into
    /// view through, and no pointer reaches (<see cref="FrameRegions.ScrollsOffScreen"/>).</summary>
    internal IReadOnlyList<ScrollRegion> ScrollRegionsOffScreen { get; init; } = Array.Empty<ScrollRegion>();

    /// <summary>The nodes that carry a <see cref="GlobalKey"/>, on screen or not, in the order they were drawn
    /// (<see cref="FrameRegions.Keyed"/>).</summary>
    internal IReadOnlyList<KeyedNode> KeyedNodes { get; init; } = Array.Empty<KeyedNode>();

    /// <summary>Drag-to-dismiss surfaces, in paint order (topmost last).</summary>
    public IReadOnlyList<DragRegion> DragRegions { get; }

    /// <summary>Navigation surfaces (Links), in paint order (topmost last).</summary>
    public IReadOnlyList<LinkRegion> LinkRegions { get; }

    /// <summary>Spec S8 keyboard bindings live in this frame, in mount order (last wins a chord).</summary>
    public IReadOnlyList<ShortcutBinding> Shortcuts { get; }

    /// <summary>True when the frame contains running loop motion — the host keeps scheduling frames
    /// while set (and stops when Reduce Motion statically disables the movement).</summary>
    public bool HasActiveMotion { get; }
}

/// <summary>
/// The NATIVE REALIZER for the shared abstract vocabulary (docs/SHARED-COMPONENTS-PLAN.md): lays a
/// <see cref="VisualNode"/> tree out with the C# flex engine, resolves tokens for the active theme
/// mode, and lowers the result to Photon draw commands. The web realizer lowers the SAME tree to
/// HtmlElement/DOM + CSS.
/// </summary>
public static class PhotonRealizer
{
    public static RealizeResult Realize(
        VisualNode root,
        float viewportWidth,
        float viewportHeight,
        IAppTheme theme,
        // What the person told their system: the mode and the contrast every token resolves with, less
        // motion, and the factor the type grows by. One record and no default, so a frame drawn without
        // stating one does not compile (#499).
        SystemSettings settings,
        DisplayListBuilder builder,
        ITextMeasurer? measurer = null,
        Pressable? focused = null,
        VisualNode? hovered = null,
        // The tree the host keeps across frames (null builds one for this realize alone, calling no
        // lifecycle hook — what a test or a tool laying a tree out once wants).
        BuildOwner? owner = null,
        double timeMs = 0,
        // The host's motion clocks (null = values snap, presences are settled, drags rest). What a
        // node keeps between frames lives on its position in the owner's tree, so a frame realized
        // without an owner starts every node fresh.
        TransitionClock? transitions = null,
        PresenceClock? presences = null,
        DragClock? drags = null,
        Framework.ITextRasterizer? textRasterizer = null,
        TextRasterCache? textCache = null,
        float renderScale = 1f,
        Framework.IIconRasterizer? iconRasterizer = null,
        IconRasterCache? iconCache = null,
        Framework.IImageLoader? imageLoader = null,
        // The pictures the caller keeps decoded from one frame to the next (#3421); null = decoded for this frame alone. The
        // caller ends the frame, with DecodedImageCache.EndFrame, once it drew all it draws: that is when the cache lets go.
        DecodedImageCache? imageCache = null,
        // The host's cache of the tiles its boxes' patterns composite (#1937); null = the shared one.
        PatternTileCache? patternCache = null,
        // The host's cache of the stop textures its opacity masks draw with (#1938); null = the shared one.
        OpacityStopCache? opacityStopCache = null,
        EdgeInsets safeAreaInsets = default,
        // A press lasts a moment and focus lasts until the user says otherwise — both outlive the
        // frame that started them, and `Build` hands back NEW nodes every time. The node is the
        // thing to draw; its POSITION is the thing that survives, and the focus its id, since a
        // linked run is focused without a node of its own. (Tests still pass the focused node alone:
        // with one frame and no rebuild, identity by reference is the same answer.)
        IReadOnlyList<Element>? pressedAt = null,
        int focusedId = 0,
        // The field being edited and where its caret sits. Both live in the HOST, not in the tree:
        // the app owns the text and hands back a new node for every character, so a caret stored in
        // the node would be reborn at the end of the string on every keystroke.
        Element? textAt = null,
        int caretIndex = 0,
        bool caretVisible = true,
        // The selected range inside that field. Zero-length = a caret and nothing more.
        int selectionStart = 0,
        int selectionEnd = 0,
        Density density = Density.Comfortable,
        // The IME composition in flight for the focused field — rendered inline at the caret,
        // underlined, without the value changing (the value only changes on commit).
        string markedText = "",
        // A phone keyboard's composition: a range OF the value, drawn underlined the same way.
        (int Start, int End, string Text)? composing = null,
        // The owning host's node recycler (see LayoutNodePool) — null allocates fresh.
        LayoutNodePool? nodePool = null,
        // Where the hover LIVES across rebuilds — the press's rule, applied to the pointer. A CHAIN,
        // not a single node: CSS :hover matches every ancestor under the pointer, and the native
        // realizer answers the same question the web twin answers.
        IReadOnlyList<Element>? hoveredAt = null,
        // The input shape of a drawing under the pointer, by the id its drawing's position keeps for
        // it: a part of a position, which the chain of positions cannot name (#674).
        int hoveredPart = 0,
        // Where the system's window controls sit under a unified desktop chrome (see
        // LayoutContext.WindowControlsInsets) — zero everywhere else.
        EdgeInsets windowControlsInsets = default,
        // The frame before this one, whose region counts size this frame's lists (FrameRegions).
        RealizeResult? sizedLike = null,
        // A frame its caller has DISCARDED, whose region lists this frame empties and fills instead of allocating
        // its own (FrameRegions.Reuse, #2008). Never a frame anything still reads: its lists change under it.
        RealizeResult? discarded = null,
        // Whether every component builds in this frame, or only the ones a SetState marked: the
        // HOST decides, because only it knows whether something it did since the last frame (input,
        // an invalidation) changed what a build would read.
        bool rebuildAll = true,
        // Where layout says what it decided that the developer did not write (LayoutContext.Log).
        Action<string>? log = null,
        // What hears that the keyboard came to a code surface or a sheet, or left it, handed the surface's OnChanged: the
        // HOST, which asks for the frame that shows it. Null calls the handler and asks for nothing.
        Action<Action?>? surfaceChanged = null,
        // How far the host draws the screen above where it is laid out, for a field to clear the keyboard: the part
        // of the layout in sight starts there.
        float lift = 0,
        // The host's flights (#1561): a Hero of a tree realized without them is its child, in place.
        HeroClock? heroes = null,
        // Where the caret stands when a wrap gives its index two places: at the end of the line above.
        bool caretUpstream = false,
        // Whether the caret moved since the last frame, which a field of several lines scrolls to.
        bool caretMoved = false,
        // How much of the window, below the height the tree is laid out in, something of the system's covers: a phone's
        // keyboard. What overflows into it is drawn there, and shows as the keyboard goes.
        float covered = 0)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var (mode, contrast, reducedMotion, typeScale) =
            (settings.Mode, settings.Contrast, settings.ReducedMotion, settings.TypeScale);
        var context = new LayoutContext(theme, measurer ?? ApproximateTextMeasurer.Instance, typeScale,
            density, reducedMotion, mode)
        {
            Pool = nodePool,
            // The HOST's cutouts. Zero on a desktop window, and the shell's real numbers on a phone
            // — the tree is the same either way, which is the point of the node.
            SafeAreaInsets = safeAreaInsets,
            WindowControlsInsets = windowControlsInsets,
            Transitions = transitions,
            Presences = presences,
            TimeMs = timeMs,
            Drags = drags,
            Log = log,
        };
        transitions?.BeginFrame();
        presences?.BeginFrame(timeMs);
        drags?.BeginFrame();
        heroes?.BeginFrame(reducedMotion, timeMs);
        // The BASE layer is the page's body: an auto-sized root stretches to the real containing
        // block — the window — the way a CSS block does, and ONLY in width: block height hugs
        // (pages grow downward; a full-height page asks for Height = Fill). Overlay layers below
        // keep shrink-to-fit on both axes (position:fixed semantics), which is what lets a
        // dropdown panel hug its options while the page behind it still fills the viewport.
        //
        // The tree BUILDS first, and the layout measures what it built (docs/ELEMENT-TREE-PLAN.md, 3.2).
        var builds = owner ?? new ComponentBoundary().StructuralOwner();
        var rootElement = builds.Build(root, context.Components, viewportWidth, rebuildAll);
        // What the host holds this frame, one for the page and every layer over it, read by both walks (#2569):
        // the measure for a box a state sizes, the paint for every box.
        var held = new FrameInput
        {
            Density = density,
            PressedAt = pressedAt,
            Focused = focused,
            FocusedId = focusedId,
            Hovered = hovered,
            HoveredAt = hoveredAt,
            HoveredPart = hoveredPart,
            TextAt = textAt,
            CaretIndex = caretIndex,
            CaretVisible = caretVisible,
            CaretUpstream = caretUpstream,
            CaretMoved = caretMoved,
            SelectionStart = selectionStart,
            SelectionEnd = selectionEnd,
            MarkedText = markedText,
            Composing = composing,
            Window = new Rect(0, 0, viewportWidth, viewportHeight),
            // An InView reports in a tree that is drawn again, as a lifecycle hook runs: a callback that
            // sets state for a tree laid out once would set it for nobody.
            ReportsInView = builds.Live,
        };
        var pageScope = new PressScope(held);
        context.States = pageScope;
        var layout = LayoutEngine.Layout(root, viewportWidth, viewportHeight, context,
            rootStretch: StretchKind.Block, rootElement: rootElement);

        var regions = discarded?.Regions?.Reuse() ?? new FrameRegions(sizedLike);
        regions.SurfaceChanged = surfaceChanged;
        var motion = new MotionScope(timeMs, reducedMotion)
        {
            Presences = presences,
            Transitions = transitions,
            Heroes = heroes,
            ViewportW = viewportWidth,
            ViewportH = viewportHeight,
            InSight = new Rect(0, lift, viewportWidth, viewportHeight),
            TextMeasurer = context.Measurer,
            TextRasterizer = textRasterizer,
            TextCache = textCache,
            ImageLoader = imageLoader,
            ImageCache = imageCache,
            RenderScale = renderScale,
            TypeScale = typeScale,
            IconRasterizer = iconRasterizer,
            IconCache = iconCache,
            PatternCache = patternCache,
            StopCache = opacityStopCache,
            // Whatever the host drew the frame under (its render scale), before anything of the tree.
            Root = builder.CurrentTransform,
            Surface = builder.CurrentTransform.TransformBounds(new Rect(0, lift, viewportWidth, viewportHeight + covered)),
        };
        var overlays = new List<QueuedLayer>();
        var input = new InputSink(regions);
        EmitVisitor.Shared.Emit(new EmitState(layout, input, pageScope,
            theme, mode, contrast, builder, motion, overlays));

        // Overlay pass (Phase C): each queued layer lays out against the VIEWPORT and paints ABOVE
        // the page (painter's order); its hit regions register after the page's, so the topmost-
        // last-wins dispatch routes taps to the layer — a full-viewport scrim Pressable in the
        // layer blocks (and optionally handles) everything behind it.
        var overlayRoots = new List<LayoutNode>();
        var realizedLayers = new List<Overlay>();
        var layerLooks = new List<ContentStyle?>();
        for (var i = 0; i < overlays.Count; i++)
        {
            // A CLOSED layer is realized NOWHERE — no pixels, no hit region, no focus stop, no
            // semantic node. That is the state the web expresses with `visibility: hidden`, and
            // Photon used to express as nothing at all: `Open` was read by no native reader, so a
            // dismissed dialog kept painting at full opacity, kept eating taps, kept its Tab stop
            // and was still read out (#252). Motion gates it because Motion is what makes `Open`
            // mean anything — without one the layer is shown and hidden by being built or not, and
            // the web ignores the flag for the same reason.
            //
            // A layer is found again by its Overlay's position, which holds it in a slot of its own,
            // so skipping a closed one moves nothing after it: the dialog under a closing toast
            // keeps its focus, its press state and its presence snapshots. When layers were named
            // `ov{i}` by their place in this queue, the index had to stay for that (#976).
            var queued = overlays[i];
            input.Targets.Scrim = queued.Scrim;
            input.Targets.LetsThrough = queued is { Layer.Modal: false, Panel: null };
            // What a surface offers and explains is laid out already, with the surface: it is only drawn here (#1024).
            if (queued.Offers is { } offers)
            {
                EmitVisitor.Shared.EmitOffers(offers, queued);
                continue;
            }
            var layer = queued.Layer!;
            if (layer is { Motion: not null, Open: false }) continue;
            // Shown, so its deferred slot builds now, just before the layer is laid out against it.
            // Every node the layout measured has a position, so a layer without one is the engine
            // gone wrong: built here it would be a tree of fresh instances every frame, silently.
            var layerElement = (queued.Holder ?? throw new InvalidOperationException(
                    $"Overlay layer {i} of this frame has no position to build in."))
                .ShowDeferred(layer.Child);
            // The layer's states, measured and painted alike: its header's scroll and collapse, and its control's states,
            // are where it was queued.
            var layerScope = new PressScope(held) { InScrolledHeader = queued.InScrolledHeader, CollapseFraction = queued.CollapseFraction };
            layerScope.Leave(queued.States);
            context.States = layerScope;
            // Under the look where the layer was queued (#1577), measured and painted alike.
            var overlayLayout = LayoutEngine.Layout(layer.Child, viewportWidth, viewportHeight,
                context, rootElement: layerElement, around: queued.Content);
            // An anchored panel goes where it has room, as the web's runtime puts it (#1933, #2696): its size is known
            // only now. Cut to that room it scrolls, under what scrolls inside it, so its region comes first.
            var placed = queued.Panel?.In(overlayLayout, viewportWidth, viewportHeight);
            overlayRoots.Add(overlayLayout);
            var panelFrom = input.Mark;
            var firstStop = input.StopCount;
            if (placed?.Scroll is { } scroll) input.Add(scroll);
            realizedLayers.Add(layer);
            layerLooks.Add(queued.Content);
            // The UNCLIPPED sink: a layer lays out against the viewport, not inside whatever the
            // page happens to be scrolling. It stands in the focus tree where its node was queued, and a modal, open
            // one is a closed-loop scope there, kept at its position (#1897): the focus walk stays inside the topmost.
            var layerInput = input.WithFocus(queued.FocusChain);
            if (layer is { Modal: true, Open: true } && NodeStates.For<FocusNodeState>(queued.Holder) is { } layerFocus)
            {
                layerInput = layerInput.WithFocusNodes(layerFocus.LayerWithin(layerInput.FocusNodes));
            }
            // A modal layer takes the pointer over the whole window, whatever it holds.
            var takesAll = layer is { Modal: true, Open: true } && queued.Panel is null;
            if (takesAll)
            {
                input.EnterTarget(new Rect(0, 0, viewportWidth, viewportHeight), layer, queued.Holder, builder.CommandCount);
                input.Targets.Answers();
            }
            EmitVisitor.Shared.Emit(new EmitState(overlayLayout, layerInput, layerScope,
                theme, mode, contrast, builder, motion, overlays) { Content = queued.Content, Section = layerElement.ThemeAbove() ?? theme });
            if (takesAll) input.Targets.Leave(builder.CommandCount);
            // What an editable combobox's list says, ONE mark a frame, read from the layer's layout (#1088).
            if (queued.Combo is { } combo) input.Add(combo.Mark(overlayLayout));
            // The panel is the web's element, which takes a press where no control of it does (#989): its box, where
            // the layer's hit regions end, so a control the page shows over it is still the page's, and where its own
            // fields, links, code surfaces and sheets begin, which take the press and the pointer as they do on the web.
            if (placed is { Panel.Element: { } panelAt } shown)
            {
                input.Add(new PanelLayer(shown.Bounds, panelAt, input.HitCount, panelFrom, Row: shown.Row));
                // Scrolled, with nothing in it that takes the keyboard, the panel is a Tab stop, as a scroll view is
                // (#2433). A list's is not: the keyboard walks it from the anchor, and the row it is on is shown.
                if (shown.Scroll is { } own && queued.Panel is { Lists: false } && !input.HoldsStop(own.Element, firstStop))
                    layerInput.Add(new FocusStop(own.Element.Id, own.Element, null, null, shown.Bounds, Scroller: own));
            }
        }

        // The frame's end, for the tree: what a layer did not show this frame leaves it, and what
        // left unmounts before what arrived mounts. BEFORE the exits: a presence leaves either during
        // the build (its parent stopped building it) or here (its layer was not shown), and either
        // way its last paint becomes an exit stamped with this frame's time, so a layer that closed
        // in this frame fades from this frame, not from the next.
        builds.EndFrame();

        // The commit is whole: every Hero that leaves has left, and every one that arrives is drawn (#1561).
        heroes?.Commit(builder, context, motion, timeMs);

        // Mid-flight exits replay here, ABOVE everything (departed layers were topmost), as pixels
        // only — no hit regions, input passes through immediately.
        if (presences != null)
        {
            foreach (var exit in presences.ActiveExits(timeMs, reducedMotion))
            {
                // The drop is handed to the replay in DEVICE units instead of being pushed as a
                // transform. Pushing it made the recorded commands compose with the whole current
                // transform — root scale included, which they already carry — so on a retina screen
                // a closing dialog jumped down and right for one frame before it faded.
                var offset = exit.Drop != 0
                    ? Matrix2D.Translation(0, exit.Drop * renderScale)
                    : Matrix2D.Identity;
                builder.PushLayer(exit.Alpha);
                builder.DrawPicture(exit.Picture, offset);
                builder.PopLayer();
            }
        }
        // What flies goes over all of it, the layers and what is leaving included.
        heroes?.DrawFlights(builder, context, timeMs);
        return new RealizeResult(layout, regions.Hits,
            motion.Active || heroes is { AnyActive: true } || transitions is { AnyActive: true } || presences is { AnyActive: true }
                || drags is { AnyActive: true },
            regions.Hovers, regions.Scrolls, regions.Drags, regions.Links, regions.Shortcuts,
            regions.Texts, regions.Stops, regions.Codes, overlayRoots,
            realizedLayers, regions.Sheets, regions.Cursors, regions.Canvases, regions.Tables)
        {
            // Set here rather than through the constructor: the mark is INTERNAL (it holds a node
            // of this frame), and a public constructor cannot take one. The public shape is
            // unchanged, which is also what every existing caller wants.
            LiveRegions = regions.LivesOrEmpty,
            TransformedRegions = regions.TransformedOrEmpty,
            ScrollRegionsOffScreen = regions.ScrollsOffScreenOrEmpty,
            KeyedNodes = regions.KeyedOrEmpty,
            PanelLayers = regions.PanelsOrEmpty,
            ContextRegions = regions.ContextsOrEmpty,
            DropRegions = regions.DropsOrEmpty,
            ApartStops = regions.ApartOrEmpty,
            PointerTargets = regions.Pointer.Entries,
            SortRegions = regions.SortsOrEmpty,
            OverlayLooks = layerLooks,
            FocusChains = regions.ChainsOrEmpty,
            Regions = regions,
        };
    }
}
