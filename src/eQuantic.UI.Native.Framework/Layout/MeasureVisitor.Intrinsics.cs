using System.Diagnostics.CodeAnalysis;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>The questions asked ABOUT a node rather than of it — its floor, whether it may shrink,
/// what kind of size it wants — and the arithmetic every measurement shares.
/// <para>
/// They are here rather than spread through the families because MEASURING said so, and the first
/// measurement was wrong in a way worth recording: taken before the flex pass became its own file,
/// it reported that none of the fifteen crossed. Re-run against the files as they actually stand,
/// TWO do — <see cref="DeclaredSize"/> from Containers and Flex (it was <c>CrossSizeKind</c> then),
/// <c>ResolveSelf</c> from Containers and the doors. (S4 found exactly two crossing helpers as well,
/// and kept them on its class file.)
/// </para>
/// <para>
/// Thirteen of fifteen having a single caller is still not a placement: filing each beside it would
/// put the whole resolve-and-clamp arithmetic inside the flex pass, and then the two that cross
/// would have to live somewhere else anyway. The subject is what groups them — the questions asked
/// ABOUT a node, and the arithmetic every measurement shares whether or not it shares it yet.
/// </para></summary>
internal sealed partial class MeasureVisitor
{
    /// <summary>
    /// MIN-CONTENT width — the floor CSS puts under every flex item (<c>min-width: auto</c>), and
    /// the reason a browser shrinks the stretchy item rather than squashing the word next to it.
    /// For text it is the longest WORD (a word never breaks); for a row it is the sum of its
    /// children's floors plus the gaps; for a column, the widest of them. Computed only when a
    /// line actually overflows, so the common path never pays for it.
    /// </summary>
    private float MinContentWidth(VisualNode node, Element? element, LayoutContext ctx) => node switch
    {
        Text text => LongestWordWidth(text, ctx),
        Box box => Stated(box.Style.Width, ctx.WindowWidth) ?? BoxMinContent(box, element, ctx),
        Row row => Stated(row.Width, ctx.WindowWidth) ?? RowMinContent(row, element, ctx),
        Column column => Stated(column.Width, ctx.WindowWidth) ?? ColumnMinContent(column, element, ctx),
        Stack stack => Stated(stack.Width, ctx.WindowWidth) ?? WidestMinContent(stack.Children, element, ctx),
        Grid grid => Stated(grid.Width, ctx.WindowWidth) ?? GridMinContent(grid, element, ctx),
        // An image's floor is its width when that is a number, nothing when it fills, and the derived one otherwise.
        Image image => ImageFloor(image, ctx),
        Icon icon => icon.SizeUnder(_content),
        Vector vector => vector.Size,
        // A drawing's floor is its dp width, or nothing when it fills — a canvas's rule.
        Drawing drawing => Stated(drawing.Width, ctx.WindowWidth) ?? 0,
        // A canvas's floor is whatever it was told to be, or nothing when it fills.
        Canvas canvas => Stated(canvas.Width, ctx.WindowWidth) ?? 0,
        // A builder's floor is nothing, as a filling canvas's is, and not what it built: a floor at its
        // child's would keep it as wide as the child it built for a wider room, and the builder would
        // never be told the narrower room it is in, which is the one thing it exists to hear.
        LayoutBuilder => 0,
        // A custom layout's floor is nothing, as a builder's: its room is a filling box's, and a floor at what
        // its delegate answered would keep it from ever being told a narrower room.
        CustomMultiChildLayout or CustomSingleChildLayout => 0,
        // A Hero's picture is no size of its own: it covers whatever room it is given.
        HeroPicture => 0,
        Spinner spinner => spinner.Size,
        CameraPreview camera => camera.Width,
        Spacer spacer => Resolve(spacer.FixedLength),
        // A TRANSPARENT wrapper's floor IS its child's, and the three that are not floor at zero:
        // a scroller scrolls instead of growing, an Overlay takes no space in the flow, a
        // Positioned is a contract with a Stack. Which is which is stated ONCE, in
        // `LayoutTransparency` — this used to be a hand-kept list of five that disagreed with the
        // cross-axis classifier's hand-kept list of three (#225).
        SingleChildNode wrapper =>
            wrapper.IsLayoutTransparent() ? MinContentWidth(wrapper.Child, element?.ChildAt(0), ctx) : 0,
        // What the component's element BUILT, as measure reads it: intrinsic sizing used to build
        // a third time without reconciling, so a stateful child's floor was a fresh instance's.
        // A value that moves floors at the child it last built, as a component floors at what it built (#1559).
        AnimatedBuilder => element?.ChildAt(0) is { } shown ? MinContentWidth(shown.Configuration, shown, ctx) : 0,
        UiComponent component => element is ComponentElement { } built && built.ChildAt(0) is { } subtree
            ? MinContentWidth(subtree.Configuration, subtree, ctx)
            : throw new InvalidOperationException(
                $"The floor of {component.GetType().Name} was asked with no subtree built for it."),
        _ => 0,
    };

