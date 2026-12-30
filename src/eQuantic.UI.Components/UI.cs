using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The DECLARATIVE surface: every vocabulary node and shared component as a factory method named
/// exactly like its type, so a build tree reads without a single <c>new</c>. Import once —
/// <c>using static eQuantic.UI.Components.UI;</c> (the SDK injects it globally) — and a screen is:
/// <code>
/// Column(gap: Space.S3, children: [
///     Text($"Count: {_count}", TypeRole.Display),
///     Button("Up", onPressed: () => SetState(() => _count++)),
/// ])
/// </code>
/// Contract: a factory mirrors its type's constructor EXACTLY (same parameter names, same order,
/// same defaults — named arguments carry over unchanged); an optional TAIL of parameters may
/// follow, each matching an <c>init</c> property by name and type (the factory applies them via
/// an initializer — how a declarative screen reaches semantics like <c>Label</c>/<c>Selected</c>
/// and layout like <c>Width</c>/<c>Height</c> on a container
/// that constructors deliberately do not carry); and container nodes append a final trailing
/// <c>children</c> parameter that accepts a collection expression. Rarer <c>init</c> properties
/// keep the constructor + initializer form; the factories are sugar, never a second API.
/// <para>
/// The last tail of EVERY factory is <c>key</c> (#2500), the node's <see cref="VisualNode.Key"/>: its identity
/// among its siblings, which both targets match a list's children by, so a node keyed across a rebuild keeps its
/// element, its focus and its state wherever its siblings move. Flutter's <c>Key? key</c>, reached through
/// the tail rather than every constructor. It comes before a container's <c>children</c>, which stays last.
/// </para>
/// <para>
/// FENCES, both deliberate: no overloads — this class transpiles to a JS twin, and JS methods
/// cannot overload, so every node keeps ONE canonical factory signature; and no factories for
/// value records (NavItem, DialogAction, GridTrack…) — they are data, and data reads fine with
/// target-typed <c>new(…)</c>.
/// </para>
/// </summary>
public static class UI
{
    // ---- Layout containers (children as a collection expression) ----------------------------

    /// <summary>Vertical flex without <c>new</c> — <c>Column(gap: Space.S3, children: [ … ])</c>.</summary>
    public static Column Column(float gap = 0, MainAlign main = MainAlign.Start,
        CrossAlign cross = CrossAlign.Stretch, bool wrap = false, float? runGap = null,
        EdgeInsets? padding = null, SizeValue width = default, SizeValue height = default,
        string? key = null, VisualNode[]? children = null)
    {
        var node = new Column(gap, main, cross, wrap, runGap, padding) { Width = width, Height = height, Key = key };
        if (children != null)
            foreach (var child in children)
                node.Add(child);
        return node;
    }

    /// <summary>Tells you when its child is ON SCREEN, and when it leaves — the question a table of
    /// contents asks, without wrapping the page in a scroll view to ask it.</summary>
    public static InView InView(VisualNode child, Action<bool> onChanged, string? key = null) => new InView(child, onChanged) { Key = key };

    /// <summary>Tells you the size its child turned out to have, the first one included and each one after. What is built
    /// from a size shows in the frame after it: a layout that must be right in the same frame is a custom layout's.</summary>
    public static Measured Measured(VisualNode child, Action<Size> onChanged, string? key = null) =>
        new Measured(child, onChanged) { Key = key };

    /// <summary>Draws an overlay WHERE IT STANDS — the surface without the scrim, the viewport and
    /// the portal that normally carry it. Five components rendered blank on a page without it.</summary>
    public static InFlow InFlow(VisualNode child, string? key = null) => new InFlow(child) { Key = key };

    /// <summary>The direction a subtree reads in — <c>Directionality(TextDirection.LeftToRight, code)</c>
    /// keeps a code view left to right in an Arabic page.</summary>
    public static Directionality Directionality(TextDirection direction, VisualNode child, string? key = null) =>
        new Directionality(direction, child) { Key = key };

    /// <summary>Draws its subtree AS IF it were hovered, pressed or focused — a gallery, a design
    /// review and a visual-regression suite could otherwise only ever show the rest state.</summary>
    public static Simulated Simulated(SimulatedState state, VisualNode child, string? key = null) =>
        new Simulated(state, child) { Key = key };

    /// <summary>Fades its subtree along a gradient of opacities (#1938): the child is composited as one group and
    /// multiplied, at every point, by what the mask keeps there. <c>OpacityMask(new LinearOpacityGradient(180, [new(0.6f, 1),
    /// new(1, 0)]), Text(…))</c> fades a text out toward its bottom. It changes neither layout nor where the
    /// subtree takes the pointer.</summary>
    public static OpacityMask OpacityMask(OpacityGradient gradient, VisualNode child, string? key = null) => new OpacityMask(gradient, child) { Key = key };

    /// <summary>Horizontal flex without <c>new</c> — <c>Row(gap: Space.S2, children: [ … ])</c>.</summary>
    public static Row Row(float gap = 0, MainAlign main = MainAlign.Start,
        CrossAlign cross = CrossAlign.Center, bool wrap = false, float? runGap = null,
        EdgeInsets? padding = null, SizeValue width = default, SizeValue height = default,
        string? key = null, VisualNode[]? children = null)
    {
        var node = new Row(gap, main, cross, wrap, runGap, padding) { Width = width, Height = height, Key = key };
        if (children != null)
            foreach (var child in children)
                node.Add(child);
        return node;
    }

    /// <summary>True 2D layout (spec S4) — tracks first, then the auto-flowing children.</summary>
    public static Grid Grid(IReadOnlyList<GridTrack> columns, float gap = 0, float? rowGap = null,
        SizeValue width = default, SizeValue height = default, string? key = null, VisualNode[]? children = null)
    {
        var node = new Grid(columns, gap, rowGap) { Width = width, Height = height, Key = key };
        if (children != null)
            foreach (var child in children)
                node.Add(child);
        return node;
    }

    /// <summary>A component draws its OWN pixels in the box the layout gives it, once per frame
    /// (W3) — a sunburst, a simulation, a chart whose geometry is recomputed from data that never
    /// stops. Pointer events arrive in the CANVAS's coordinates, so polar hit-testing and
    /// per-particle picking are the app's arithmetic. Fills its box unless told otherwise.</summary>
    public static Canvas Canvas(Action<ICanvasPainter> draw, SizeValue width = default,
        SizeValue height = default, Action<CanvasPointer>? onPointerDown = null,
        Action<CanvasPointer>? onPointerMove = null, Action<CanvasPointer>? onPointerUp = null,
        Action? onPointerLeave = null, Action? onPointerCancel = null, string? label = null, string? key = null) =>
        new Canvas(draw, width, height)
        {
            OnPointerDown = onPointerDown,
            OnPointerMove = onPointerMove,
            OnPointerUp = onPointerUp,
            OnPointerLeave = onPointerLeave,
            OnPointerCancel = onPointerCancel,
            Label = label, Key = key,
        };

    /// <summary>Z-axis composition (spec A3) — paint order is child order, last on top.</summary>
    public static Stack Stack(Alignment align = Alignment.TopStart, SizeValue width = default,
        SizeValue height = default, string? key = null, VisualNode[]? children = null)
    {
        var node = new Stack(align) { Width = width, Height = height, Key = key };
        if (children != null)
            foreach (var child in children)
                node.Add(child);
        return node;
    }

    // ---- Vocabulary atoms and wrappers -------------------------------------------------------

    /// <summary>The atom (spec A1): background, border, radius, padding around one child.</summary>
    public static Box Box(BoxStyle style = default, VisualNode? child = null, string? key = null) =>
        new Box(style, child) { Key = key };

    /// <summary>A box that applies the constraints an author holds to <paramref name="child"/>.</summary>
    public static ConstrainedBox ConstrainedBox(BoxConstraints constraints, VisualNode child, string? key = null) =>
        new ConstrainedBox(constraints, child) { Key = key };

    /// <summary>A shaped paragraph (spec A8) — role-driven type, token color. A role, a line limit or an
    /// alignment it names none of is the box's around it, else BodyL, no limit and the start (#1577).</summary>
    public static Text Text(string content, TypeRole? role = null, ColorToken? color = null,
        int? maxLines = null, TextAlignment? align = null, bool mono = false,
        bool tabular = false, TypeStyle? styleOverride = null, int headingLevel = 0, bool italic = false,
        bool excludeFromSemantics = false, IReadOnlyList<TextRun>? spans = null, Gradient? gradient = null,
        TransitionSpec? transition = null, string? key = null) =>
        new Text(content, role, color, maxLines, align, mono, tabular, styleOverride, headingLevel, italic,
            excludeFromSemantics, spans, gradient, transition) { Key = key };

    /// <summary>A text entry (spec B9): its value, its change callback, and every knob of the field as an argument,
    /// as its constructor takes them (#2142). The accessible name comes first (a placeholder is only a hint), then the
    /// hint itself, the disabled bit and password obscuring.</summary>
    public static TextEntry TextEntry(string value, Action<string>? onChanged = null, string? label = null,
        string? placeholder = null, bool disabled = false, bool obscure = false, string? description = null,
        bool invalid = false, Action? onSubmit = null, TextEntryKind kind = TextEntryKind.Text,
        ITextInputFormatter? formatter = null, TypeRole? role = null, bool selectOnFocus = false, int lines = 1,
        bool drawsPlaceholder = true, bool readOnly = false, string? key = null) =>
        new TextEntry(value, onChanged, label, placeholder, disabled, obscure, description, invalid, onSubmit,
            kind, formatter, role, selectOnFocus, lines, drawsPlaceholder, readOnly) { Key = key };

