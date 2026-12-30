using System.Linq;

using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What DOM the server writes for each word of the vocabulary — the web realizer's dispatch, moved
/// off a switch with a default arm and onto the visitor the compiler checks.
/// </summary>
internal sealed partial class WebLoweringVisitor(
    ComponentContext context, FontlessMeasurer measurer, ElementFrame? frame = null, RenderChannels? channels = null)
    : IVisualNodeVisitor<bool?, HtmlElement?>
{
    /// <summary>What this render collects and reads (#1404): the expansion scope, the gradient and face
    /// sinks and the link policy. Null for a lowering with no render around it, which collects nothing.</summary>
    private readonly RenderChannels? _channels = channels;

    /// <summary>The theme and type scale this lowering runs against — fixed for the pass.</summary>
    // Not readonly: a subtree under an InFlow drawn without positions builds with an in-flow copy.
    private ComponentContext _context = context;

    /// <summary>The context's measurer, which answers 0 and counts: how <see cref="Visit(UiComponent, bool?)"/>
    /// learns that a component was built on widths nobody measured.</summary>
    private readonly FontlessMeasurer _measurer = measurer;

    /// <summary>The frame of a live element tree this lowering walks, or null for a tree drawn once:
    /// with one, a component is lowered from what its position built and a layer is shown to the
    /// owner before it lowers (<see cref="ElementFrame"/>). Set aside, not replaced, for a subtree
    /// the tree does not hold: an adaptive node's arm other than the one it resolved.</summary>
    private ElementFrame? _frame = frame;


    /// <summary>
    /// The states this subtree is being DRAWN as, if any.
    /// <para>
    /// It was an <c>AsyncLocal</c> for as long as the realizer was a static class: SSR renders
    /// concurrent requests, and a static field would have leaked one page's preview into another's.
    /// The visitor is built once per lowering, so the instance IS that scope and a plain field is
    /// the whole of it — the mechanism the language already had, where the ceremony used to be.
    /// </para>
    /// </summary>
    private SimulatedState _simulated;

    /// <summary>The rule of the container a component stands in, while it builds: what it builds may
    /// be an AdaptiveNode, whose arms are that container's to place (see <see cref="Place"/>).</summary>
    private Func<VisualNode, HtmlElement?>? _placing;

    /// <summary>
    /// The direction the element being lowered reads in, as the browser will read it from the nearest
    /// <c>dir</c> above it: the UI culture's at the root (what <c>&lt;html dir&gt;</c> is written from), the
    /// <see cref="Directionality"/>'s under one, and left to right under a host that writes
    /// <c>dir="ltr"</c> on itself. It is the three sources the markup is written from, tracked while they
    /// are written, so a handler the server DECLARES (an arrow key) names the direction the browser's
    /// own handler reads at the key (<see cref="ReadAs"/>).
    /// <para>
    /// A field of the visitor and not of a component's context: one visitor lowers the whole tree, a
    /// component's build is lowered inside the call that expanded it, and a partial render lowers from
    /// the root again, so it survives a component boundary the way <see cref="_inControl"/> does.
    /// </para>
    /// </summary>
    private TextDirection _direction = context.TextDirection;

    /// <summary>
    /// Lowers what follows as read in <paramref name="direction"/>, until the scope is disposed and the
    /// outer direction is back (the same save-and-restore <see cref="_simulated"/> has).
    /// </summary>
    private ReadingScope ReadAs(TextDirection direction)
    {
        var outer = _direction;
        _direction = direction;
        return new ReadingScope(this, outer);
    }

    /// <summary>Puts <see cref="_direction"/> back to what it was when <see cref="ReadAs"/> was called.</summary>
    private readonly struct ReadingScope(WebLoweringVisitor visitor, TextDirection outer) : IDisposable
    {
        public void Dispose() => visitor._direction = outer;
    }

    /// <summary>
    /// The theme in effect where the node being lowered stands: the app's at the root, and the nearest
    /// <see cref="Theme"/>'s under one. What the markup picks for itself comes from it: a field's ink, a caret's, a
    /// pattern's tint (#2310, #2311), and where a section needs a scope of its own for its faces (#2300), its spacing
    /// (#2448) and its colours (<see cref="Scope"/>). A field of the visitor for the reason <see cref="_direction"/> is,
    /// and set with a frame and without one: a position answers its theme from the tree, and the markup is this walk's
    /// to write.
    /// </summary>
    private IAppTheme _section = context.Theme;

    /// <summary>
    /// True while a box above the node being lowered has a foreground at rest, a simulated state's included: what names
    /// no colour inherits it, across a section's edge too, as Photon hands it down, so a section below writes no ink of
    /// its own (<see cref="ScopeWhereColorsDiffer"/>). CSS tells no inherited foreground from the page's ink, so the walk
    /// carries it. Set around a box's child and restored after it, as <see cref="_content"/> is.
    /// </summary>
    private bool _underForeground;

    /// <summary>The faces <paramref name="theme"/> sets text and code in, by the names a page can spell.</summary>
    private static (string? Text, string? Mono) FacesOf(IAppTheme theme) =>
        (FaceName.Usable(theme.TextFamily?.Name), FaceName.Usable(theme.MonoFamily?.Name));

    /// <summary>True while the nearest control is DISABLED: its boxes write no hover, focus or press,
    /// pictured or real, so neither a picture nor a control around it reaches them (#508, #2602).</summary>
    private bool _inDisabledControl;

    /// <summary>True while the subtree of an enabled control is lowered under a <see cref="Simulated"/>
    /// node: a control nested in it is another control, and the picture's press and focus stop at it,
    /// as the real ones do (#616). A <see cref="Simulated"/> node starts it over.</summary>
    private bool _inControl;

    /// <summary>True while the nearest control around the box being lowered is ENABLED: its hover is
    /// then the control's (#614).</summary>
    private bool _inEnabledControl;

    /// <summary>True while the nearest control is a <see cref="Control"/>, a control of several nodes: its boxes
    /// write the node families (#2602).</summary>
    private bool _inControlNode;

    /// <summary>How many <see cref="Primitives.Control"/>s stand above the node being lowered, pressables not counted:
    /// which control's populated diff a box follows (#3010, <see cref="StyleSink.PopulatedControl"/>). Zero is outside
    /// every one, where the diff never applies.</summary>
    private int _controlDepth;

    /// <summary>True under a box whose states change the type it hands down (<see cref="BoxStyle.Content"/>, #3010): a
    /// text or an entry that states no type of its own inherits it, so a state's rule on the box reaches it.</summary>
    private bool _typeInherited;

    /// <summary>The look the boxes above the node being lowered state, each laid over the one around it
    /// (<see cref="BoxStyle.Content"/>, <see cref="ContentStyle.Merge"/>, #1577): what a <see cref="Text"/>
    /// or an <see cref="Icon"/> that names none of its own is lowered in. Set around a box's child
    /// (<see cref="LowerBox"/>) and restored after it. A text is lowered with the role it resolved, as if
    /// it had named it, rather than leaving the type to CSS inheritance: a line limit and an icon's size
    /// are not inherited properties, and two mechanisms answering one question is how targets drift.</summary>
    private ContentStyle? _content;

    /// <summary>Which nameable each <see cref="LabelPart"/> and <see cref="DescriptionPart"/> reaches, settled as this
    /// walk unwinds (#1916): every node takes a mark before its subtree and settles after it, in <see cref="Lower(VisualNode, bool?)"/>.</summary>
    private readonly NamingParts _naming = new();

    /// <summary>This node's place in the tree, as the browser's lowering spells it (<see cref="LoweringPath"/>): a
    /// table scopes its cells' ids by it (#1115). Each container steps down by the browser's segment for the same
    /// child, through <see cref="Lower(VisualNode, bool?, string)"/> or <see cref="At{T}"/>.</summary>
    private string _path = LoweringPath.RootOf(frame?.Tree ?? 0);

    /// <summary><paramref name="node"/> lowered one step down the tree, at <paramref name="segment"/>.</summary>
    private HtmlElement? Lower(VisualNode node, bool? horizontalAxis, string segment) =>
        At(segment, () => Lower(node, horizontalAxis));

    /// <summary><paramref name="lower"/> run one step down the tree, at <paramref name="segment"/>: a container that
    /// places its child through a rule of its own, which lowers it where it stands.</summary>
    private T At<T>(string segment, Func<T> lower)
    {
        var parent = _path;
        _path = LoweringPath.Below(parent, segment);
        try
        {
            return lower();
        }
        finally
        {
            _path = parent;
        }
    }

    /// <summary>
    /// The single dispatch every node passes through — and therefore the one place the design-mode
    /// origin is attached, once, rather than in each of the branches below.
    /// <para>
    /// <see cref="VisualNode.Origin"/> is set only by a design-mode compilation, so in every shipped
    /// build this is one null check per node and the DOM is byte-identical. It has to stay the exact
    /// twin of the same step in <c>lowering/walk.ts</c>: the two producers render the same tree on either
    /// side of hydration, and one attribute of disagreement is a diverged subtree.
    /// </para>
    /// </summary>
    internal HtmlElement? Lower(VisualNode node, bool? horizontalAxis)
    {
        if (_placing is { } rule)
        {
            if (node is AdaptiveNode adaptive)
            {
                _placing = null;
                return PlaceArms(adaptive, rule);
            }
            if (node is not UiComponent) _placing = null;
        }
        var mark = _naming.Begin();
        var lowered = InSlot(node, () => Decorate(node, node.Accept(this, horizontalAxis)));
        if (lowered is not null) Settle(node, lowered, mark);
        return lowered;
    }

    /// <summary>
    /// What <paramref name="node"/> is to the parts lowered under it (#1916, TS twin: <c>settleParts</c>): a part waits for
    /// the nameable it reaches; a container that names itself, or a nameable control, takes the parts inside it; a layer
    /// that is no dialog drops them; anything else hands them the one candidate control it holds, or leaves them to the
    /// node above. An anchored panel is settled where it is built (<see cref="BuildAnchorPanel"/>), since it is no node.
    /// </summary>
    private void Settle(VisualNode node, HtmlElement lowered, NamingParts.Mark mark)
    {
        switch (node)
        {
            case LabelPart part:
                _naming.Part(mark, describes: false, lowered, $"eq-label-{LoweringPath.Scope(_path)}", part.NamesContainer);
                break;
            case DescriptionPart:
                _naming.Part(mark, describes: true, lowered, $"eq-desc-{LoweringPath.Scope(_path)}", containerOnly: false);
                break;
            case Group or LiveRegion:
                _naming.Container(mark, lowered);
                break;
            case Overlay { Modal: true, Open: true }:
                _naming.Container(mark, lowered);
                break;
            case Overlay:
                _naming.Boundary(mark);
                break;
            case TextEntry entry:
                _naming.Control(mark, TextControlIn(lowered) ?? lowered, named: entry.Label is { Length: > 0 });
                break;
            case Pressable { Role: PressableRole.Checkbox or PressableRole.Radio or PressableRole.Switch } pressable:
                _naming.Control(mark, lowered, named: pressable.Label is { Length: > 0 });
                break;
            case Adjustable { Role: AdjustableRole.Radiogroup } group:
                // A radio group is named as a field is, by the one part beside it, its heading (#1607).
                _naming.Control(mark, lowered, named: group.Label is { Length: > 0 });
                break;
            // A combobox: the trigger a listbox hangs from, whose element took the role when the anchored node was
            // lowered (#2061). A text entry at the anchor is named through the entry, and is a control already.
            case Anchored { PanelRole: AnchorPanelRole.Listbox, Anchor: Pressable trigger }
                when ComboboxIn(lowered) is { } combobox:
                _naming.Control(mark, combobox, named: trigger.Label is { Length: > 0 });
                break;
            default:
                _naming.Other(mark, node.NodeKind);
                break;
        }
    }

    /// <summary>
    /// Writes <paramref name="node"/>'s key on <paramref name="element"/>, where the browser's reconciler matches it
    /// among its siblings (TS twin: <c>carryKey</c>). A container that lowers a child inside an element of its own writes
    /// the CHILD's key on that element with it, never the key it finds on what the child lowered to: a component's build
    /// may key its own root, and that key names it to nobody outside, repeats in every instance, and changes when the
    /// component is lowered alone (#2566).
    /// </summary>
    private static void CarryKey(VisualNode node, HtmlElement element)
    {
        if (node.Key is { Length: > 0 } key) element.Key = key;
    }

    /// <summary>
    /// What the funnel writes on the element a node lowered to. A method of its own, apart from the
    /// dispatch, for the one place that builds a node's element without dispatching the node: a
    /// container placing an AdaptiveNode's arms itself (<see cref="Place"/>), whose wrapper is still
    /// that node's element and still carries its key, its bookmark and its origin.
    /// </summary>
    private HtmlElement? Decorate(VisualNode node, HtmlElement? lowered)
    {
        // A node's Key is its identity among siblings — the same one property the element engine both
        // targets share matches a list's children by (NodeElement.UpdateKeyed) — and here it becomes
        // the reconciler's key, so a keyed row that moved
        // from the third position to the first is a MOVED row, not a rewritten one. Written in the
        // funnel because it belongs to every node; SSR emits no attribute for it, so the DOM is
        // unchanged and the twin in lowering/walk.ts writes exactly the same field.
        if (lowered is not null) CarryKey(node, lowered);

        // The one funnel every node passes through, which is where a property that belongs to ALL
        // of them has to be written — an in-page link may point at any node, not at a chosen few.
        if (lowered is not null && node.Bookmark is { Length: > 0 } bookmark)
        {
            lowered.Id = bookmark;
            // ROOM TO LAND. A browser scrolls a target to the very top, so under a pinned header
            // the anchor arrives hidden behind it — the link "works" and still looks broken, which
            // is the more expensive bug of the two. The offset is a variable the pinned itself
            // publishes (see the runtime's pinned measurement), never a number the author repeats:
            // one page here has a 60dp nav and another a 56dp topbar, and neither states either.
            lowered.Style ??= new HtmlStyle();
            lowered.Style.ScrollMarginTop = "var(--eq-anchor-offset, 0px)";
        }

        if (lowered is not null && node.Origin is { Length: > 0 } origin)
        {
            // DataAttributes and not RawAttributes: RawAttributes lives on RealizedElement (it exists
            // so SVG can emit viewBox/d verbatim), and not every lowered node is one. DataAttributes
            // is on HtmlElement itself and prefixes `data-`, so this reaches every node there is.
            var data = lowered.DataAttributes ??= new Dictionary<string, string>();
            data["eq-origin"] = origin;
            if (node.OriginLabel is { Length: > 0 } label) data["eq-component"] = label;
        }
        return lowered;
    }

    // ---- containers and layout ----------------------------------------------------------------

    public HtmlElement? Visit(Box box, bool? horizontalAxis) => LowerBox(box);

    // Row and Column were ONE arm (`FlexNode flex =>`), because a flex container is a flex
    // container whichever way it runs. They are two methods and one helper now: the vocabulary has
    // two words, so the visitor has two doors, and what they mean is still written once.
    public HtmlElement? Visit(Row row, bool? horizontalAxis) => LowerFlex(row);

    public HtmlElement? Visit(Column column, bool? horizontalAxis) => LowerFlex(column);

    public HtmlElement? Visit(Stack stack, bool? horizontalAxis) => LowerStack(stack);

    public HtmlElement? Visit(Grid grid, bool? horizontalAxis) => LowerGrid(grid);

    // Reached from a parent with no rule of its own for a direct child — its arms are lowered as it
    // was asked to be, on the same axis. A flex, a grid and a stack place the arms themselves.
    public HtmlElement? Visit(AdaptiveNode adaptive, bool? horizontalAxis) =>
        LowerAdaptive(adaptive, arm => Lower(arm, horizontalAxis));

    public HtmlElement? Visit(Pinned pinned, bool? horizontalAxis) => LowerPinned(pinned);

    public HtmlElement? Visit(SafeArea safeArea, bool? horizontalAxis) => LowerSafeArea(safeArea);

    public HtmlElement? Visit(Anchored anchored, bool? horizontalAxis) => LowerAnchored(anchored);

    public HtmlElement? Visit(ScrollView scroll, bool? horizontalAxis) => LowerScrollView(scroll, horizontalAxis);

    public HtmlElement? Visit(Overlay overlay, bool? horizontalAxis) => LowerOverlay(overlay);

    /// <summary>A Positioned outside a Stack has no anchor frame — degrade to its child (parity
    /// with native).</summary>
    public HtmlElement? Visit(Positioned positioned, bool? horizontalAxis) =>
        Lower(positioned.Child, horizontalAxis, LoweringPath.Child);

    public HtmlElement? Visit(Flexible flexible, bool? horizontalAxis) =>
        LowerFlexible(flexible, horizontalAxis);

    public HtmlElement? Visit(Spacer spacer, bool? horizontalAxis) => LowerSpacer(spacer, horizontalAxis);

    // ---- text and the editable surfaces ---------------------------------------------------------

    public HtmlElement? Visit(Text text, bool? horizontalAxis) => LowerText(text);

    public HtmlElement? Visit(TextEntry entry, bool? horizontalAxis) => LowerTextEntry(entry);

    public HtmlElement? Visit(SheetSurface sheet, bool? horizontalAxis) =>
        LowerSheetSurface(sheet, horizontalAxis);

    /// <summary>
    /// An editable code surface, written the way the client builds it (see
    /// <see cref="LowerCodeSurface"/>). It was the one node this realizer did not write at all, and
    /// for a reason measured on a running page: its geometry is text geometry, the server has no
    /// font to measure with, and hydration adopted the zeros it was built on. The component that
    /// measured is now marked for the client to draw again, so the arm can write the code.
    /// </summary>
    public HtmlElement? Visit(CodeSurface code, bool? horizontalAxis) => LowerCodeSurface(code);

    // ---- graphics --------------------------------------------------------------------------------

    public HtmlElement? Visit(Icon icon, bool? horizontalAxis) => LowerIcon(icon);

    public HtmlElement? Visit(Vector vector, bool? horizontalAxis) => LowerVector(vector);

    public HtmlElement? Visit(Drawing drawing, bool? horizontalAxis) => LowerDrawing(drawing);

    public HtmlElement? Visit(Canvas canvas, bool? horizontalAxis) => LowerCanvas(canvas);

    /// <summary>
    /// A builder's box, written EMPTY: the server has no box to measure, and a guess would draw a child
    /// the browser then replaces. The browser's first lowering writes the same box, so hydration adopts
    /// it; the browser then measures the room the box is given and builds the child into it.
    /// </summary>
    public HtmlElement? Visit(LayoutBuilder builder, bool? horizontalAxis) => LowerBox(UnbuiltBuilder);

    /// <summary>
    /// A value that moves (#1559): the server draws the child built for the value the node appears at, in a
    /// wrapper that draws no box, and the browser adopts it and moves on from there.
    /// </summary>
    public HtmlElement? Visit(AnimatedBuilder node, bool? horizontalAxis) => LowerAnimated(node, horizontalAxis);

    /// <summary>A Hero is its child: nothing marks it, and the browser keeps what a flight needs (#1561).</summary>
    public HtmlElement? Visit(Hero node, bool? horizontalAxis) => Lower(node.Child, horizontalAxis, LoweringPath.Child);

    /// <summary>A Hero's picture exists while a flight lasts, and the server flies none: nothing is drawn (#1561).</summary>
    public HtmlElement? Visit(HeroPicture node, bool? horizontalAxis) => null;

    /// <summary>A builder's box with nothing built in it: a box that fills on both axes.</summary>
    private static readonly Box UnbuiltBuilder = new(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill });

    /// <summary>
    /// A custom layout's box, with every child the server can write already in it: each in a wrapper at the box's
    /// origin, and the box hidden until the browser runs the delegate and places them (#1556). The browser's first
    /// lowering writes the same markup, so hydration adopts the children and their server data.
    /// </summary>
    public HtmlElement? Visit(CustomMultiChildLayout layout, bool? horizontalAxis) => LowerCustomLayout(layout.Children);

    /// <inheritdoc cref="Visit(CustomMultiChildLayout, bool?)"/>
    public HtmlElement? Visit(CustomSingleChildLayout layout, bool? horizontalAxis) => LowerCustomLayout([layout.LaidOutChild]);

    /// <summary>Outside a custom layout an id says nothing, and the node is its child's.</summary>
    public HtmlElement? Visit(LayoutId id, bool? horizontalAxis) => Lower(id.Child, horizontalAxis, LoweringPath.Child);

    public HtmlElement? Visit(Spinner spinner, bool? horizontalAxis) => LowerSpinner(spinner);

    public HtmlElement? Visit(Primitives.Image image, bool? horizontalAxis) => LowerImage(image, horizontalAxis);

    public HtmlElement? Visit(CameraPreview camera, bool? horizontalAxis) => LowerCameraPreview(camera);

    public HtmlElement? Visit(WebFrame frame, bool? horizontalAxis) => LowerWebFrame(frame);

    // ---- interaction and motion -------------------------------------------------------------------

    public HtmlElement? Visit(Pressable pressable, bool? horizontalAxis) => LowerPressable(pressable);

    public HtmlElement? Visit(Link link, bool? horizontalAxis) => LowerLink(link);

    public HtmlElement? Visit(Hoverable hoverable, bool? horizontalAxis) => LowerHoverable(hoverable);

    public HtmlElement? Visit(DropTarget target, bool? horizontalAxis) => LowerDropTarget(target);
    public HtmlElement? Visit(ContextTarget target, bool? horizontalAxis) => LowerContextTarget(target);

    public HtmlElement? Visit(Listener listener, bool? horizontalAxis) => LowerListener(listener);

    public HtmlElement? Visit(RawGestureDetector detector, bool? horizontalAxis) => LowerRawGestureDetector(detector);

    public HtmlElement? Visit(Focus focus, bool? horizontalAxis) => LowerFocus(focus);

    public HtmlElement? Visit(FocusScope scope, bool? horizontalAxis) => LowerFocusScope(scope);

    public HtmlElement? Visit(Sortable sortable, bool? horizontalAxis) => LowerSortable(sortable, horizontalAxis);

    public HtmlElement? Visit(SortableItem item, bool? horizontalAxis) => LowerSortableItem(item, horizontalAxis);

    public HtmlElement? Visit(DropZone zone, bool? horizontalAxis) => LowerDropZone(zone, horizontalAxis);

    public HtmlElement? Visit(DragItem item, bool? horizontalAxis) => LowerDragItem(item, horizontalAxis);

    public HtmlElement? Visit(Adjustable adjustable, bool? horizontalAxis) => LowerAdjustable(adjustable);

    public HtmlElement? Visit(Progress progress, bool? horizontalAxis) => LowerProgress(progress);

    public HtmlElement? Visit(LiveRegion live, bool? horizontalAxis) => LowerLiveRegion(live);

    public HtmlElement? Visit(Group group, bool? horizontalAxis) => LowerGroup(group);

    public HtmlElement? Visit(Control control, bool? horizontalAxis) => LowerControl(control, horizontalAxis);

    public HtmlElement? Visit(MergeSemantics merge, bool? horizontalAxis) => LowerMergeSemantics(merge);

    public HtmlElement? Visit(ExcludeSemantics exclude, bool? horizontalAxis) => LowerExcludeSemantics(exclude);

    public HtmlElement? Visit(LabelPart part, bool? horizontalAxis) => LowerPart(part);

    public HtmlElement? Visit(DescriptionPart part, bool? horizontalAxis) => LowerPart(part);

    public HtmlElement? Visit(Semantics part, bool? horizontalAxis) => LowerSemantics(part);

    public HtmlElement? Visit(Navigable navigable, bool? horizontalAxis) => LowerNavigable(navigable);

    public HtmlElement? Visit(Shortcut shortcut, bool? horizontalAxis) =>
        LowerShortcut(shortcut, horizontalAxis);

    public HtmlElement? Visit(Draggable draggable, bool? horizontalAxis) =>
        LowerDraggable(draggable, horizontalAxis);

    public HtmlElement? Visit(DragDismiss drag, bool? horizontalAxis) =>
        LowerDragDismiss(drag, horizontalAxis);

    public HtmlElement? Visit(Presence presence, bool? horizontalAxis) =>
        LowerPresence(presence, horizontalAxis);

    public HtmlElement? Visit(LoopMotion motion, bool? horizontalAxis) => LowerLoopMotion(motion);

    public HtmlElement? Visit(InView inView, bool? horizontalAxis) => LowerInView(inView, horizontalAxis);

    public HtmlElement? Visit(Measured measured, bool? horizontalAxis) => LowerMeasured(measured);

    public HtmlElement? Visit(InFlow inFlow, bool? horizontalAxis) => LowerInFlow(inFlow, horizontalAxis);

    /// <summary>
    /// A value for a subtree lowers as its child, one step down, as the browser's lowering steps
    /// (<c>path + '/0'</c>): who reads the value is the element engine's to track. A
    /// <see cref="Directionality"/> is the one the page itself has to hear (#1568): it writes <c>dir</c> on
    /// its child's own element, so every start and end the subtree writes as logical CSS mirrors under
    /// it, and a direction that changes rewrites one attribute rather than the subtree's classes. It adds
    /// no element: a host would take what a parent writes on its child (an <c>align-self</c>, a grid span,
    /// a stretched height, a drag), and a host that draws no box ignores all of it. An element that already
    /// says its direction keeps it, so the nearest <see cref="Directionality"/> wins, and so does a surface
    /// that lays out left to right (TS twin: <c>lowerInherited</c>). A <see cref="Theme"/> is the other one, for
    /// its faces (<see cref="LowerTheme"/>).
    /// </summary>
    public HtmlElement? Visit(InheritedComponent inherited, bool? horizontalAxis)
    {
        using var reading = ReadAs(inherited is Directionality own ? own.Direction : _direction);
        if (inherited is Theme theme) return LowerTheme(theme, horizontalAxis);
        var child = Lower(inherited.Child, horizontalAxis, LoweringPath.Child);
        if (inherited is Directionality directionality && child is { Dir: null })
            child.Dir = directionality.Direction == TextDirection.RightToLeft ? "rtl" : "ltr";
        return child;
    }

    /// <summary>The class of the element a section's faces are scoped on (#2300), whose rule in the theme's
    /// stylesheet sets <c>font-family</c> from the scope's variable (TS twin: <c>FACE_SCOPE</c>).</summary>
    internal const string FaceScope = "eq-face-scope";

    /// <summary>
    /// A <see cref="Theme"/>'s subtree, lowered under the theme's faces (#2300). Where they differ from the faces
    /// in effect above it, the theme writes a FACE SCOPE on its child's own element, as a <see cref="Directionality"/>
    /// writes <c>dir</c> there and for the same reason, adding no element: <see cref="FaceScope"/>, and both face
    /// variables, which the atomizer makes classes of (<see cref="StyleAtomizer.SubtreeVariables"/>). The scope is
    /// written WHOLE, the face that did not change included, so an outer section that finds one already on the
    /// element leaves it to the nearer section; and NOT AT ALL where the faces are the ones in effect, so a list's
    /// theme over its rows writes nothing and the markup of a page whose sections name no other faces does not change
    /// by a byte (the theme's stylesheet carries the scope's one rule on every page). Faces compare by the names a page
    /// spells: a family name names one family, so a section that names an app's family over other files declares none
    /// of them. A family of the theme that ships its files is declared in the head of the page the server renders, as
    /// a family a text names is (#1056). The same goes for its spacing scale (#2448): where it differs from the one in
    /// effect, the SPACE SCOPE, the ten variables a step is written through, on the same element, and nothing where it is
    /// the same, so the page that names no other scale writes not a byte more. TS twin: <c>lowerInherited</c>.
    /// </summary>
    private HtmlElement? LowerTheme(Theme theme, bool? horizontalAxis)
    {
        var outer = _section;
        _section = theme.Value;
        HtmlElement? child;
        try
        {
            child = _frame is null ? LowerUnder(theme, horizontalAxis) : Lower(theme.Child, horizontalAxis, LoweringPath.Child);
        }
        finally
        {
            _section = outer;
        }
        if (child is not null) Scope(child, theme.Value, outer);
        return child;
    }

    /// <summary>
    /// The root of a tree drawn in this lowering's theme, which is its own, where <paramref name="around"/> is in effect
    /// (<see cref="MarkupHost.StandsIn"/>): a bridge drawn in a theme of its own carries the scopes of that theme on its
    /// root where they differ, as a <see cref="Theme"/>'s child does (review of #2315).
    /// </summary>
    internal void ScopeRoot(HtmlElement root, IAppTheme around) => Scope(root, _context.Theme, around);

    /// <summary>What <paramref name="theme"/> scopes on <paramref name="element"/>, the root of what is drawn in it, where
    /// <paramref name="outer"/> is in effect: its faces, its spacing and its colours, each where it differs.</summary>
    private void Scope(HtmlElement element, IAppTheme theme, IAppTheme outer)
    {
        ScopeWhereFacesDiffer(element, theme, FacesOf(theme), FacesOf(outer));
        ScopeWhereSpacingDiffers(element, theme.Spacing, outer.Spacing);
        ScopeWhereColorsDiffer(element, theme, outer);
    }

    /// <summary>
    /// The root of a tree lowered at a text size its host STATED: <c>--eq-rem</c>, the length 16dp of type becomes,
    /// written on it as <c>16 × factor</c> px, so the parameter means on the web what it means on Photon, whatever the
    /// browser's own font size, as a class like the face variables (<see cref="StyleAtomizer.SubtreeVariables"/>; the TS
    /// twin: <c>scopeTypeScale</c>). A tree at the platform's default writes nothing:
    /// the theme's stylesheet declares <c>1rem</c> and the browser's text size reaches the page through it.
    /// </summary>
    internal void ScopeTypeScale(HtmlElement root)
    {
        if (_context.TypeScale.Factor == 1f) return;
        root.Style ??= new HtmlStyle();
        root.Style.CustomProperties ??= new Dictionary<string, string>(StringComparer.Ordinal);
        root.Style.CustomProperties[TokenCss.RemVariable] = TokenCss.Px(16f * _context.TypeScale.Factor);
    }

    /// <summary>The face scope of <paramref name="theme"/>'s <paramref name="faces"/> on <paramref name="element"/>,
    /// the root of what is drawn in it, where they differ from <paramref name="outer"/>, the faces in effect where it
    /// stands, and no nearer scope stands on it already (TS twin: <c>scopeWhereFacesDiffer</c>).</summary>
    private void ScopeWhereFacesDiffer(HtmlElement element, IAppTheme theme, (string? Text, string? Mono) faces,
        (string? Text, string? Mono) outer)
    {
        if (faces != outer && !Carries(element, FaceScope)) ScopeFaces(element, theme, faces);
    }

    /// <summary>Writes the face scope of <paramref name="theme"/>'s <paramref name="faces"/> on <paramref name="element"/>.</summary>
    private void ScopeFaces(HtmlElement element, IAppTheme theme, (string? Text, string? Mono) faces)
    {
        element.ClassName = string.IsNullOrEmpty(element.ClassName) ? FaceScope : $"{FaceScope} {element.ClassName}";
        element.Style ??= new HtmlStyle();
        element.Style.CustomProperties ??= new Dictionary<string, string>(StringComparer.Ordinal);
        element.Style.CustomProperties[TokenCss.FontFamilyVariable] = TokenCss.FaceVariable(faces.Text, mono: false);
        element.Style.CustomProperties[TokenCss.FontMonoVariable] = TokenCss.FaceVariable(faces.Mono, mono: true);
        if (faces.Text is not null && theme.TextFamily is { Files.Count: > 0 } text) _channels?.Faces.Add(text);
        if (faces.Mono is not null && theme.MonoFamily is { Files.Count: > 0 } mono) _channels?.Faces.Add(mono);
    }

    /// <summary>The class of the element a section's spacing scale is declared on (#2448): a marker, which a nearer scope
    /// on the same element leaves to be the one that stands, as <see cref="FaceScope"/> is (TS twin: <c>SPACE_SCOPE</c>).</summary>
    internal const string SpaceScope = "eq-space-scope";

    /// <summary>
    /// The SPACE SCOPE of <paramref name="scale"/> on <paramref name="element"/>, the root of what is drawn in it, where it
    /// differs from <paramref name="outer"/>, the scale in effect where it stands, and no nearer scope stands on it already:
    /// the marker and the ten <c>--eq-space-*</c> variables, as atomic classes, WHOLE, so every step the subtree writes as
    /// <c>var(--eq-space-s4)</c> resolves to the section's own dp where the cascade reads it. No element is added, and no
    /// rule: a custom property inherits by itself (TS twin: <c>scopeWhereSpacingDiffers</c>).
    /// </summary>
    private static void ScopeWhereSpacingDiffers(HtmlElement element, SpaceScale scale, SpaceScale outer)
    {
        if (scale == outer || Carries(element, SpaceScope)) return;
        element.ClassName = string.IsNullOrEmpty(element.ClassName) ? SpaceScope : $"{SpaceScope} {element.ClassName}";
        element.Style ??= new HtmlStyle();
        element.Style.CustomProperties ??= new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var step in Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None))
            element.Style.CustomProperties[TokenCss.SpaceVariable(step)] = TokenCss.SpaceRung(scale.Of(step));
    }

    /// <summary>The class of the element a section's colours are declared on (#2310, #2311): a marker, which a nearer scope
    /// on the same element leaves to be the one that stands, and which a copy laid outside the section finds its colours by
    /// (TS twin: <c>COLOR_SCOPE</c>).</summary>
    internal const string ColorScope = "eq-color-scope";

    /// <summary>
    /// The COLOUR SCOPE of <paramref name="theme"/> on <paramref name="element"/>, the root of what is drawn in it, where its
    /// colours differ from <paramref name="outer"/>'s, the ones in effect where it stands, and no nearer scope stands on it
    /// already: the marker, and every <c>--eq-color-*</c> the theme declares in ONE class (<see cref="ThemeColors.Block"/>),
    /// which the atomizer writes and reads the literals below through (<see cref="RealizedElement.Colors"/>). No element is
    /// added, and nothing is written where the colours are the ones in effect, which is the ordinary case: a list wraps its
    /// rows in a theme that changes a slot.
    /// <para>
    /// Two colours inherit as COMPUTED values, resolved outside the section, so the scope says them again. The INK, where
    /// no foreground is in effect above (<see cref="_underForeground"/>) and the element says none: a foreground above
    /// wins over a section's ink on every target. <see cref="InkVariable"/> leads it, for a foreground only a state says.
    /// The SCROLLBARS of the browser, where the element says none: the section's when its theme states them, and
    /// <c>auto</c>, the platform's, when only the one outside does. A section that shares its element with a nearer one
    /// says them still, since the nearer one compared itself with this one (TS twin: <c>scopeWhereColorsDiffer</c>).
    /// </para>
    /// </summary>
    private void ScopeWhereColorsDiffer(HtmlElement element, IAppTheme theme, IAppTheme outer)
    {
        if (element is not RealizedElement root || ThemeColors.Same(theme, outer)) return;
        var colors = ThemeColors.Of(theme);
        if (root.Colors is null)
        {
            root.Colors = colors;
            root.ClassName = string.IsNullOrEmpty(root.ClassName) ? ColorScope : $"{ColorScope} {root.ClassName}";
            root.Style ??= new HtmlStyle();
            if (!_underForeground && root.Style.Color is null)
            {
                root.Style.Color = $"var({InkVariable}, {colors.TextPrimary})";
                // A header's collapsed colour outranks the resting one at every fraction, so it starts from the same ink.
                for (var at = 0; at < root.PseudoDeclarations.Count; at++)
                    if (root.PseudoDeclarations[at] is { Pseudo: StyleSink.HeaderCollapsed, Prop: "color" } collapsed)
                        root.PseudoDeclarations[at] = collapsed with { Value = CollapsedLook.From(collapsed.Value, colors.TextPrimary) };
            }
        }
        root.ScrollbarColor ??= colors.StatesScrollbars ? ThemeColors.Scrollbars
            : ThemeColors.Of(outer).StatesScrollbars ? "auto"
            : null;
    }

    /// <summary>
    /// The custom property a STATE's foreground sets beside its <c>color</c>, on a box with none at rest: no walk can know
    /// whether the box is hovered, so a section below reads the answer from the cascade. Its value is
    /// <see cref="InheritedInk"/>, and it is not set at rest, where the section draws its own ink.
    /// </summary>
    internal const string InkVariable = "--eq-ink";

    /// <summary><c>color: currentcolor</c> is <c>color: inherit</c>, so a section under a state's foreground takes the box's
    /// colour as it is, mid transition too.</summary>
    internal const string InheritedInk = "currentcolor";

    /// <summary>Whether <paramref name="element"/>'s class attribute holds <paramref name="className"/>.</summary>
    private static bool Carries(HtmlElement element, string className) =>
        element.ClassName?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className) == true;

    /// <summary>
    /// A <see cref="Theme"/>'s subtree in a tree drawn without positions, as <see cref="LowerInFlow"/> draws its
    /// own: a position answers its theme from the tree, so a frame's components already read it, and a tree drawn
    /// once builds the components below with a context that holds it (#1614). A list with a style of its own
    /// lays it over its rows this way, and the markup drawn once is the frame's.
    /// </summary>
    private HtmlElement? LowerUnder(Theme theme, bool? horizontalAxis)
    {
        var outer = _context;
        _context = new ComponentContext(theme.Value, outer.TypeScale, outer.Density, _measurer.Measure, outer.Route,
            outer.InFlow, outer.ReducedMotion, outer.AppMode);
        try
        {
            return Lower(theme.Child, horizontalAxis, LoweringPath.Child);
        }
        finally
        {
            _context = outer;
        }
    }

    public HtmlElement? Visit(Simulated simulated, bool? horizontalAxis) =>
        LowerSimulated(simulated, horizontalAxis);

    public HtmlElement? Visit(OpacityMask opacityMask, bool? horizontalAxis) => LowerOpacityMask(opacityMask);

    // ---- the seam ----------------------------------------------------------------------------------

    /// <summary>
    /// Through the BOUNDARY, never `Build`: one component's failure must cost that component's
    /// subtree and nothing else — on the server it used to cost the whole request (a 500 for a
    /// card). `ExpandContained` rather than `BuildContained` because the expansion RECURSES here,
    /// and a component that builds itself would otherwise walk back in forever.
    /// </summary>
    public HtmlElement? Visit(UiComponent component, bool? horizontalAxis)
    {
        // A FRAME OF A LIVE TREE built it already, through the same boundary, with the instance
        // its position keeps. What it built is lowered as it stands, and a discovery round names
        // the KEPT instance, the one whose fields the next frame reads. Whether its build asked for a
        // width is the host's measurer's to say, since the owner built every component of the frame
        // before this lowering began.
        // What it built is lowered INSIDE its position, so a component found there is the one the
        // engine placed below this one, even when it is this same instance again (#1544).
        if (_frame is { } frame)
        {
            var (kept, built, position) = frame.At(component);
            _channels?.Expansion?.Name(kept, frame.KeyOf(position));
            if (built is null) return null;
            HtmlElement? lowered;
            using (frame.Enter(position)) lowered = Lower(built, horizontalAxis, LoweringPath.Built);
            if (lowered is not null && _measurer.BuiltUnmeasured(kept)) MarkUnmeasured(lowered);
            return lowered;
        }

        // NAMED ONLY IN A FRAME: a tree the server draws for the browser is built through a host
        // (MarkupHost), so its components have positions and are named by them above. A lowering
        // with no frame is the email realizer's or the design host's, and neither has server data.
        return _measurer.Boundary.ExpandContained(component, _context, (Visitor: this, Axis: horizontalAxis, Asked: _measurer.Asks),
            static (built, state) =>
            {
                // Counted BEFORE the built tree lowers: the components inside it build during that
                // lowering, and what they ask is theirs, not this one's.
                var unmeasured = state.Visitor._measurer.Asks > state.Asked;
                var element = state.Visitor.Lower(built, state.Axis, LoweringPath.Built);
                if (unmeasured && element is not null) MarkUnmeasured(element);
                return element;
            });
    }

    /// <summary>
    /// The attribute that tells hydration this element's subtree was laid out on widths the server
    /// could not measure, so the client DRAWS it rather than adopting it. Adoption is right for
    /// everything else, and it is why the mark has to exist: hydration leaves the server's markup
    /// alone, so geometry built on zeros stayed on the page after the client took over.
    /// </summary>
    internal const string UnmeasuredMark = "eq-unmeasured";

    private static void MarkUnmeasured(HtmlElement element)
    {
        element.DataAttributes ??= new Dictionary<string, string>();
        element.DataAttributes[UnmeasuredMark] = "";
    }

    // ---- what more than one family reaches ---------------------------------------------

    /// <summary>Whether a node requests Fill on each axis — wrappers (Pressable's button) must
    /// stretch for the 100% chain to reach it (the native MeasureWrapper sizes to the child).</summary>
    private (bool Width, bool Height) Fills(VisualNode node) => node switch
    {
        Box box => (box.Style.Width.Kind == SizeKind.Fill, box.Style.Height.Kind == SizeKind.Fill),
        FlexNode flex => (flex.Width.Kind == SizeKind.Fill, flex.Height.Kind == SizeKind.Fill),
        Stack stack => (stack.Width.Kind == SizeKind.Fill, stack.Height.Kind == SizeKind.Fill),
        ScrollView scroll => (scroll.Width.Kind == SizeKind.Fill, scroll.Height.Kind == SizeKind.Fill),
        // A table viewport's hug is a fill: it takes the room it is given unless it says how large.
        TableViewport table => (table.Width.Kind is not (SizeKind.Fixed or SizeKind.WindowMinus),
            table.Height.Kind is not (SizeKind.Fixed or SizeKind.WindowMinus)),
        // A drawing at its parent's width fills across; its height follows from its aspect.
        Drawing drawing => (drawing.Width.Kind == SizeKind.Fill, false),
        // So do a canvas, a web frame and a grid (#2938): a control around a canvas was as wide as the browser's own size for a
        // picture, 300, where Photon gives the picture the width it is offered. Across alone: in a line as tall as its tallest
        // item a height of 100% is no height, and written on the control it keeps the line from stretching it to that one.
        Canvas canvas => (canvas.Width.Kind != SizeKind.Fixed, false),
        WebFrame frame => (frame.Width.Kind == SizeKind.Fill, false),
        Grid grid => (grid.Width.Kind == SizeKind.Fill, false),
        // An image fills each axis it was given a fill on; the other follows from its aspect.
        Primitives.Image image => (image.Width.Kind == SizeKind.Fill, image.Height.Kind == SizeKind.Fill),
        // A builder's box fills on both axes, whatever it built inside it.
        LayoutBuilder => (true, true),
        // A custom layout takes its room as a builder does.
        CustomMultiChildLayout or CustomSingleChildLayout => (true, true),
        // A Hero's picture covers the room it is given.
        HeroPicture => (true, true),
        // A value that moves draws no box of its own and takes the size of what it built, as Photon lays it out:
        // it asks for the fill of the child it appears with.
        AnimatedBuilder animated => Fills(animated.Builder(animated.ArrivalValue)),
        // As tall as its content whatever holds it, so it fills no height (#2590).
        Pinned pinned => (Fills(pinned.Child).Width, false),
        // Every wrapper the vocabulary calls layout-transparent, by its one rule rather than a list.
        // A wrapper missing from a list does not fail — it answers (false, false), which reads as
        // "the child does not fill" and is indistinguishable from the truth until a child actually
        // does: `Progress(InView(Box { Width = Fill }))` served a hugging host and hydrated into a
        // filling one, and a SafeArea around a page or a rail hugged on the web while Photon filled.
        // The TypeScript `fills` lists the same kinds, pinned by TheBrowsersFills_WalksEveryTransparentWrapper.
        SingleChildNode wrapper when wrapper.IsLayoutTransparent() => Fills(wrapper.Child),
        // A value for a subtree draws nothing of its own, as the TypeScript `fills` walks it.
        InheritedComponent inherited => Fills(inherited.Child),
        _ => (false, false),
    };
    /// <summary>
    /// A size on ONE axis. The axis matters for exactly one kind: the window is `100vh` down and
    /// `100vw` across, and every other kind reads the same either way.
    /// </summary>
    private string? Size(SizeValue value, bool vertical = false) => value.Kind switch
    {
        SizeKind.Fixed => TokenCss.Px(value.Value),
        SizeKind.Fill => "100%",
        // The window, less an inset. `calc` rather than a bare `vh` because the inset is the whole
        // point — see SizeKind.WindowMinus for why a constant cannot express this.
        SizeKind.WindowMinus => value.Value > 0
            ? $"calc(100{(vertical ? "vh" : "vw")} - {TokenCss.Px(value.Value)})"
            : $"100{(vertical ? "vh" : "vw")}",
        _ => null, // Hug = auto
    };
}