    /// <summary>An image's min-content width: a width given is it (the window less an inset included), a filling one
    /// has none, and a width left out is what the height and the aspect give it, or the source's own.</summary>
    private float ImageFloor(Image image, LayoutContext ctx) => image.Width.Kind switch
    {
        SizeKind.Fixed => image.Width.Value,
        SizeKind.WindowMinus => WindowSize(image.Width, ctx.WindowWidth),
        SizeKind.Fill => 0,
        _ => image.Height.Kind switch
        {
            SizeKind.Fixed => image.WidthAt(image.Height.Value),
            SizeKind.WindowMinus => image.WidthAt(WindowSize(image.Height, ctx.WindowHeight)),
            SizeKind.Hug => image.Source.Width,
            // A width from a filled height is known only once the room is, and such an image never shrinks.
            _ => 0,
        },
    };

    /// <summary>A box's floor: its child's under the box's look (#1577), as <see cref="MeasureBox"/>
    /// measures it, plus its padding and border.</summary>
    private float BoxMinContent(Box box, Element? element, LayoutContext ctx)
    {
        var insets = InsetsOf(box.Style, Resolve(box.Style.Padding)).Horizontal;
        if (box.Child is null) return insets;
        var around = _content;
        _content = ContentStyle.Merge(around, box.Style.Content);
        try
        {
            return MinContentWidth(box.Child, element?.ChildAt(0), ctx) + insets;
        }
        finally
        {
            _content = around;
        }
    }

    private float RowMinContent(Row row, Element? element, LayoutContext ctx)
    {
        var total = Resolve(row.Padding).Horizontal + Resolve(row.Gap) * MathF.Max(0, row.Children.Count - 1);
        for (var i = 0; i < row.Children.Count; i++)
            total += MinContentWidth(row.Children[i], element?.ChildAt(i), ctx);
        return total;
    }

    private float ColumnMinContent(Column column, Element? element, LayoutContext ctx) =>
        WidestMinContent(column.Children, element, ctx) + Resolve(column.Padding).Horizontal;

    /// <summary>The floor of what lays its children one over the other or one under the other: the widest of theirs. An
    /// anchored child of a stack is no part of its size, and says nothing here (<see cref="LayoutTransparency"/>).</summary>
    private float WidestMinContent(IReadOnlyList<VisualNode> children, Element? element, LayoutContext ctx)
    {
        var widest = 0f;
        for (var i = 0; i < children.Count; i++)
            widest = MathF.Max(widest, MinContentWidth(children[i], element?.ChildAt(i), ctx));
        return widest;
    }