    /// <summary>Press surface with the §08 hit contract; the child owns all visuals. The optional
    /// tail is the SEMANTIC surface a standalone button needs — the accessible name, the
    /// toggle/pick state (aria-pressed/checked), the disabled bit and the disclosure state
    /// (aria-expanded), and the composite ROLE (tab, radio, switch — a custom
    /// navigation's items are radios to assistive tech, and a declarative screen could not say so).
    /// Without it a declarative screen could not name an icon-only button or mark a nav item
    /// selected at all (the OS Cleaner F1 report; the role joined after its full migration).
    /// <paramref name="canRequestFocus"/> false is a control pressed while the keyboard stays
    /// where it is: a formatting toolbar's buttons beside the text they format, a list of
    /// suggestions under a field.
    /// <paramref name="mixed"/> is a "select all" box over a partly selected set, and
    /// <paramref name="treePlace"/> says where a tree item stands (#2143).</summary>
    public static Pressable Pressable(VisualNode child, Action? onPressed = null,
        string? label = null, bool? selected = null, bool disabled = false, bool? expanded = null,
        PressableRole role = PressableRole.Button, bool canRequestFocus = true, bool mixed = false,
        TreePlace? treePlace = null, string? key = null) =>
        new Pressable(child, onPressed, label, selected, disabled, expanded, role, canRequestFocus, mixed,
            treePlace) { Key = key };

    /// <summary>Navigation semantics: the child becomes a link to <paramref name="destination"/>.
    /// <paramref name="label"/> names an icon-only link; <paramref name="current"/> marks the link
    /// that points at the page the reader is ON (<c>aria-current="page"</c> — a sidebar's active
    /// row stated to assistive tech, not just painted); <paramref name="opensBeside"/> opens the
    /// destination beside the page, keeping the reader where they are (#941);
    /// <paramref name="keepsPosition"/> starts the new page where the reader had scrolled to instead of at its
    /// top (#2143).</summary>
    public static Link Link(string destination, VisualNode child, string? label = null,
        bool current = false, bool opensBeside = false, bool keepsPosition = false, string? key = null) =>
        new Link(destination, child, label, current, opensBeside, keepsPosition) { Key = key };

    /// <summary>
    /// A glyph at any size — curated (<c>Icon(Icons.Close)</c>) or a
    /// pack's (<c>Icon(LucideIcons.Search)</c>), which is one factory because it is one constructor.
    /// <para>
    /// There was a second name, <c>Glyph</c>, and its own comment said why: <c>Icon</c> was the
    /// CURATED-enum factory, this surface has no overloads, and a pack glyph had nowhere else to go.
    /// The hole was in <see cref="eQuantic.UI.Primitives.Icon"/> having one constructor per family;
    /// with a curated glyph converting to an <c>IconGlyph</c> implicitly, both spellings reach the
    /// factory named after the type, which is the rule the extra name was working around.
    /// </para>
    /// </summary>
    public static Icon Icon(IconGlyph glyph, float? size = null, ColorToken? color = null, string? label = null,
        string? key = null) =>
        new Icon(glyph, size, color, label) { Key = key };

    /// <summary>A vector shape — an icon freed of the square box, when <paramref name="height"/> gives it an
    /// aspect of its own.</summary>
    public static Vector Vector(IconGlyph glyph, float size, ColorToken? color = null, string? label = null,
        float height = 0, string? key = null) =>
        new Vector(glyph, size, color, label, height) { Key = key };

    /// <summary>Vector ARTWORK — several shapes, each in the colour its designer chose. Give it one
    /// number and it keeps the drawing's own aspect, because a squashed logo is a wrong logo.</summary>
    public static Drawing Drawing(VectorDrawing artwork, SizeValue width, float height = 0,
        ColorToken? tint = null, string? label = null, string? key = null) =>
        new Drawing(artwork, width, height, tint, label) { Key = key };

    /// <summary>A bitmap in a box that is known before its file is read (#682): a width and a height, or one of them
    /// and an aspect, or neither where the source states its size. Each size is dp, <see cref="SizeValue.Fill"/> or left
    /// out, and a box that needs an aspect nobody states is refused.</summary>
    public static Image Image(ImageSource source, SizeValue width = default, SizeValue height = default,
        ImageFit fit = ImageFit.Cover, string label = "", ImageSource? darkSource = null,
        CornerRadii cornerRadius = default, Point? focalPoint = null, float zoom = 1, float aspectRatio = 0,
        string? key = null) =>
        new Image(source, width, height, fit, label, darkSource, cornerRadius, focalPoint, zoom, aspectRatio) { Key = key };

    /// <summary>The indeterminate progress ring.</summary>
    public static Spinner Spinner(float size = IconSize.Dense, ColorToken? color = null, string? key = null) =>
        new Spinner(size, color) { Key = key };

    /// <summary>Flex child sharing LEFTOVER main-axis space by weight (spec A2). A non-zero
    /// <paramref name="basis"/> is the size a WRAPPING parent breaks lines against.</summary>
    public static Flexible Flexible(VisualNode child, int flex = 1, float basis = 0, int shrink = 1,
        bool keepsContent = false, string? key = null) =>
        new Flexible(child, flex, basis, shrink, keepsContent) { Key = key };

    /// <summary>Layout-only space that collapses when siblings need it (spec A4).</summary>
    public static Spacer Spacer(int flex = 1, string? key = null) =>
        new Spacer(flex) { Key = key };

    /// <summary>
    /// A RIGID gap of <paramref name="dp"/> — the one-off rhythm break a container's own
    /// <c>gap</c> cannot express (a heading that needs 34dp under it while its siblings sit at
    /// 16). Named rather than mirrored, for two reasons: it wraps a static factory
    /// (<c>Spacer.Fixed</c>) instead of a constructor, and the mirrored <c>Spacer(flex)</c> above
    /// SHADOWS the type — inside a file that imports this surface, <c>Spacer.Fixed(34)</c> stops
    /// compiling, so the rigid form needs a name of its own to stay reachable at all.
    /// </summary>
    public static Spacer Gap(float dp, string? key = null) =>
        // Fully qualified deliberately: the shadowing this method exists to work around bites
        // INSIDE this class too — `Spacer.Fixed(dp)` here binds `Spacer` to the method above.
        eQuantic.UI.Primitives.Spacer.Fixed(dp, key);

    /// <summary>Anchors a Stack child to the stack's edges with signed offsets (spec A3).</summary>
    public static Positioned Positioned(VisualNode child, float? top = null, float? end = null,
        float? bottom = null, float? start = null, float? topFraction = null, float? endFraction = null,
        float? bottomFraction = null, float? startFraction = null, float shiftX = 0, float shiftY = 0, string? key = null) =>
        new Positioned(child, top, end, bottom, start)
        {
            TopFraction = topFraction,
            EndFraction = endFraction,
            BottomFraction = bottomFraction,
            StartFraction = startFraction,
            ShiftX = shiftX,
            ShiftY = shiftY, Key = key,
        };

    /// <summary>A scrolling viewport over bounded content (spec A6). <paramref name="offsetCorrection"/> is a running total:
    /// what the content before the offset has grown by, which the view moves by so what is being read stays put.</summary>
    public static ScrollView ScrollView(VisualNode child, ScrollAxis axis = ScrollAxis.Vertical,
        SizeValue width = default, SizeValue height = default, float? offsetCorrection = null, string? key = null) =>
        new ScrollView(child, axis) { Width = width, Height = height, OffsetCorrection = offsetCorrection, Key = key };

    /// <summary>
    /// A window onto a grid of rows and columns, its leading rows and columns pinned, scrolling both
    /// axes with the <paramref name="scroll"/> it is handed. It places the cells it is given and builds
    /// none: <see cref="UI.TableView"/> is the table that hands it the cells in view.
    /// </summary>
    public static TableViewport TableViewport(TableSpans rows, TableSpans columns, ITableScrollModel scroll,
        int pinnedRows = 0, int pinnedColumns = 0, SizeValue width = default, SizeValue height = default,
        TableScrollRequest? request = null, Action<TableOffset>? onScrolled = null,
        Action<Size>? onViewportChanged = null, string? label = null, bool canRequestFocus = true,
        TableRole role = TableRole.Group, string? key = null, VisualNode[]? children = null)
    {
        var node = new TableViewport(rows, columns, scroll)
        {
            PinnedRows = pinnedRows,
            PinnedColumns = pinnedColumns,
            Width = width,
            Height = height,
            Request = request,
            OnScrolled = onScrolled,
            OnViewportChanged = onViewportChanged,
            Label = label,
            CanRequestFocus = canRequestFocus,
            Role = role, Key = key,
        };
        if (children != null)
            foreach (var child in children)
                node.Add(child as TableViewCell
                    ?? throw new ArgumentException("A table viewport places TableViewCells, and nothing else.",
                        nameof(children)));
        return node;
    }

    /// <summary>A cell of a table viewport, over the rows and columns it covers from
    /// (<paramref name="row"/>, <paramref name="column"/>); a <paramref name="mark"/> is drawn above the
    /// cells and takes no press. In a table or a grid, <paramref name="role"/> says what it is to a reader,
    /// and in a grid whether it is <paramref name="selected"/> and the <paramref name="current"/> one.</summary>
    public static TableViewCell TableViewCell(int row, int column, VisualNode child, bool mark = false,
        int rows = 1, int columns = 1, TableCellRole role = TableCellRole.Cell, bool selected = false,
        bool current = false, MotionSpec? glide = null, string? key = null) =>
        new TableViewCell(row, column, child, mark, rows, columns, role, selected, current, glide)
        {
            // A cell keys itself by its place unless it is a mark (TableViewCell's constructor), and a key handed in
            // replaces that one: omitted, the cell keeps the key `new` gives it (#2500).
            Key = key ?? (mark ? null : row + ":" + column),
        };

    /// <summary>Keeps the child clear of system-owned display regions (notch, home indicator).</summary>
    public static SafeArea SafeArea(VisualNode child, SafeEdges edges = SafeEdges.All, string? key = null) =>
        new SafeArea(child, edges) { Key = key };

    /// <summary>Scroll-anchored chrome (spec S7): pins to the viewport start once scrolled.</summary>
    /// <param name="child">The header.</param>
    /// <param name="offset">Where the header pins, from the viewport's start.</param>
    /// <param name="collapseExtent">How far the header scrolls past <paramref name="offset"/> before it pins, the
    /// part of it that collapses (<see cref="Primitives.Pinned.CollapseExtent"/>).</param>
    /// <param name="key">The node's identity among its siblings (<see cref="VisualNode.Key"/>).</param>
    public static Pinned Pinned(VisualNode child, float offset = 0, float collapseExtent = 0, string? key = null) =>
        new Pinned(child, offset) { CollapseExtent = collapseExtent, Key = key };

    /// <summary>The viewport layer: the child escapes the page flow and paints above it.</summary>
    public static Overlay Overlay(VisualNode child, bool modal = true, string? label = null, bool alert = false,
        bool open = true, TransitionSpec? motion = null, string? key = null) =>
        new Overlay(child, modal, label, alert, open, motion) { Key = key };

    /// <summary>Floating panel positioned relative to its in-flow anchor (menus, popovers).</summary>
    public static Anchored Anchored(VisualNode anchor, VisualNode panel,
        AnchorPlacement placement = AnchorPlacement.BottomStart, Point? at = null,
        float gap = Primitives.Anchored.DefaultGap, bool open = false, Action? onDismiss = null,
        bool matchAnchorWidth = false, bool openOnHover = false,
        AnchorPanelRole panelRole = AnchorPanelRole.None, int activeIndex = -1, bool describesAnchor = false,
        BoxStyle? scrimStyle = null, TransitionSpec? motion = null, string? key = null) =>
        new Anchored(anchor, panel, placement, at, gap, open, onDismiss, matchAnchorWidth, openOnHover, panelRole,
            activeIndex, describesAnchor, scrimStyle, motion) { Key = key };

    /// <summary>Pointer-presence callback (spec S5): true on enter, false on leave.</summary>
    public static Hoverable Hoverable(VisualNode child, Action<bool> onChanged, string? key = null) =>
        new Hoverable(child, onChanged) { Key = key };

    /// <summary>Enter motion for declarative appearance (spec §06) — fade or slide-up.</summary>
    public static Presence Presence(VisualNode child, PresenceMotion enter = PresenceMotion.Fade, string? key = null) =>
        new Presence(child, enter) { Key = key };

    /// <summary>Continuous one-axis gesture (spec S9): the child follows the finger.</summary>
    public static Draggable Draggable(VisualNode child, Action<float>? onReleased = null,
        DragAxis axis = DragAxis.Vertical, float min = 0, float max = 0, float restOffset = 0,
        Action<float>? onMoved = null, bool normalized = false, bool follows = true, string? key = null) =>
        new Draggable(child, onReleased, axis, min, max, restOffset, onMoved, normalized, follows) { Key = key };

    /// <summary>Vertical drag-to-dismiss (the sheet contract).</summary>
    public static DragDismiss DragDismiss(VisualNode child, Action? onDismiss = null, string? key = null) =>
        new DragDismiss(child, onDismiss) { Key = key };

    /// <summary>
    /// Progress semantics: the child REPORTS how far along something is. Not a control — no Tab
    /// stop and no handler, which is the whole difference from <see cref="Adjustable"/>.
    /// <para>
    /// <paramref name="value"/> null is INDETERMINATE, and the role stays: "something is happening
    /// and nobody knows how far" is exactly what a reader should say. That is the inverse of the
    /// slider's rule, where a missing value means the node is not a slider at all.
    /// </para>
    /// </summary>
    public static Progress Progress(VisualNode child, string label = "", RangeValue? value = null,
        string? valueText = null, string? key = null) =>
        new Progress(child) { Label = label, Value = value, ValueText = valueText, Key = key };

    /// <summary>
    /// Live-region semantics: what changes INSIDE this subtree is announced wherever the user
    /// happens to be, and focus never moves. Announcing is not labelling — a label says what a thing
    /// IS and is read on arrival, a live region says what just HAPPENED.
    /// <para>
    /// <paramref name="urgency"/> defaults to polite because assertive is a cost every other
    /// announcement on the page pays: ask for it when the user cannot go on without hearing this,
    /// and not to be noticed. <paramref name="label"/> is what the region is FOR when the subtree
    /// alone does not say it — "Upload status" beside a bar whose own text is a percentage.
    /// </para>
    /// </summary>
    public static LiveRegion LiveRegion(VisualNode child,
        LiveRegionUrgency urgency = LiveRegionUrgency.Polite, string label = "", string? key = null) =>
        new LiveRegion(child) { Urgency = urgency, Label = label, Key = key };

    /// <summary>
    /// A labelled group: a reader hears <paramref name="label"/> as the group's name and then walks
    /// into <paramref name="child"/>. It draws nothing and adds no geometry; the heading a person
    /// sees, when there is one, is the child's own.
    /// </summary>
    public static Group Group(VisualNode child, string label = "", string? key = null) =>
        new Group(child) { Label = label, Key = key };

    /// <summary>
    /// One control of several nodes: the boxes inside <paramref name="child"/> follow its hover, its focus and its
    /// press, as a field's label and line follow the field, and its populated state: whether an entry it holds has
    /// text, or what <paramref name="populated"/> says. It draws nothing and adds no geometry. Disabled, no box inside
    /// it applies a hover, a focus or a press.
    /// </summary>
    public static Control Control(VisualNode child, bool disabled = false, bool? populated = null, string? key = null) =>
        new(child, disabled, populated) { Key = key };

    /// <summary>
    /// A subtree a reader hears as ONE stop, what its stops say joined in reading order. When a control is
    /// among them the stop is that control, named by the whole of <paramref name="child"/>: a row that draws
    /// a switch beside its label is heard as the switch. With none, it is a group named by what it says.
    /// It draws nothing and adds no geometry.
    /// </summary>
    public static MergeSemantics MergeSemantics(VisualNode child, int? headingLevel = null, string? key = null) => new MergeSemantics(child, headingLevel) { Key = key };

    /// <summary>
    /// A subtree a reader passes over, on every target: drawn for the eye and heard by no one, for what
    /// another stop already says. Wrap no control in it. <paramref name="excluding"/> false keeps the node and
    /// reads what it holds, so a subtree heard in one state and not in another keeps its shape. It draws
    /// nothing and adds no geometry.
    /// </summary>
    public static ExcludeSemantics ExcludeSemantics(VisualNode child, bool excluding = true, string? key = null) =>
        new ExcludeSemantics(child) { Excluding = excluding, Key = key };

    /// <summary>
    /// The part that names its nearest nameable, on every target: what <paramref name="child"/> says is the name a
    /// reader hears for the dialog, the group, the region or the field around it, over any label it carries. Wrap a
    /// title or a field's label in it, whatever it draws. It is no stop of its own, draws nothing and adds no geometry.
    /// <paramref name="namesContainer"/> narrows it to the container around it, never a control beside it, as a
    /// dialog's title does (<see cref="Primitives.LabelPart.NamesContainer"/>).
    /// </summary>
    public static LabelPart LabelPart(VisualNode child, bool namesContainer = false, string? key = null) =>
        new LabelPart(child, namesContainer) { Key = key };

    /// <summary>
    /// The part that describes its nearest nameable, on every target: what <paramref name="child"/> says is read after
    /// the nameable's name and state, as a field's helper or error, or a dialog's message. It is no stop of its own,
    /// draws nothing and adds no geometry.
    /// </summary>
    public static DescriptionPart DescriptionPart(VisualNode child, string? key = null) => new DescriptionPart(child) { Key = key };

    /// <summary>
    /// The child a border makes way for, on every target (<see cref="Primitives.BorderCutout"/>): the box around it
    /// whose border states <see cref="Border.Cutout"/>, at rest or in a state, leaves its top or bottom side undrawn
    /// where <paramref name="child"/> lies across it, <paramref name="padding"/> past each end, as an outlined field's
    /// label sits on its outline. It lays out as its child and draws nothing of its own.
    /// </summary>
    public static BorderCutout BorderCutout(VisualNode child, float padding = 0, string? key = null) =>
        new BorderCutout(child, padding) { Key = key };

    /// <summary>
    /// A part named by its author, on every target: <paramref name="child"/> is heard as one stop, a picture named
    /// <paramref name="label"/>, and nothing it draws is heard besides. For a composite with no words of its own, a
    /// glyph and a decoration a builder draws; inside a control named by what it holds, a <see cref="LabelPart"/> or a
    /// <see cref="DescriptionPart"/>, its label is the word it gives (#2096). Wrap no control in it. An empty label
    /// names nothing and the part reads as its child. It draws nothing and adds no geometry.
    /// </summary>
    public static Semantics Semantics(VisualNode child, string label = "", string? key = null) => new Semantics(child) { Label = label, Key = key };

    /// <summary>
    /// Arrow-key adjustment semantics: one Tab stop, arrows call back with ±1.
    /// <para>
    /// <paramref name="value"/> is what the control HOLDS, and a slider needs it —
    /// <c>role="slider"</c> requires <c>aria-valuenow</c>, so a slider built without one announces
    /// <c>group</c> instead of lying about a position it does not know. The other two roles
    /// announce a SELECTION their children already state and take none.
    /// </para>
    /// </summary>
    public static Adjustable Adjustable(VisualNode child, Action<int> onAdjust,
        RangeValue? value = null, AdjustableRole role = AdjustableRole.Slider,
        string? valueText = null, DragAxis axis = DragAxis.Horizontal, string label = "", string? key = null) =>
        new Adjustable(child, onAdjust, value, role, valueText, axis, label) { Key = key };

    /// <summary>
    /// The 2-D twin of <see cref="Adjustable"/>: one Tab stop for the whole thing, and a keyboard
    /// that moves a selection around inside it — a calendar's month, a picker's grid.
    /// <para>
    /// <paramref name="rows"/> is a structural claim rather than "what is inside": a grid whose
    /// cells are not inside rows is an invalid accessibility tree, which is why it is not called
    /// <c>children</c>. <paramref name="hasHeaderRow"/> marks row 0 as the column headers, and
    /// <paramref name="activeCell"/> is what a screen reader announces the arrows moving to —
    /// without the focus ever leaving the composite's one stop.
    /// </para>
    /// </summary>
    public static Navigable Navigable(Action<NavigableMove> onMove, IReadOnlyList<VisualNode> rows,
        string label = "", NavigableRole role = NavigableRole.Grid, bool hasHeaderRow = false,
        (int Row, int Item)? activeCell = null, Action<string>? onTextSearch = null, string? key = null) =>
        new Navigable(onMove, rows, label, role, hasHeaderRow, activeCell, onTextSearch) { Key = key };

    /// <summary>A keyboard shortcut live while this subtree is mounted (spec S8).</summary>
    public static Shortcut Shortcut(VisualNode child, KeyChord chord, Action onPressed, bool focusScoped = false,
        bool enabled = true, KeyboardConvention? convention = null, string? key = null) =>
        new Shortcut(child, chord, onPressed, focusScoped, enabled, convention) { Key = key };