    /// <summary>A grid's floor: its columns' and the gaps between them. A column of a number is that number, one that
    /// shares the room is its minimum, and one that hugs is the widest floor of what stands in it alone.</summary>
    private float GridMinContent(Grid grid, Element? element, LayoutContext ctx)
    {
        var columns = AutoFilled(grid.Columns, 0, Resolve(grid.Gap));
        var widths = new float[columns.Count];
        for (var c = 0; c < widths.Length; c++)
            widths[c] = columns[c].Kind switch { SizeKind.Fixed => columns[c].Value, SizeKind.Fill => columns[c].Min, _ => 0 };
        var column = 0;
        for (var i = 0; i < grid.Children.Count && widths.Length > 0; i++)
        {
            var span = Math.Clamp(grid.Children[i].GridSpan, 1, widths.Length);
            if (column + span > widths.Length) column = 0;
            if (span == 1 && columns[column].Kind == SizeKind.Hug)
                widths[column] = MathF.Max(widths[column], MinContentWidth(grid.Children[i], element?.ChildAt(i), ctx));
            column = (column + span) % widths.Length;
        }
        return widths.Sum() + Resolve(grid.Gap) * MathF.Max(0, widths.Length - 1) + Resolve(grid.Padding).Horizontal;
    }

    /// <summary>The widest single word — text wraps between words and never inside one.</summary>
    private float LongestWordWidth(Text text, LayoutContext ctx)
    {
        var style = text.Resolve(ctx.Theme, _faces, _content).AtWindow(ctx.WindowWidth, ctx.TypeScale);
        var widest = 0f;
        foreach (var word in text.PlainContent.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            widest = MathF.Max(widest,
                ctx.Measurer.Measure(word, style, ctx.TypeScale, float.PositiveInfinity, 1).Width);
        return widest;
    }

    /// <summary>
    /// Whether a flex item gives up width when the line overflows. CSS shrinks every item by
    /// default; what it never shrinks is a size the AUTHOR pinned — so a Fixed extent and a Spacer
    /// stay put.
    /// </summary>
    private bool Shrinkable(VisualNode child, bool horizontal) => child switch
    {
        Text => false,                       // already asked, above
        Spacer => false,
        // An image gives room back only where it fills the line's axis, whatever its other side says, as the web
        // writes its `flex-shrink: 0` on a size along the line that is a number or that the ratio derives (#682).
        Image image => (horizontal ? image.Width : image.Height).Kind == SizeKind.Fill,
        // A Flexible gives space back from its START by its own Shrink, whatever its weight, as
        // `flex: 1 1 540px` and `flex: 0 1 540px` both do in CSS: a zero weight from its basis or its
        // content (#680), a weighted one from its basis, and a weighted one without a basis starts
        // from nothing, so it has nothing to give.
        Flexible flexible => flexible.Shrink > 0,
        // A size stated along the line stands, as the web writes its `flex-shrink: 0`. One stated across it says
        // nothing of what the line may take (#3006).
        Box box => !IsStated(horizontal ? box.Style.Width : box.Style.Height),
        FlexNode flex => !IsStated(horizontal ? flex.Width : flex.Height),
        Stack stack => !IsStated(horizontal ? stack.Width : stack.Height),
        Grid grid => !IsStated(horizontal ? grid.Width : grid.Height),
        ScrollView scroll => !IsStated(horizontal ? scroll.Width : scroll.Height),
        TableViewport table => !IsStated(horizontal ? table.Width : table.Height),
        // NO WRAPPER ARM, and that is measured rather than left out. #225 assumed four readers
        // needed the transparency statement; this is the one that does not, twice over.
        //
        // It is already answered by the FLOOR: an item whose min-content floor equals its main size
        // has no room to give, which is what "not shrinkable" does operationally — so
        // `Pressable(FixedBox(120))` keeps its 120 through MinContentWidth looking through, with or
        // without an arm here. Across a battery of 168 rows (four wrappers x seven child kinds x
        // three widths x either order) adding one changed exactly one family of cases.
        //
        // And it changed that one for the WORSE. `Flexible` is excluded above because its size came
        // from the row's leftover — a contract with the DIRECT parent, like a Positioned's with a
        // Stack. A wrapper is not that parent and was granted nothing, so inheriting the exclusion
        // inherits a promise nobody made: `Pressable(Flexible(Fill))` kept 100/150/220 in rows of
        // 100/150/220 that already held a 120 sibling, where the BARE Flexible yields 0/22/92. The
        // arm made the wrapped one disagree with its child, which is the opposite of transparency.
        _ => true,
    };

    /// <summary>
    /// What an item that fills a row may shrink to, or null when it is what it holds that says
    /// (<see cref="MinContentWidth"/>). The web writes <c>min-width: 0</c>, or the box's own <c>MinWidth</c>, on what fills
    /// the row, so what it holds never keeps the row's room from what stands beside it (#3006), and only its padding and
    /// its border are never given back.
    /// </summary>
    private static float? RowFloor(LayoutNode item)
    {
        var node = Drawn(item);
        return node.Source switch
        {
            Box { Style.Width.Kind: SizeKind.Fill } box => MathF.Max(box.Style.MinWidth, InsetsOf(box.Style, node.Padding).Horizontal),
            FlexNode { Width.Kind: SizeKind.Fill } or Grid { Width.Kind: SizeKind.Fill } => node.Padding.Horizontal,
            Stack { Width.Kind: SizeKind.Fill } => 0,
            _ => null,
        };
    }

    /// <summary>What an item draws, through whatever adds no box on the web: a component, which is what it builds, and the
    /// wrappers that lower to their child or to <c>display: contents</c>.</summary>
    private static LayoutNode Drawn(LayoutNode item)
    {
        var node = item;
        while (node.Source is UiComponent or AnimatedBuilder or Hero or InView or InFlow or Presence or Shortcut or Simulated
               && node.Children.Count > 0)
            node = node.Children[0];
        return node;
    }

    /// <summary>
    /// What an item of a single-line column may shrink to, or null when it keeps the height it
    /// measured. That height is its min-content height (<c>min-height: auto</c>) unless the web
    /// writes the minimum itself: <c>min-height: 0</c> (or the box's own <c>MinHeight</c>) on what
    /// fills the column, and on a scroller or a table viewport, which take the
    /// room they are given. A fixed-height one is a size re-measuring cannot move (#1186), and a width says
    /// nothing of the height it may give (#3006). Its padding and border are never given back, so they
    /// are part of the floor, and <c>Insets</c> says what to leave out of the size it is asked by.
    /// Asked of what the item measured to, through whatever adds no box on the web (<see cref="Drawn"/>).
    /// </summary>
    private static (float Floor, float Insets)? ColumnFloor(LayoutNode item)
    {
        var node = Drawn(item);
        return node.Source switch
        {
            Box { Style.Height.Kind: SizeKind.Fill } box =>
                (MathF.Max(box.Style.MinHeight, InsetsOf(box.Style, node.Padding).Vertical), InsetsOf(box.Style, node.Padding).Vertical),
            FlexNode { Height.Kind: SizeKind.Fill } or Grid { Height.Kind: SizeKind.Fill } => (node.Padding.Vertical, node.Padding.Vertical),
            Stack { Height.Kind: SizeKind.Fill } => (0, 0),
            LayoutBuilder => (0, 0),
            CustomMultiChildLayout or CustomSingleChildLayout => (0, 0),
            // A filling image writes `min-height: 0` on the web, as a filling box does.
            Image { Height.Kind: SizeKind.Fill } => (0, 0),
            ScrollView { Height.Kind: SizeKind.Hug or SizeKind.Fill } => (0, 0),
            TableViewport { Height.Kind: SizeKind.Hug or SizeKind.Fill } => (0, 0),
            _ => null,
        };
    }

    /// <summary>
    /// The text an item ultimately IS, seen through layout-transparent wrappers — the FOURTH reader
    /// of the same statement, and the one whose absence made the other three's disagreement
    /// invisible.
    /// <para>
    /// The truncation contract found its subjects with <c>children[i] is Text</c>, so a wrapped one
    /// was not a text as far as it was concerned. ELEVEN of the twenty wrappers therefore ran past
    /// the end of a fixed row rather than ellipsizing — <c>Pressable</c>, <c>Link</c> and
    /// <c>Hoverable</c> among them — and the rest only agreed in WIDTH: NINETEEN of the twenty
    /// wrapped to as many lines as they liked instead of being cut, every one but <c>Overlay</c>,
    /// which takes no space in the flow to begin with. #225 measured both.
    /// </para>
    /// </summary>
    private static Text? TextWithin(VisualNode node) => node switch
    {
        Text text => text,
        SingleChildNode wrapper when wrapper.IsLayoutTransparent() => TextWithin(wrapper.Child),
        _ => null,
    };

    /// <summary>
    /// What stands at a position, through the components and the moving values that built it and the arm the
    /// window resolves an AdaptiveNode to (spec S6), with its own element, and nothing of it measured: the
    /// element tree holds what a component built, and a moving value shows its child here for the frame.
    /// <para>
    /// A <see cref="Positioned"/> is a contract with the parent, like a flex weight, and means nothing
    /// anywhere else: asked of the child as it was written, one that came out of a component took the ordinary
    /// aligned path, and a corner button was laid out at the stack's origin instead of its corner, on both
    /// targets.
    /// </para>
    /// </summary>
    private static (VisualNode Node, Element? At) BuiltAt(VisualNode node, Element? at, LayoutContext ctx)
    {
        while (true)
        {
            switch (node)
            {
                case AdaptiveNode adaptive:
                    (node, at) = (ctx.ArmOf(adaptive), at?.ChildAt(ctx.ArmSlotOf(adaptive)));
                    break;
                case AnimatedBuilder animated:
                    (node, at) = (ShowAnimated(animated, ctx, at), at?.ChildAt(0));
                    break;
                case UiComponent when at?.ChildAt(0) is { } built:
                    (node, at) = (built.Configuration, built);
                    break;
                default:
                    return (node, at);
            }
        }
    }

    /// <summary>The node <see cref="SizedBy"/> will answer for what stands at a position, before it is measured:
    /// what a parent asks when the room it hands down depends on what the child is.</summary>
    private static VisualNode SizedAs(VisualNode node, Element? at, LayoutContext ctx)
    {
        while (true)
        {
            (node, at) = BuiltAt(node, at, ctx);
            if (!IsSizedByAWrittenChild(node, out var inside)) return node;
            (node, at) = (inside, at?.ChildAt(0));
        }
    }

    private (float X, float Y) AlignOffset(Alignment align, float slackW, float slackH)
    {
        var x = ((int)align % 3) switch { 1 => slackW / 2, 2 => slackW, _ => 0f };
        var y = ((int)align / 3) switch { 1 => slackH / 2, 2 => slackH, _ => 0f };
        return (x, y);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    /// <summary>
    /// The node whose declared size a measured child IS: the child, or, through a node that takes
    /// its child's size (a transparent wrapper, an <see cref="Anchored"/>, a component, which is what
    /// it builds, a value for a subtree, such as a <see cref="Theme"/>, which the web writes on its child's
    /// own element), the node inside it. That is the FIRST one: a <see cref="CodeSurface"/> holds its
    /// options and its notes after the child that sizes it, and they take no part in its size.
    /// <para>
    /// It walks the MEASURED tree, so the size classifier is asked of what was laid out rather than
    /// of what was written. That is what makes an AdaptiveNode need no answer of its own: it
    /// measures to the arm its window resolves and is never in that tree, so a child that declares
    /// its size through an arm keeps it, where asking the node as written read nothing and pinned
    /// the arm to the item. A component is the same case: the web lowers it to what it builds, so a
    /// component that builds a box 20 tall keeps 20 in a row that stretches, where asking the
    /// component read nothing and stretched it.
    /// </para>
    /// </summary>
    internal static LayoutNode SizedBy(LayoutNode measured)
    {
        var node = measured;
        while (node.Children.Count > 0 && IsSizedByItsChild(node.Source)) node = node.Children[0];
        return node;
    }

    /// <summary>Whether a measured node is the size of its first child, which is what <see cref="SizedBy"/>
    /// walks: one that was written with that child, or one that built it.</summary>
    private static bool IsSizedByItsChild(VisualNode node) =>
        node is UiComponent or AnimatedBuilder || IsSizedByAWrittenChild(node, out _);

    /// <summary>Whether a node is the size of a child it was written with, and which child that is. The node's KIND
    /// answers the first, never what it holds.</summary>
    private static bool IsSizedByAWrittenChild(VisualNode node, [NotNullWhen(true)] out VisualNode? child)
    {
        switch (node)
        {
            case Anchored anchored:
                child = anchored.Anchor;
                return true;
            case InheritedComponent inherited:
                child = inherited.Child;
                return true;
            case SingleChildNode wrapper when wrapper.IsLayoutTransparent():
                child = wrapper.Child;
                return true;
            default:
                child = null;
                return false;
        }
    }

    /// <summary>
    /// A Flexible's ITEM around its measured child, the one shape the single-line slot and the
    /// wrapping pass both build. The item takes the extent its line gave it. The child keeps a main
    /// size its node declares (<see cref="DeclaredSize"/> reads it as fixed or window-relative,
    /// of the node the child measured to),
    /// wider than the item or narrower, as the web keeps such a child inside the flex item and lets
    /// it overflow: a 400 box in an item of 300 is still 400, and in an item of 540 still 400. Any
    /// other child is pinned to the item: an auto or Fill child measured to it already, and a
    /// <see cref="Text"/> sizes itself to its lines, so the item is the line box it fills and aligns
    /// them in. A scroller's ceiling is applied while it measures, not here (see
    /// <see cref="LayoutConstraints.WidthIsACeiling"/>).
    /// </summary>
    private static LayoutNode FlexItem(Flexible flexible, LayoutNode child, float main, bool horizontal, LayoutContext ctx)
    {
        if (!KeepsItsSize(child, horizontal))
            child.Bounds = horizontal ? child.Bounds with { Width = main } : child.Bounds with { Height = main };
        var item = ctx.Node(flexible, horizontal ? child.Bounds with { Width = main } : child.Bounds with { Height = main });
        item.Adopt(child);
        return item;
    }

    /// <summary>
    /// Whether a measured child keeps its own size on an axis where what holds it, a Flexible's slot or a line that
    /// stretches, would fill it: one whose node declares a size there (<see cref="DeclaredSize"/>), and, down the
    /// page, a <see cref="Pinned"/> in flow, which is as tall as its content because it travels inside what holds it.
    /// </summary>
    private static bool KeepsItsSize(LayoutNode measured, bool horizontal)
    {
        var node = measured;
        while (node.Children.Count > 0 && IsSizedByItsChild(node.Source))
        {
            if (!horizontal && node.Source is Pinned { Float: false }) return true;
            node = node.Children[0];
        }
        return DeclaredSize.IsKept(node.Source, horizontal);
    }

    /// <summary>
    /// Whether a node's declared main size is a CEILING inside its container rather than a size it
    /// keeps whatever the container gives it. A <see cref="ScrollView"/>'s width is one: the web
    /// realizer writes it <c>max-width: 100%</c> beside its width, so in a 300 item a 400-wide
    /// scroller is 300 and a 100-wide one stays 100 (measured in Chrome 154). Its height is not
    /// capped there. Asked, like <see cref="DeclaredSize"/>, of the node a child measured to.
    /// </summary>
    internal static bool MainSizeIsACeiling(VisualNode node, bool horizontal) => node is ScrollView && horizontal;

    /// <summary>A cap as a NUMBER, or 0 for unbounded — the one place a window-relative cap turns
    /// into dp, from the window the pass was handed rather than the space the parent had left.</summary>
    private float CapDp(SizeValue cap, float window) => cap.Kind switch
    {
        SizeKind.Fixed => cap.Value,
        // A window smaller than the inset caps at ZERO, and zero has to survive: downstream a
        // non-positive max used to mean "no cap", so a phone-sized window did not clamp the panel,
        // it FREED it — the opposite of what the declaration asks for, and only in the window
        // where it matters most. Unbounded is -1 from here on, and zero is a real cap of zero.
        SizeKind.WindowMinus => MathF.Max(0, window - cap.Value),
        SizeKind.Fill => window,
        _ => Unbounded,
    };

    /// <summary>What a resolved cap says when there is none — NOT zero, which is a cap of zero.</summary>
    private const float Unbounded = -1f;

    private float CapMax(float available, float styleMax) =>
        styleMax >= 0 ? MathF.Min(available, styleMax) : available;

    /// <summary>Max extent a child may use, given the node's own size request.</summary>
    private float ResolveForChild(SizeValue size, float available) => size.Kind switch
    {
        SizeKind.Fixed => size.Value,
        _ => available,
    };

    /// <summary>A window-relative SIZE — the same arithmetic the caps do, for a node that asks to
    /// BE the window less an inset rather than to be capped by it. Without this the kind resolved
    /// only as a cap, and `Width = WindowMinus(24)` hugged natively while the web sized it.</summary>
    private float WindowSize(SizeValue size, float window) => MathF.Max(0, window - size.Value);

    /// <summary>Whether a size is a number of points once the window is known: a number, or the window less an inset, which
    /// the web writes <c>calc(100vw - 24px)</c>.</summary>
    private static bool IsStated(SizeValue size) => size.Kind is SizeKind.Fixed or SizeKind.WindowMinus;

    /// <summary>The number a size states (<see cref="IsStated"/>), or null when the room or the content decides.</summary>
    private float? Stated(SizeValue size, float window) => IsStated(size) ? Settled(size, window).Value : null;

    /// <summary>A size with the window in hand: one the window states is the number it comes to, so whoever asks for a number
    /// finds it. A stack, a row, a column, a grid and a scroller hugged what they held where the web sized them (#3007).</summary>
    private SizeValue Settled(SizeValue size, float window) =>
        size.Kind == SizeKind.WindowMinus ? SizeValue.Fixed(WindowSize(size, window)) : size;

    /// <summary>The size a node asks to BE, with the window in hand — the window-relative kind is
    /// the one that cannot be answered from the available space alone.</summary>
    private float ResolveSelf(SizeValue size, float available, float hug, float window,
        bool indeterminate = false, bool stretched = false) => size.Kind == SizeKind.WindowMinus
        ? WindowSize(size, window)
        : ResolveSelf(size, available, hug, indeterminate, stretched);

    /// <summary>Own size: explicit &gt; Fill &gt; Hug (spec A1). On an INDETERMINATE axis — one the
    /// parent is sizing from its content — Fill has nothing to fill and falls back to Hug.</summary>
    private float ResolveSelf(SizeValue size, float available, float hug, bool indeterminate = false,
        bool stretched = false) => size.Kind switch
    {
        SizeKind.Fixed => size.Value,
        SizeKind.Fill when !indeterminate && !float.IsPositiveInfinity(available) => available,
        // Stretched by the parent: an auto size becomes the size the parent decided.
        SizeKind.Hug when stretched && !indeterminate && !float.IsPositiveInfinity(available) => available,
        _ => hug,
    };

    /// <summary>Min is a dp (0 = none); MAX follows the resolved-cap convention — negative is
    /// unbounded, and zero is a real cap of zero. See <see cref="Unbounded"/>.</summary>
    private float Clamp(float value, float min, float max)
    {
        if (min > 0) value = MathF.Max(value, min);
        if (max >= 0) value = MathF.Min(value, max);
        return value;
    }
}