    /// <summary>A subtree that adapts to the window size class (spec S6).</summary>
    public static AdaptiveNode AdaptiveNode(VisualNode compact, VisualNode? medium = null,
        VisualNode? expanded = null, string? key = null) =>
        new AdaptiveNode(compact, medium, expanded) { Key = key };

    /// <summary>A child built for the room its box is given: <paramref name="builder"/> is handed the
    /// <see cref="BoxConstraints"/>, and what it answers is the child.</summary>
    public static LayoutBuilder LayoutBuilder(Func<BoxConstraints, VisualNode> builder, string? key = null) =>
        new LayoutBuilder(builder) { Key = key };

    /// <summary>A part drawn again only when <paramref name="value"/>, everything it is drawn from, is another one:
    /// <paramref name="builder"/> draws it, and what it answered is kept meanwhile (#2288).</summary>
    public static Memo Memo(object? value, Func<VisualNode> builder, string? key = null) =>
        new Memo(value, builder) { Key = key };

    /// <summary>A child built from a value that moves to <paramref name="value"/> (#1559): <paramref name="builder"/>
    /// is handed the value at each frame, on the curve and duration of <paramref name="motion"/>, from
    /// <paramref name="from"/> when the node appears.</summary>
    public static AnimatedBuilder AnimatedBuilder(double value, Func<double, VisualNode> builder,
        MotionSpec? motion = null, double? from = null, AnimationRepeat repeat = AnimationRepeat.None,
        Action? onEnd = null, string? key = null) =>
        new AnimatedBuilder(value, builder, motion, from, repeat, onEnd) { Key = key };

    /// <summary>A child that flies to the Hero of the same <paramref name="tag"/> on the screen that takes this one's
    /// place, and from it when that screen gives way again (#1561).</summary>
    public static Hero Hero(string tag, VisualNode child, MotionSpec? motion = null, FlightPath? path = null,
        Func<HeroShuttle, VisualNode>? shuttle = null, Func<HeroPlaceholder, VisualNode>? placeholder = null,
        string? key = null) =>
        new Hero(tag, child, motion, path, shuttle, placeholder) { Key = key };

    /// <summary>Children laid out by <paramref name="layoutDelegate"/>, a delegate the app writes in C#: each child is
    /// a <see cref="LayoutId"/>, measured with the constraints the delegate chooses and placed where it says.</summary>
    public static CustomMultiChildLayout CustomMultiChildLayout(MultiChildLayoutDelegate layoutDelegate,
        string? key = null, VisualNode[]? children = null)
    {
        var node = new CustomMultiChildLayout(layoutDelegate) { Key = key };
        if (children != null)
            foreach (var child in children)
                node.Add(child);
        return node;
    }

    /// <summary>The id <paramref name="id"/> a custom layout's delegate knows <paramref name="child"/> by.</summary>
    public static LayoutId LayoutId(object id, VisualNode child, string? key = null) => new LayoutId(id, child) { Key = key };

    /// <summary>One child sized and placed by <paramref name="layoutDelegate"/>, a delegate the app writes in C#.</summary>
    public static CustomSingleChildLayout CustomSingleChildLayout(SingleChildLayoutDelegate layoutDelegate, VisualNode child, string? key = null) =>
        new CustomSingleChildLayout(layoutDelegate, child) { Key = key };

    /// <summary>A LIVE camera surface. Explicitly sized like <see cref="Image"/>, and for the same
    /// reason: layout cannot infer an extent from a source that has not answered yet. A null
    /// <paramref name="session"/> draws the placeholder, so "not started yet" needs no branch.</summary>
    public static CameraPreview CameraPreview(ICameraSession? session, float width, float height,
        CornerRadii cornerRadius = default, string label = "", string? key = null) =>
        new CameraPreview(session, width, height) { CornerRadius = cornerRadius, Label = label, Key = key };

    /// <summary>
    /// A child that moves for as long as it is on screen: the shimmer, the indeterminate bar, a
    /// live dot's pulse, a typing indicator's dots. The first five arguments are positional because
    /// none of them has a default worth guessing: a loop with no extent and no period is not a
    /// loop. <paramref name="curve"/> is linear when null, <paramref name="repeat"/> restarts each
    /// period unless it is <see cref="AnimationRepeat.Reverse"/>, <paramref name="phase"/> puts
    /// siblings in turn, and <paramref name="hideAtRest"/> is the Reduce Motion policy: a
    /// decorative shimmer or pulse ring hides, a progress bar stays, still.
    /// </summary>
    public static LoopMotion LoopMotion(VisualNode child, LoopEffect effect, float from, float to,
        int durationMs, Curve? curve = null, AnimationRepeat repeat = AnimationRepeat.Restart,
        float phase = 0, bool hideAtRest = false, string? key = null) =>
        new LoopMotion(child, effect, from, to, durationMs, curve, repeat, phase, hideAtRest) { Key = key };

    /// <summary>
    /// An EDITABLE code surface: whatever the child draws, plus the carets, the selection and a
    /// keyboard. The model is a live object the composing component OWNS and keeps — it survives
    /// the rebuild each keystroke causes, which is why it is an argument and not state this node
    /// holds. <paramref name="onChanged"/> is how that rebuild is asked for, since the model
    /// mutates outside the tree.
    /// <para>
    /// The grid the marks sit on belongs to the model (<c>CodeEditorController.Grid</c>), and the two
    /// mark colours stay on the initializer: they are one component's arithmetic against its own
    /// font and slab, not what a screen says when it places an editor.
    /// </para>
    /// </summary>
    public static CodeSurface CodeSurface(VisualNode child, ICodeSurfaceModel model,
        Action? onChanged = null, string? label = null, string? description = null,
        bool invalid = false, VisualNode? options = null, Point optionsOrigin = default, int highlightedOption = -1,
        IReadOnlyList<Positioned>? notes = null, Action<SurfaceRoom>? onRoomChanged = null, string? key = null) =>
        new CodeSurface(child, model)
        {
            OnChanged = onChanged,
            Label = label,
            Description = description,
            Invalid = invalid,
            Options = options,
            OptionsOrigin = optionsOrigin,
            HighlightedOption = highlightedOption,
            Notes = notes ?? [], OnRoomChanged = onRoomChanged, Key = key,
        };

    /// <summary>
    /// An EDITABLE SPREADSHEET surface: the grid the child draws, plus Excel's keyboard, pointer and
    /// clipboard. The model is owned and kept by the composing component, exactly as
    /// <see cref="CodeSurface"/>'s is.
    /// <para>
    /// The window the cells are placed against belongs to the model (<c>SheetController.Grid</c>), as
    /// a code surface's grid does: a scrolled sheet whose presses are read against the wrong origin
    /// selects the wrong cells, so the one thing that turns a point into a cell lives in the engine.
    /// </para>
    /// </summary>
    public static SheetSurface SheetSurface(VisualNode child, ISheetSurfaceModel model,
        Action? onChanged = null, string? label = null, VisualNode? options = null, Point optionsOrigin = default,
        int highlightedOption = -1, IReadOnlyList<Positioned>? notes = null,
        Action<SurfaceRoom>? onRoomChanged = null, string? key = null) =>
        new SheetSurface(child, model)
        {
            OnChanged = onChanged,
            Label = label,
            Options = options,
            OptionsOrigin = optionsOrigin,
            HighlightedOption = highlightedOption,
            Notes = notes ?? [], OnRoomChanged = onRoomChanged, Key = key,
        };

    /// <summary>
    /// An embedded web DOCUMENT, isolated from the tree around it —
    /// <c>WebFrame(WebContent.Url("https://…"), title: "Map")</c> or
    /// <c>WebFrame(WebContent.Document(markup), title: "Live preview")</c>.
    /// <para>
    /// Both arguments are required and neither is a knob: <see cref="WebContent"/> is what makes
    /// address-or-document a choice the type enforces instead of a precedence, and a frame with no
    /// title is one a screen reader cannot describe. <paramref name="sandbox"/> starts at scripts
    /// alone and every further capability is granted by name.
    /// </para>
    /// <para>
    /// The frame fills the room it is given until <paramref name="width"/> or <paramref name="height"/>
    /// says otherwise: a document has no extent of its own.
    /// </para>
    /// <para>
    /// <paramref name="onMessage"/> hears what the framed document posts from the frame's own origin,
    /// and <paramref name="post"/> sends it a message once per version: the framed page's side of both
    /// is <see cref="IFrameHost"/>.
    /// </para>
    /// </summary>
    public static WebFrame WebFrame(WebContent content, string title,
        WebSandbox sandbox = WebSandbox.Scripts, CornerRadii cornerRadius = default,
        Action<FrameMessage>? onMessage = null, FramePost? post = null, SizeValue? width = null,
        SizeValue? height = null, string? key = null) =>
        new WebFrame(content, title, sandbox, cornerRadius, onMessage, post, width, height) { Key = key };

    // ---- Shared component library ------------------------------------------------------------

    /// <summary>The design-system Button (spec A12) without <c>new</c>.</summary>
    public static Button Button(VisualNode child, Variant variant = Variant.Primary,
        SizeVariant? size = null, Action? onPressed = null, ButtonTheme? style = null,
        VisualNode? leading = null, bool disabled = false, bool expand = false, bool loading = false,
        string? key = null) =>
        new Button(child, variant, size, onPressed, style, leading, disabled, expand, loading)
        {
            Key = key,
        };

    /// <summary>The GDPR/LGPD consent card — drawn while the visitor's answer is unknown, gone after
    /// it; <paramref name="policyHref"/> adds the privacy-policy link the card should never lack.</summary>
    public static CookieConsent CookieConsent(string? policyHref = null, VisualNode? title = null,
        VisualNode? content = null, VisualNode? accept = null, VisualNode? reject = null, VisualNode? policy = null,
        NoticeTheme? style = null, string? key = null) =>
        new CookieConsent(policyHref, title, content, accept, reject, policy, style) { Key = key };

    /// <summary>The surface container (spec A13).</summary>
    public static Card Card(VisualNode child, CardKind kind = CardKind.Elevated, CardTheme? style = null, string? key = null) =>
        new Card(child, kind, style) { Key = key };

    /// <summary>Compact tag/filter control.</summary>
    public static Chip Chip(VisualNode child, ChipKind kind = ChipKind.Filter, bool selected = false,
        Action? onPressed = null, Action? onRemove = null, VisualNode? avatar = null, ChipTheme? style = null,
        Variant variant = Variant.Secondary, bool disabled = false, string? key = null) =>
        new Chip(child, kind, selected, onPressed, onRemove, avatar, style, variant, disabled) { Key = key };

    /// <summary>Count badge (spec A11).</summary>
    public static Badge Badge(int count = 0, int max = 99, Variant variant = Variant.Destructive,
        BadgeTheme? style = null, bool neutral = false, bool dot = false, bool ring = false, string? key = null) =>
        new Badge(count, max, variant, style, neutral, dot, ring) { Key = key };

    /// <summary>
    /// The COUNTLESS badge (spec A11) — a bare dot that says "something changed here" without
    /// saying how much. Named rather than mirrored for the same reason <see cref="Gap"/> is: it
    /// wraps a static factory (<c>Badge.AsDot</c>), and the mirrored <c>Badge(count, …)</c> above
    /// shadows the type, so <c>Badge.AsDot()</c> stops compiling in any file importing this
    /// surface — which is every file of a consumer's project.
    /// </summary>
    public static Badge DotBadge(Variant variant = Variant.Destructive, string? key = null) =>
        // Fully qualified deliberately: the shadowing bites INSIDE this class too.
        eQuantic.UI.Components.Badge.AsDot(variant, key);

    /// <summary>Initials avatar: its <paramref name="child"/> is drawn whole, and none draws the person glyph.</summary>
    public static Avatar Avatar(VisualNode? child = null, SizeVariant size = SizeVariant.Medium,
        string? name = null, BadgeTheme? style = null, ImageSource? imageSource = null,
        PresenceStatus status = PresenceStatus.None, string? key = null) =>
        new Avatar(child, size, name, style, imageSource, status) { Key = key };

    /// <summary>Inline status banner.</summary>
    public static Banner Banner(Variant status, VisualNode title, VisualNode? content = null,
        NoticeTheme? style = null, Button? primaryAction = null, Button? secondaryAction = null,
        Action? onDismiss = null, string? key = null) =>
        new Banner(status, title, content, style, primaryAction, secondaryAction, onDismiss) { Key = key };

    /// <summary>A check, with the tail a form row needs: the title beside the box, which names it, the disabled bit
    /// a batch operation turns on across a whole list, and the label a reader hears where no words are drawn beside
    /// the box (#2432).</summary>
    public static Checkbox Checkbox(bool @checked, Action? onChanged = null, VisualNode? title = null,
        SelectionControlsTheme? style = null, bool disabled = false, string? label = null, bool error = false,
        bool indeterminate = false, string? key = null) =>
        new Checkbox(@checked, onChanged, title, style, disabled, label, error, indeterminate) { Key = key };

    /// <summary>One choice of several, every option a radio named by its entry in
    /// <paramref name="options"/>; <paramref name="optionBuilder"/> draws what an option shows, by its
    /// index, beside the ring the group keeps.</summary>
    public static RadioGroup RadioGroup(IReadOnlyList<string> options, int selected, Action<int>? onChanged = null,
        VisualNode? title = null, Func<int, VisualNode>? optionBuilder = null, SelectionControlsTheme? style = null,
        bool disabled = false, string? key = null) =>
        new RadioGroup(options, selected, onChanged, title, optionBuilder, style) { Disabled = disabled, Key = key };

    /// <summary>Binary toggle. <paramref name="label"/> is what assistive tech announces — a list of
    /// switches with no names is a list of identical controls — and <paramref name="disabled"/> is
    /// what makes them inert while a batch applies.</summary>
    public static Switch Switch(bool on, Action? onChanged = null, SelectionControlsTheme? style = null,
        string? label = null, bool disabled = false, string? key = null) =>
        new Switch(on, onChanged, style) { Label = label, Disabled = disabled, Key = key };

    /// <summary>Continuous value control.</summary>
    public static Slider Slider(float value, Action<float>? onChanged = null,
        SelectionControlsTheme? style = null, float min = 0, float max = 1, float step = 0, string label = "",
        string? valueText = null, bool disabled = false, Variant variant = Variant.Primary, string? key = null) =>
        new Slider(value, onChanged, style)
        {
            Min = min,
            Max = max,
            Step = step,
            Label = label,
            // The value IN WORDS — "R$ 400" for 400. Reachable HERE because the factory is the
            // authoring surface: a control whose factory cannot express its own configuration
            // leaves `new` as the only way to write it, which is the one thing the authoring rule
            // forbids. UI.Switch already carried its label and disabled the same way.
            ValueText = valueText,
            Disabled = disabled,
            Variant = variant, Key = key,
        };

    /// <summary>Discrete increment/decrement control.</summary>
    public static Stepper Stepper(int value, Action<int>? onChanged = null, SegmentedTheme? style = null,
        int min = int.MinValue, int max = int.MaxValue, int step = 1, SizeVariant? size = null,
        bool disabled = false, string suffix = "", string label = "", string? key = null) =>
        new Stepper(value, onChanged, style, min, max, step, size, disabled, suffix, label) { Key = key };

    /// <summary>An amount of money in a currency's minor units, typed in the culture's way.</summary>
    public static MoneyInput MoneyInput(long? amount, Action<long?>? onChanged, VisualNode? title, Currency currency,
        long? min = null, long? max = null, string? placeholder = null, VisualNode? helper = null,
        VisualNode? error = null, SizeVariant? size = null, InputTheme? style = null,
        string? semanticLabel = null, bool disabled = false, FocusNode? focusNode = null, bool autofocus = false,
        string? key = null) =>
        new MoneyInput(amount, onChanged, title, currency, min, max, placeholder, helper, error, size, style,
            semanticLabel, disabled, focusNode, autofocus) { Key = key };

    /// <summary>A whole number with its unit beside it, typed in the culture's way.</summary>
    public static NumberInput NumberInput(int? value, Action<int?>? onChanged, VisualNode? title, string unit = "",
        int? min = null, int? max = null, string? placeholder = null, VisualNode? helper = null,
        VisualNode? error = null, SizeVariant? size = null, InputTheme? style = null,
        string? semanticLabel = null, bool disabled = false, FocusNode? focusNode = null, bool autofocus = false,
        string? key = null) =>
        new NumberInput(value, onChanged, title, unit, min, max, placeholder, helper, error, size, style,
            semanticLabel, disabled, focusNode, autofocus) { Key = key };

    /// <summary>A date, typed or picked from a calendar. <paramref name="titleHidden"/> draws no title, for a
    /// form that lays its own, and <paramref name="semanticLabel"/> names the field then (#1780, #1609).</summary>
    public static DatePicker DatePicker(DateOnly? selected = null, Action<DateOnly>? onChanged = null,
        DateOnly? min = null, DateOnly? max = null, VisualNode? title = null,
        InputTheme? style = null, CalendarTheme? calendarStyle = null, DayOfWeek? firstDayOfWeek = null,
        string? semanticLabel = null, bool titleHidden = false, bool disabled = false, FocusNode? focusNode = null,
        bool autofocus = false, string? key = null) =>
        new DatePicker(selected, onChanged, min, max, title, style, calendarStyle, firstDayOfWeek, semanticLabel,
            titleHidden, disabled, focusNode, autofocus) { Key = key };

    /// <summary>A time of day, picked from a list of slots. Its <paramref name="title"/> is drawn above it and names it,
    /// and <paramref name="semanticLabel"/> names it over the title (#2061).</summary>
    public static TimePicker TimePicker(TimeOnly? selected = null, Action<TimeOnly>? onChanged = null,
        int stepMinutes = 30, TimeOnly? min = null, TimeOnly? max = null, VisualNode? title = null,
        InputTheme? style = null, string? semanticLabel = null, bool disabled = false, string? key = null) =>
        new TimePicker(selected, onChanged, stepMinutes, min, max, title, style, semanticLabel, disabled) { Key = key };

    /// <summary>A moment — the date and the time, as one value. <paramref name="titleHidden"/> draws neither
    /// title, for a form that lays its own, and the semantic labels name the two fields then (#1780, #1609).
    /// <paramref name="focusNode"/> holds the focus of the two, and <paramref name="autofocus"/> and its request put the
    /// keyboard in the date (#1900).</summary>
    public static DateTimePicker DateTimePicker(DateTime? selected = null, Action<DateTime>? onChanged = null,
        DateTime? min = null, DateTime? max = null, int stepMinutes = 30,
        VisualNode? dateTitle = null, VisualNode? timeTitle = null, InputTheme? style = null,
        CalendarTheme? calendarStyle = null, DayOfWeek? firstDayOfWeek = null, string? dateSemanticLabel = null,
        string? timeSemanticLabel = null, bool titleHidden = false, bool disabled = false, FocusNode? focusNode = null,
        bool autofocus = false, string? key = null) =>
        new DateTimePicker(selected, onChanged, min, max, stepMinutes, dateTitle, timeTitle, style, calendarStyle,
            firstDayOfWeek, dateSemanticLabel, timeSemanticLabel, titleHidden, disabled, focusNode, autofocus) { Key = key };

    /// <summary>A month at a time — the grid a date is picked from.</summary>
    public static Calendar Calendar(DateOnly? selected = null, Action<DateOnly>? onChanged = null,
        DateOnly? min = null, DateOnly? max = null, CalendarTheme? style = null, DayOfWeek? firstDayOfWeek = null,
        string? label = null, string? key = null) =>
        new Calendar(selected, onChanged, min, max, style, firstDayOfWeek, label) { Key = key };

    /// <summary>One choice out of a dropdown list: the ungrouped <paramref name="options"/> first, then
    /// each of <paramref name="groups"/> under its heading, one index across them all. <paramref name="title"/> is
    /// drawn above it and names it; <paramref name="titleHidden"/> draws no title, for a form that lays its own, and
    /// <paramref name="semanticLabel"/> names it then (#1838, #2061).</summary>
    public static Select Select(IReadOnlyList<string>? options = null, int selectedIndex = -1,
        Action<int>? onChanged = null, VisualNode? hint = null, IReadOnlyList<OptionGroup>? groups = null,
        InputTheme? style = null, Func<int, VisualNode>? optionBuilder = null, VisualNode? title = null,
        string? semanticLabel = null, bool titleHidden = false, bool disabled = false, string? key = null) =>
        new Select(options, selectedIndex, onChanged, hint, groups, style, optionBuilder, title, semanticLabel,
            titleHidden, disabled) { Key = key };

    /// <summary>The full text field: title, helper, error, leading icon, and a trailing SLOT
    /// for whatever belongs at the end of the row — a picker's opener, a clear affordance.
    /// <paramref name="titleHidden"/> draws no title, for a form that lays its own, and
    /// <paramref name="semanticLabel"/> names the field then (#1780, #1609). <paramref name="focusNode"/> holds its
    /// focus (#1900): <c>email.RequestFocus()</c> puts the keyboard in it. <paramref name="lines"/> above one is a field
    /// that many lines tall, where Enter writes a line (#2836).</summary>
    public static TextInput TextInput(string value, Action<string>? onChanged = null, VisualNode? title = null,
        string? placeholder = null, VisualNode? helper = null, VisualNode? error = null,
        VisualNode? leading = null, SizeVariant? size = null, VisualNode? trailing = null,
        TextEntryKind kind = TextEntryKind.Text, string? prefix = null, string? suffix = null,
        InputTheme? style = null, string? semanticLabel = null, bool disabled = false, bool autofocus = false,
        bool obscure = false, FocusNode? focusNode = null, ITextInputFormatter? formatter = null,
        int lines = 1, bool readOnly = false, VisualNode? counter = null, bool titleHidden = false, string? key = null) =>
        new TextInput(value, onChanged, title, placeholder, helper, error, leading, size, trailing, kind, prefix, suffix,
            style, semanticLabel, disabled, autofocus, obscure, focusNode, formatter, lines, readOnly, counter)
        {
            TitleHidden = titleHidden, Key = key,
        };

    /// <summary>The decoration of a field around a control of the app's own: its title, container, affixes and supporting
    /// line, drawn from the theme's fields.</summary>
    public static Field Field(VisualNode child, VisualNode? title = null, VisualNode? helper = null, VisualNode? error = null,
        VisualNode? leading = null, VisualNode? trailing = null, VisualNode? prefix = null, VisualNode? suffix = null,
        VisualNode? placeholder = null, VisualNode? counter = null, bool? populated = null, bool disabled = false,
        bool readOnly = false, bool titleHidden = false, SizeVariant? size = null, InputTheme? style = null,
        bool titleNames = true, bool multiline = false, Func<VisualNode, VisualNode>? containerBuilder = null,
        string? key = null) =>
        new Field(child, title, helper, error, leading, trailing, prefix, suffix, placeholder, counter, populated, disabled,
            readOnly, titleHidden, size, style, titleNames, multiline, containerBuilder)
        {
            Key = key,
        };

    /// <summary>The search entry. Null placeholder = the SDK's localized default.</summary>
    public static SearchField SearchField(string query, Action<string>? onChanged = null,
        string? placeholder = null, Action? onSubmit = null, InputTheme? style = null, FocusNode? focusNode = null,
        bool autofocus = false, string? key = null) =>
        new SearchField(query, onChanged, placeholder, onSubmit, style, focusNode, autofocus) { Key = key };

    /// <summary>
    /// Linear progress; null value = INDETERMINATE, which is a state the role reports rather than a
    /// value that went missing.
    /// </summary>
    public static ProgressBar ProgressBar(float? value = null, Variant variant = Variant.Primary,
        ProgressTheme? style = null, string label = "", string? valueText = null, bool prominent = false, string? key = null) =>
        new ProgressBar(value, variant, style) { Label = label, ValueText = valueText, Prominent = prominent, Key = key };

    /// <summary>Hairline separator.</summary>
    public static Divider Divider(DividerInset inset = DividerInset.None,
        DividerAxis axis = DividerAxis.Horizontal, ListTheme? style = null, string? key = null) =>
        new Divider(inset, axis, style) { Key = key };

    /// <summary>A markdown document, rendered as the design system — themed by the app's own
    /// <c>IAppTheme</c> like every other component on the page.</summary>
    public static Markdown Markdown(string source, MarkdownTheme? style = null, string? key = null) => new Markdown(source, style) { Key = key };

    /// <summary>A mermaid diagram drawn by the design system — flowcharts and sequence diagrams
    /// as Boxes, Text and Vectors, on web and Photon alike. Unknown grammars show as code.</summary>
    public static Mermaid Mermaid(string source, string? key = null) => new Mermaid(source) { Key = key };

    /// <summary>The language switch — swaps the app's culture through the host's own controller
    /// (re-render on web, repaint on native), no reload either way.</summary>
    public static CultureSwitcher CultureSwitcher(IReadOnlyList<CultureOption> options, SegmentedTheme? style = null,
        VisualNode? icon = null, SizeVariant size = SizeVariant.Small,
        CultureSwitcherShape shape = CultureSwitcherShape.Auto, Action<string>? onChanged = null, string? key = null) =>
        new CultureSwitcher(options, style, icon, size, shape, onChanged) { Key = key };

    /// <summary>
    /// Icon-only button; the label is what assistive tech announces and is never optional — an
    /// icon-only button is the one control with no text of its own to fall back on.
    /// <para>
    /// Takes its icon as a NODE, and mirrors the constructor exactly, because both rules that
    /// govern this surface point the same way: a transpiled component gets ONE JS constructor, and
    /// a factory mirrors its constructor parameter-for-parameter so named arguments carry between
    /// the two forms. `Icon(Icons.Close)` and `Icon(LucideIcons.Search)` are how a glyph becomes
    /// one, which is the same shape every other node uses, and any node of the developer's own
    /// serves as well (#2091).
    /// </para>
    /// </summary>
    public static IconButton IconButton(VisualNode icon, string label,
        IconButtonKind kind = IconButtonKind.Standard, SizeVariant? size = null,
        Action? onPressed = null, IconButtonTheme? style = null, VisualNode? selectedIcon = null,
        bool disabled = false, bool selected = false, string? key = null) =>
        new IconButton(icon, label, kind, size, onPressed, style, selectedIcon, disabled, selected) { Key = key };

    /// <summary>The nothing-here state (spec B12).</summary>
    public static EmptyState EmptyState(VisualNode icon, VisualNode title, VisualNode? content = null,
        BadgeTheme? style = null, Button? action = null, Button? secondaryAction = null, string? key = null) =>
        new EmptyState(icon, title, content, style, action, secondaryAction) { Key = key };

    /// <summary>The segmented picker (spec B7) — one row of mutually exclusive choices.
    /// <paramref name="stretch"/> is the tail: true fills the width evenly (the default a settings
    /// row wants), false lets the control size to its content (what a tab strip above a panel
    /// wants).</summary>
    public static SegmentedControl SegmentedControl(IReadOnlyList<string> segments, int selectedIndex,
        Action<int>? onChanged = null, SegmentedTheme? style = null, Func<int, VisualNode>? segmentBuilder = null,
        bool stretch = true, SizeVariant? size = null, bool disabled = false, string? key = null) =>
        new SegmentedControl(segments, selectedIndex, onChanged, style, segmentBuilder, stretch, size, disabled)
        {
            Key = key,
        };

    /// <summary>Horizontal tab strip.</summary>
    public static Tabs Tabs(IReadOnlyList<string> labels, int selected, Action<int>? onSelect = null,
        NavigationTheme? style = null, Func<int, VisualNode>? tabBuilder = null, string? key = null) =>
        new Tabs(labels, selected, onSelect, style, tabBuilder) { Key = key };

    /// <summary>The phone's destination bar (spec B4) — 3-5 destinations across the bottom.</summary>
    public static BottomNavigation BottomNavigation(IReadOnlyList<NavItem> items, int selected,
        Action<int>? onSelect = null, NavigationTheme? style = null, Func<int, VisualNode>? destinationBuilder = null, string? key = null) =>
        new BottomNavigation(items, selected, onSelect, style, destinationBuilder) { Key = key };

    /// <summary>The same destinations stood on their side for a wide window (spec B4). Inside an AdaptiveNode, hand
    /// this and the bar items built for each arm: an item carries nodes, and a node belongs to one tree.</summary>
    public static NavigationRail NavigationRail(IReadOnlyList<NavItem> items, int selected,
        Action<int>? onSelect = null, NavigationTheme? style = null, Func<int, VisualNode>? destinationBuilder = null,
        VisualNode? leading = null, MainAlign alignment = MainAlign.Start, string? key = null) =>
        new NavigationRail(items, selected, onSelect, style, destinationBuilder, leading, alignment) { Key = key };

    /// <summary>The sliding panel for everything past a rail's worth of destinations.</summary>
    public static Drawer Drawer(VisualNode content, bool open, Action? onDismiss = null, ModalTheme? style = null,
        DrawerEdge edge = DrawerEdge.Start, float width = 320, string? key = null) =>
        new Drawer(content, open, onDismiss, style, edge, width) { Key = key };

    /// <summary>The bar across the top of a screen (spec B3): its title, leading slot and actions are nodes, and the
    /// title is one heading, the screen's level 1 unless <paramref name="headingLevel"/> says another: a bar over a part
    /// of the screen, beside the bar that names it, is a 2.</summary>
    public static AppBar AppBar(VisualNode title, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null,
        NavigationTheme? style = null, int headingLevel = 1, string? key = null) =>
        new AppBar(title, leading, actions, style, headingLevel) { Key = key };

    /// <summary>WHERE you are in a hierarchy (spec B20), and the way back up: a link for each ancestor, the
    /// current page last.</summary>
    public static Breadcrumb Breadcrumb(IReadOnlyList<Crumb> crumbs, NavigationTheme? style = null,
        Func<int, VisualNode>? crumbBuilder = null, string? key = null) =>
        new Breadcrumb(crumbs, style, crumbBuilder) { Key = key };

    /// <summary>Page navigation for a set too large to scroll (spec B19): Previous, the windowed page numbers and
    /// Next. A static of <see cref="Components.Pagination"/> is reached by its namespace where the surface is
    /// imported.</summary>
    public static Pagination Pagination(int pageCount, int currentPage, Action<int>? onChanged = null,
        NavigationTheme? style = null, string? key = null) =>
        new Pagination(pageCount, currentPage, onChanged, style) { Key = key };

    /// <summary>The dot row under a pager (spec B16): WHERE you are in a short, ordered set.</summary>
    public static PageIndicator PageIndicator(int count, int currentIndex, Action<int>? onSelected = null,
        NavigationTheme? style = null, Variant variant = Variant.Primary, string? key = null) =>
        new PageIndicator(count, currentIndex, onSelected, style, variant) { Key = key };

    /// <summary>One row of a list (spec B7), with a slot before its words (<paramref name="leading"/>) and one after them
    /// (<paramref name="trailing"/>).</summary>
    public static ListItem ListItem(VisualNode title, VisualNode? subtitle = null, Action? onPressed = null,
        ListTheme? style = null, VisualNode? leading = null, VisualNode? trailing = null, float leadingWidth = 24,
        int subtitleLines = 1, bool selected = false, bool disabled = false, string? key = null) =>
        new ListItem(title, subtitle, onPressed, style, leading, trailing, leadingWidth, subtitleLines, selected,
            disabled) { Key = key };

    /// <summary>A list built ON DEMAND from an index, for a collection too long to materialize.</summary>
    public static ListView ListView(int count, float itemExtent, Func<int, VisualNode> itemBuilder,
        SizeValue width = default, SizeValue height = default, int overscan = 3, string? key = null) =>
        new ListView(count, itemExtent, itemBuilder, width, height, overscan) { Key = key };

    /// <summary>A scroll view of slivers along one axis, each building only what is in view: lists one after another,
    /// and an app's own slivers (#2065). <paramref name="cacheExtent"/> is how far beyond each edge content stays
    /// built, in points.</summary>
    public static CustomScrollView CustomScrollView(IReadOnlyList<Sliver> slivers, SizeValue width = default,
        SizeValue height = default, float cacheExtent = 250, string? key = null) =>
        new CustomScrollView(slivers) { Width = width, Height = height, CacheExtent = cacheExtent, Key = key };

    /// <summary>A tree of nodes, loaded as they open, walked by the keyboard as the WAI-ARIA tree pattern;
    /// given a height, it scrolls and keeps the keyboard's item in view (#1530). Its nodes are renamed and
    /// created in place, open a menu each, and its rows are built by the app when it gives a builder (#1532).
    /// Given <paramref name="onMoved"/>, its nodes move by drag and by keyboard, before, after or inside another
    /// (#1533).</summary>
    public static TreeView TreeView(IReadOnlyList<TreeNode> roots, string? selectedKey = null,
        Action<TreeNode>? onPressed = null, ListTheme? style = null,
        Func<TreeNode, Task<IReadOnlyList<TreeNode>>>? loadChildren = null,
        Action<TreeNode, bool>? onToggled = null, IReadOnlyList<string>? expandedKeys = null,
        IReadOnlyList<string>? revealPath = null, string label = "", SizeValue? height = null,
        Func<TreeRowState, VisualNode>? rowBuilder = null,
        Func<TreeNode, string, Task>? onRenamed = null, Func<TreeNode, string, Task>? onCreated = null,
        TreeEditRequest? edit = null, TreeReloadRequest? reload = null, IReadOnlyList<string>? busyKeys = null,
        Func<TreeNode, IReadOnlyList<MenuItem>>? menuBuilder = null, Action<TreeNode, int>? onMenuSelect = null,
        Func<TreeMove, Task>? onMoved = null, Func<TreeMove, bool>? canMove = null, SizeValue? width = null,
        string? key = null) =>
        new TreeView(roots, selectedKey, onPressed, style, loadChildren, onToggled, expandedKeys, revealPath, label,
            height, rowBuilder, onRenamed, onCreated, edit, reload, busyKeys, menuBuilder, onMenuSelect, onMoved,
            canMove, width) { Key = key };

    /// <summary>A list beside a detail on a wide window, one pane at a time on a phone (spec B4).
    /// The panes and their titles arrive as BUILDERS, one call per shape that shows them.
    /// <paramref name="placeholder"/> is what a wide window shows beside the list with nothing chosen, and
    /// <paramref name="twoPaneFrom"/> is the width the two panes take over at. <paramref name="headingLevel"/> is the
    /// level of the title that names it, the detail's one below the list's while both are on screen.</summary>
    public static ListDetail ListDetail(Func<VisualNode> list, Func<VisualNode>? detail = null,
        Action? onBack = null, Func<VisualNode?>? listTitle = null, Func<VisualNode?>? title = null,
        ListTheme? style = null, VisualNode? placeholder = null, float listWidth = 360,
        float twoPaneFrom = WindowSizeClasses.ExpandedMinDp, int headingLevel = 1, string? key = null) =>
        new ListDetail(list, detail, onBack, listTitle, title, style, placeholder, listWidth, twoPaneFrom, headingLevel)
        {
            Key = key,
        };

    /// <summary>Modal dialog with its action row.</summary>
    public static Dialog Dialog(VisualNode title, VisualNode content, DialogAction[] actions,
        bool dismissible = false, Action? onDismiss = null, ModalTheme? style = null, string? key = null) =>
        new Dialog(title, content, actions, dismissible, onDismiss, style) { Key = key };

    /// <summary>Transient confirmation (spec B15).</summary>
    public static Toast Toast(VisualNode content, Variant status = Variant.Info,
        VisualNode? action = null, Action? onAction = null, NoticeTheme? style = null, string? key = null) =>
        new Toast(content, status, action, onAction, style) { Key = key };

    /// <summary>Hover hint anchored to its child.</summary>
    public static Tooltip Tooltip(VisualNode child, VisualNode message, MenuTheme? style = null,
        AnchorPlacement placement = AnchorPlacement.TopCenter, string? key = null) =>
        new Tooltip(child, message, style, placement) { Key = key };

    /// <summary>Loading placeholder (spec B16).</summary>
    public static Skeleton Skeleton(SkeletonShape shape, float width, float height = 0,
        ProgressTheme? style = null, string? key = null) =>
        new Skeleton(shape, width, height, style) { Key = key };

    /// <summary>
    /// A table that builds only the cells in view: the extents of its <paramref name="rows"/> and
    /// <paramref name="columns"/>, and the cell at a row and a column, its leading rows and columns
    /// pinned, scrolling both axes in a <see cref="TableViewport"/>. In a table or a grid
    /// (<paramref name="role"/>), <paramref name="cellRole"/> says what each cell is, and in a grid
    /// <paramref name="selected"/> which are in the selection and <paramref name="current"/> the one the
    /// next key acts on.
    /// </summary>
    public static TableView TableView(TableSpans rows, TableSpans columns, Func<int, int, VisualNode?> cellBuilder,
        int pinnedRows = 0, int pinnedColumns = 0, int overscan = 3, SizeValue width = default,
        SizeValue height = default, IReadOnlyList<TableViewCell>? marks = null, TableScrollRequest? request = null,
        Action<TableOffset>? onScrolled = null, Action<Size>? onViewportChanged = null, string? label = null,
        bool canRequestFocus = true, TableScroll? scroll = null, TableRole role = TableRole.Group,
        Func<int, int, TableCellRole>? cellRole = null, Func<int, int, bool>? selected = null,
        TableRange? current = null, string? key = null) =>
        new TableView(rows, columns, cellBuilder)
        {
            PinnedRows = pinnedRows,
            PinnedColumns = pinnedColumns,
            Overscan = overscan,
            Width = width,
            Height = height,
            Marks = marks,
            Request = request,
            OnScrolled = onScrolled,
            OnViewportChanged = onViewportChanged,
            Label = label,
            CanRequestFocus = canRequestFocus,
            Scroll = scroll,
            Role = role,
            CellRole = cellRole,
            Selected = selected,
            Current = current, Key = key,
        };

    /// <summary>A list whose items a pointer and the keyboard put in order, and which takes the items of the lists
    /// of its group; the drop is the app's to apply (#1535). Each step of the keyboard's is said in
    /// <paramref name="announcements"/>, the SDK's words in the reader's culture when the app gives none (#1564), and a
    /// carried item looks as <paramref name="style"/> says over the theme's look (#1602). Above 0,
    /// <paramref name="indent"/> gives the items depths, one per its distance across the axis (#1594).</summary>
    public static Sortable Sortable(VisualNode child, string id, Action<SortDrop> onDropped,
        SortAnnouncements? announcements = null, SortableTheme? style = null, string group = "",
        DragAxis axis = DragAxis.Vertical, bool nests = false, Action<SortDrop?>? onHovered = null,
        Func<SortDrop, bool>? accepts = null, bool enabled = true, string label = "", float indent = 0, string? key = null) =>
        new Sortable(child, id, onDropped, announcements ?? SdkStrings.Sorting, style)
        {
            Label = label,
            Indent = indent,
            Group = group,
            Axis = axis,
            Nests = nests,
            OnHovered = onHovered,
            Accepts = accepts,
            Enabled = enabled, Key = key,
        };

    /// <summary>One item of a <see cref="Primitives.Sortable"/>, named by its id in what the list reports, and by
    /// <paramref name="name"/>, when given, in what the keyboard's steps say; at <paramref name="depth"/> in a list
    /// whose items have depths (#1594).</summary>
    public static SortableItem SortableItem(VisualNode child, string id, bool enabled = true, string name = "", int depth = 0, string? key = null) =>
        new SortableItem(child, id) { Enabled = enabled, Name = name, Depth = depth, Key = key };

    /// <summary>An area items are carried over and dropped on wherever in it the person lets go (#2117), named by its
    /// id in what it reports, which takes the items of every zone of its <paramref name="group"/>. A place is measured
    /// from the zone's top and reading start and snapped to its <paramref name="step"/>, which the keyboard moves an
    /// item by; a reader hears each step in <paramref name="announcements"/>, the SDK's words in the reader's culture
    /// when the app gives none, with the place in the app's words from <paramref name="describes"/>.</summary>
    public static DropZone DropZone(VisualNode child, string id, Action<ZoneDrop> onDropped,
        ZoneAnnouncements? announcements = null, string group = "", Size step = default,
        Action<ZoneDrop?>? onHovered = null, Func<ZoneDrop, bool>? accepts = null, Func<ZoneDrop, string>? describes = null,
        bool enabled = true, string label = "", string? key = null) =>
        new DropZone(child, id, onDropped, announcements ?? SdkStrings.Zones)
        {
            Group = group,
            Step = step,
            OnHovered = onHovered,
            Accepts = accepts,
            Describes = describes,
            Enabled = enabled,
            Label = label, Key = key,
        };

    /// <summary>One item carried over a <see cref="Primitives.DropZone"/>, named by its id in what the zone reports,
    /// and by <paramref name="name"/>, when given, in what the keyboard's steps say.</summary>
    public static DragItem DragItem(VisualNode child, string id, bool enabled = true, string name = "", string? key = null) =>
        new DragItem(child, id) { Enabled = enabled, Name = name, Key = key };

    /// <summary>
    /// An area a person drops files onto: <paramref name="onDropped"/> hands over what landed, and
    /// <paramref name="onDragOverChanged"/> says when files are carried over it, so the caller can
    /// paint the invitation. Put a button that asks an <c>IFilePicker</c> beside it: dropping is a
    /// pointer's gesture, and the button is what a keyboard reaches.
    /// </summary>
    public static DropTarget DropTarget(VisualNode child, Action<IReadOnlyList<PickedFile>> onDropped,
        Action<bool>? onDragOverChanged = null, bool enabled = true, string? key = null) =>
        new DropTarget(child, onDropped) { OnDragOverChanged = onDragOverChanged, Enabled = enabled, Key = key };

    /// <summary>
    /// What a person can ask the menu of: <paramref name="onRequested"/> hears a secondary click, a finger held
    /// still, or the menu key or Shift+F10 with the focus inside, with where in the child's box the pointer asked
    /// (none for the keyboard). Open a menu there with an <c>Anchored</c> placed <c>At</c> that point, or use
    /// <c>ContextMenu</c>, which does it.
    /// </summary>
    public static ContextTarget ContextTarget(VisualNode child, Action<ContextRequest> onRequested, bool enabled = true, string? key = null) =>
        new ContextTarget(child, onRequested) { Enabled = enabled, Key = key };

    /// <summary>
    /// <paramref name="child"/>, hearing the raw pointer over it in its own coordinates: a press, its moves and its
    /// end (followed wherever it goes), its cancel, a mouse or a pen passing over, and a wheel or a trackpad.
    /// <paramref name="behavior"/> says where it hears: only where the child is hit (the default), anywhere in its
    /// box hiding the listeners behind it, or anywhere in its box letting them hear too. It only listens: what is
    /// inside still presses and scrolls. With <paramref name="holdsPointer"/>, a mouse drag that went down on it holds
    /// the pointer until its end, so it never stops at the screen's edge: the cursor hides, the moves keep coming and
    /// each one's <see cref="PointerEvent.Delta"/> says how far it went. Two fingers on a trackpad are a gesture that
    /// carries, scales and turns (<paramref name="onPointerPanZoomUpdate"/>), and a listener that hears none of it hears
    /// them scroll.
    /// </summary>
    public static Listener Listener(VisualNode child,
        Action<PointerEvent>? onPointerDown = null,
        Action<PointerEvent>? onPointerMove = null,
        Action<PointerEvent>? onPointerUp = null,
        Action<PointerEvent>? onPointerCancel = null,
        Action<PointerEvent>? onPointerHover = null,
        Action<PointerEvent>? onPointerScroll = null,
        Action<PointerEvent>? onPointerPanZoomStart = null,
        Action<PointerEvent>? onPointerPanZoomUpdate = null,
        Action<PointerEvent>? onPointerPanZoomEnd = null,
        HitTestBehavior behavior = HitTestBehavior.DeferToChild,
        bool holdsPointer = false, string? key = null) =>
        new Listener(child)
        {
            OnPointerDown = onPointerDown,
            OnPointerMove = onPointerMove,
            OnPointerUp = onPointerUp,
            OnPointerCancel = onPointerCancel,
            OnPointerHover = onPointerHover,
            OnPointerScroll = onPointerScroll,
            OnPointerPanZoomStart = onPointerPanZoomStart,
            OnPointerPanZoomUpdate = onPointerPanZoomUpdate,
            OnPointerPanZoomEnd = onPointerPanZoomEnd,
            Behavior = behavior,
            HoldsPointer = holdsPointer, Key = key,
        };

    /// <summary>
    /// <paramref name="child"/>, with gestures of the app's own over it: each of <paramref name="gestures"/> makes a
    /// recognizer, written in C# from the raw pointer, which the detector keeps across rebuilds and which competes
    /// for each pointer that goes down on it with the SDK's own gestures under it. <paramref name="behavior"/> says
    /// where it is hit, as a listener's does.
    /// </summary>
    public static RawGestureDetector RawGestureDetector(VisualNode child,
        IReadOnlyList<GestureRecognizerFactory> gestures,
        HitTestBehavior behavior = HitTestBehavior.DeferToChild, string? key = null) =>
        new RawGestureDetector(child, gestures) { Behavior = behavior, Key = key };

    /// <summary>
    /// <paramref name="child"/>, whose focus <paramref name="focusNode"/> holds (#1897): the node asks for the keyboard
    /// on the child's first stop, tells when the child has it, and Tab reaches it in the tree's order. A child with no
    /// control of its own becomes a stop itself. Given no node, the realizer keeps one at this position.
    /// <paramref name="autofocus"/> asks for the keyboard once, when it first appears, unless somebody is typing inside the
    /// nearest <see cref="FocusScope"/>, and of several the first in the tree's order takes it;
    /// <paramref name="onFocusChange"/> hears <see cref="FocusNode.HasFocus"/> when
    /// it changes; <paramref name="canRequestFocus"/> and <paramref name="skipTraversal"/> are written onto the node
    /// at every build when given.
    /// </summary>
    public static Focus Focus(VisualNode child, FocusNode? focusNode = null, bool autofocus = false,
        Action<bool>? onFocusChange = null, bool? canRequestFocus = null, bool? skipTraversal = null, string? key = null) =>
        new Focus(child, focusNode, autofocus, onFocusChange, canRequestFocus, skipTraversal) { Key = key };

    /// <summary>
    /// <paramref name="child"/>, a group of stops the focus walks inside, held by <paramref name="node"/> (#1897): Tab
    /// goes through its traversable stops, and <paramref name="traversalEdgeBehavior"/> says what it does past the last
    /// one: wrap (the default), stay, or go on in the scope around this one. A move by direction
    /// (<see cref="FocusNode.FocusInDirection"/>) keeps inside it too, and <paramref name="directionalTraversalEdgeBehavior"/>
    /// says what it does when no stop lies that way: stay (the default), wrap, or go on in the scope around (#1898).
    /// Given no node, the realizer keeps one at this position.
    /// </summary>
    public static FocusScope FocusScope(VisualNode child, FocusScopeNode? node = null, bool autofocus = false,
        Action<bool>? onFocusChange = null, TraversalEdgeBehavior? traversalEdgeBehavior = null,
        TraversalEdgeBehavior? directionalTraversalEdgeBehavior = null, string? key = null) =>
        new FocusScope(child, node, autofocus, onFocusChange, traversalEdgeBehavior, directionalTraversalEdgeBehavior) { Key = key };

    /// <summary>
    /// A menu of <paramref name="items"/> for what <paramref name="child"/> is, opened where a person asks for it
    /// (a secondary click, a long press, the menu key or Shift+F10), its choice handed to <paramref name="onSelect"/>.
    /// </summary>
    public static ContextMenu ContextMenu(VisualNode child, IReadOnlyList<MenuItem> items, Action<int>? onSelect = null,
        MenuTheme? style = null, Func<int, VisualNode>? itemBuilder = null, bool enabled = true, string? key = null) =>
        new ContextMenu(child, items, onSelect, style, itemBuilder) { Enabled = enabled, Key = key };

    /// <summary>
    /// A menu of <paramref name="items"/> that <paramref name="trigger"/> opens, its choice handed to
    /// <paramref name="onSelect"/>; <paramref name="itemBuilder"/> draws what an item shows, by its index, in the
    /// row the menu keeps.
    /// </summary>
    public static Menu Menu(VisualNode trigger, IReadOnlyList<MenuItem> items, Action<int>? onSelect = null,
        MenuTheme? style = null, Func<int, VisualNode>? itemBuilder = null,
        AnchorPlacement placement = AnchorPlacement.BottomStart, string? key = null) =>
        new Menu(trigger, items, onSelect, style, itemBuilder) { Placement = placement, Key = key };

    /// <summary>
    /// A non-modal panel of <paramref name="content"/> anchored to <paramref name="trigger"/> while
    /// <paramref name="open"/>, a tap outside it handed to <paramref name="onDismiss"/>.
    /// </summary>
    public static Popover Popover(VisualNode trigger, VisualNode content, bool open, Action? onDismiss = null,
        MenuTheme? style = null, AnchorPlacement placement = AnchorPlacement.BottomStart, string? key = null) =>
        new Popover(trigger, content, open, onDismiss, style, placement) { Key = key };

    /// <summary>
    /// A modal sheet of <paramref name="content"/> risen from the bottom edge, a tap on its scrim handed to
    /// <paramref name="onDismiss"/> while <paramref name="dismissible"/>, and named <paramref name="label"/> to a
    /// reader.
    /// </summary>
    public static BottomSheet BottomSheet(VisualNode content, Action? onDismiss = null, bool dismissible = true,
        string? label = null, ModalTheme? style = null, string? key = null) =>
        new BottomSheet(content, onDismiss, dismissible, label, style) { Key = key };

    /// <summary>
    /// A whole file upload: an area files are dropped on, a button that asks for them, and a row for each
    /// with its progress and its controls, each file sent under <paramref name="policy"/> and handed to
    /// <paramref name="onCompleted"/> once it arrived.
    /// </summary>
    public static FileUpload FileUpload(UploadPolicy policy, Action<UploadedFile> onCompleted, bool multiple = true,
        VisualNode? title = null, VisualNode? hint = null, InputTheme? style = null, string? key = null) =>
        new FileUpload(policy, onCompleted, multiple, title, hint, style) { Key = key };
}
