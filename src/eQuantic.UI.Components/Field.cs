using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The decoration of a field (#815): a title, a container around any control, what stands at each end of its row, and the
/// helper or error line under it. Every part is drawn from the theme's <see cref="IAppTheme.Input"/> slot laid over the
/// SDK's own fields (<see cref="InputTheme.Default"/>), with this instance's <see cref="Style"/> over both, and each of the
/// three with what its ladder states of the field's size.
/// <see cref="TextInput"/>, <see cref="SearchField"/> and a picker's closed field are built on it, and an app's own control
/// takes the same decoration: <c>Field(child: tagEditor, title: "Tags", populated: tags.Count > 0)</c>.
/// <para>
/// It is one <see cref="Primitives.Control"/>, so its parts follow the control's hover, focus and press, and whether it holds
/// text, by rules alone: the field is not built again when the focus moves or a key is pressed. Its title names the control
/// through a <see cref="LabelPart"/> and its line describes it through a <see cref="DescriptionPart"/>, wherever the label
/// sits.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>InputDecorator</c> draws the <c>InputDecoration</c> around any child, a text field's
/// or a dropdown's, as this does. It is handed the focus and hover states and builds again on each, where here they are
/// the rules of the parts.
/// </para>
/// </summary>
public sealed class Field : StatelessComponent
{
    public Field(VisualNode child, VisualNode? title = null, VisualNode? helper = null, VisualNode? error = null,
        VisualNode? leading = null, VisualNode? trailing = null, VisualNode? prefix = null, VisualNode? suffix = null,
        VisualNode? placeholder = null, VisualNode? counter = null, bool? populated = null, bool disabled = false,
        bool readOnly = false, bool titleHidden = false, SizeVariant? size = null, InputTheme? style = null,
        bool titleNames = true, bool multiline = false, Func<VisualNode, VisualNode>? containerBuilder = null)
    {
        Child = child;
        Title = title;
        Helper = helper;
        Error = error;
        Leading = leading;
        Trailing = trailing;
        Prefix = prefix;
        Suffix = suffix;
        Placeholder = placeholder;
        Counter = counter;
        Populated = populated;
        Disabled = disabled;
        ReadOnly = readOnly;
        TitleHidden = titleHidden;
        Size = TextInput.FieldSize(size);
        Style = style;
        TitleNames = titleNames;
        Multiline = multiline;
        ContainerBuilder = containerBuilder;
    }

    /// <summary>The control the field decorates: a <see cref="TextEntry"/>, or an app's own.</summary>
    public VisualNode Child { get; init; }

    /// <summary>The field's title, over the container or inside it as the theme places a label
    /// (<see cref="InputTheme.LabelPlacement"/>). It names the control through its part.</summary>
    public VisualNode? Title { get; init; }

    /// <summary>The line under the container while there is no error. It describes the control through its part.</summary>
    public VisualNode? Helper { get; init; }

    /// <summary>Non-null draws the field's error parts, and this in the helper's place.</summary>
    public VisualNode? Error { get; init; }

    /// <summary>What leads the row inside the container.</summary>
    public VisualNode? Leading { get; init; }

    /// <summary>What ends the row inside the container.</summary>
    public VisualNode? Trailing { get; init; }

    /// <summary>What stands before the control.</summary>
    public VisualNode? Prefix { get; init; }

    /// <summary>What stands after the control.</summary>
    public VisualNode? Suffix { get; init; }

    /// <summary>The hint drawn over the control while it holds nothing. It is left out of what a screen reader hears, so a
    /// <see cref="TextEntry"/> child states it as its own placeholder and draws none.</summary>
    public VisualNode? Placeholder { get; init; }

    /// <summary>A count at the end of the supporting line.</summary>
    public VisualNode? Counter { get; init; }

    /// <summary>Whether the control holds something, which raises a label inside. Null follows the text entries inside
    /// (<see cref="Primitives.Control.Populated"/>).</summary>
    public bool? Populated { get; init; }

    /// <summary>Whether the field takes no input, drawn as its parts state it disabled.</summary>
    public bool Disabled { get; init; }

    /// <summary>Whether the field is read and not written, drawn as the theme's read-only parts state.</summary>
    public bool ReadOnly { get; init; }

    /// <summary>Whether the title is left out of the drawing, for a form that draws its labels itself.</summary>
    public bool TitleHidden { get; init; }

    /// <summary>The field's size, or null for the theme's. A field has no rung under the medium (spec B9).</summary>
    public SizeVariant? Size { get; init; }

    /// <summary>This field's own look, laid over the theme's <see cref="IAppTheme.Input"/> slot.</summary>
    public InputTheme? Style { get; init; }

    /// <summary>Whether the title names the control through its part. False where the control names itself, so a screen
    /// reader does not hear two names.</summary>
    public bool TitleNames { get; init; }

    /// <summary>Whether the control holds several lines: the container then grows from the field's height, and a label at
    /// rest sits at its top.</summary>
    public bool Multiline { get; init; }

    /// <summary>Wraps the drawn container, the surface a press or a popup starts from: a picker's trigger. The title and the
    /// supporting line stay outside it.</summary>
    public Func<VisualNode, VisualNode>? ContainerBuilder { get; init; }

    /// <summary>The child is a picker's hint standing where its value will be: drawn as the placeholder, and announced as
    /// what the field shows.</summary>
    internal bool ChildIsHint { get => _childIsHint; init => _childIsHint = value; }
    private bool _childIsHint;

    /// <summary>Builds what ends the row from the trailing part as this field lays it, every layer with its size's ladder, and
    /// the container's height: a search field's clear button, whose box and states are its own. Over
    /// <see cref="Trailing"/>.</summary>
    internal Func<PartStyle, SizeValue, VisualNode>? TrailingBuilder { get => _trailingBuilder; init => _trailingBuilder = value; }
    private Func<PartStyle, SizeValue, VisualNode>? _trailingBuilder;

    /// <summary>The kind of field this one is, as the record of the slot that is laid over its own
    /// (<see cref="InputTheme.Search"/>, <see cref="InputTheme.Picker"/>).</summary>
    internal Func<InputTheme, InputTheme?>? SlotKind { get => _slotKind; init => _slotKind = value; }
    private Func<InputTheme, InputTheme?>? _slotKind;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The SDK's fields, the theme's over them and the instance's over both (§3.10), a kind's record of each over them.
        // Each layer says whether it is the theme's (Stated).
        (InputTheme? Slot, bool Themed)[] layers = SlotKind is { } kind
            ? [(InputTheme.Default, false), (theme.Input, true), (kind(InputTheme.Default), false),
                (theme.Input is { } themed ? kind(themed) : null, true), (Style, false), (Style is { } own ? kind(own) : null, false)]
            : [(InputTheme.Default, false), (theme.Input, true), (Style, false)];
        var slot = InputTheme.Default;
        foreach (var (layer, _) in layers) slot = InputTheme.Merge(slot, layer)!;
        var size = Size ?? ControlMetrics.DefaultSize(context, SizeVariant.Large, slot.Controls);
        // A theme's default may be a size a field has no rung for, one stated for every control of a subtree: the field
        // takes its smallest.
        if (size is SizeVariant.Small or SizeVariant.XSmall) size = SizeVariant.Medium;

        var error = TextInput.Drawn(Error);
        var parts = Layered(context, size, layers, static layer => layer.Rest, sized: true);
        if (ReadOnly) parts = FieldParts.Merge(parts, Layered(context, size, layers, static layer => layer.ReadOnly, sized: false))!;
        if (error is not null) parts = FieldParts.Merge(parts, Layered(context, size, layers, static layer => layer.Error, sized: false))!;

        var placement = slot.LabelPlacement ?? LabelPlacement.Above;
        var title = TitleHidden ? null : TextInput.Drawn(Title);
        // A label that sits in the container travels between two places, unless the theme keeps it raised.
        var moves = title is not null && placement != LabelPlacement.Above;
        var rests = moves && slot.LabelAlwaysRaised != true;

        var container = parts.Container ?? new PartStyle();
        var gap = GapOf(size, layers) ?? 10;
        // The container's own width and height over the field's, as a button takes its container's. Under a floor only a
        // fixed height can be one.
        var box = container.ApplyTo(new BoxStyle { Width = SizeValue.Fill, Height = ControlMetrics.Height(context, size, slot.Controls) },
            theme, Variant.Primary, Disabled);
        // The height inside the border, which takes its room out of the box.
        var height = (box.Height.Kind == SizeKind.Fixed ? box.Height.Value : ControlMetrics.Height(context, size, slot.Controls))
            - box.Border.Room.Vertical;

        var line = LineOf(context, parts.Input?.Type, parts.Input?.Role);
        // Inside, the content starts under a raised label's line.
        var above = moves && placement == LabelPlacement.Inside
            ? LineOf(context, parts.Label?.Populated?.Type ?? parts.Label?.Type, parts.Label?.Populated?.Role ?? parts.Label?.Role)
            : 0;
        var padding = container.Padding ?? EdgeInsets.Zero;
        // A field of several lines is a field of one and the lines below its first (#2836): its top and its bottom are what
        // a field of one keeps around its line, unless the theme states them, and its sides are where they hold.
        if (Multiline)
        {
            var around = Math.Max(0, (height - above - line) / 2);
            var several = slot.MultilinePadding;
            var sides = several is { } stated && Holds(context, size, layers, static layer => layer.MultilinePadding) ? stated : padding;
            padding = new EdgeInsets(sides.Start, several?.Top ?? around, sides.End, several?.Bottom ?? around);
        }
        // With no label that travels, a field takes the padding an unlabelled one states: its sides alone on one line, whose
        // height already centres what the container's own padding holds.
        if (!moves && placement != LabelPlacement.Above && slot.UnlabelledPadding is { } unlabelled)
        {
            var sides = Holds(context, size, layers, static layer => layer.UnlabelledPadding) ? unlabelled : padding;
            var ends = Multiline ? unlabelled : padding;
            padding = new EdgeInsets(sides.Start, ends.Top, sides.End, ends.Bottom);
        }
        // Where a cut-out label starts once raised, whatever leads the row.
        var edge = padding.Start;
        if (slot.IconInset is { } inset && Holds(context, size, layers,
                static layer => layer.IconInset is { } stated ? EdgeInsets.All(stated) : null))
            padding = new EdgeInsets(Leading is null ? edge : inset, padding.Top,
                Trailing is null && TrailingBuilder is null ? padding.End : inset, padding.Bottom);
        // Several lines keep the top and the bottom on what holds them, so what stands beside the first has the height a
        // field of one line gives it.
        var outer = Multiline ? new EdgeInsets(padding.Start, 0, padding.End, 0) : padding;
        var aboveAndBelow = new EdgeInsets(0, padding.Top, 0, padding.Bottom);
        var first = 2 * (padding.Top + above + line / 2);
        // A label inside or several lines make the field's height its floor, held by a strut in the control's place: a box
        // that only states a minimum would leave a short row at its top.
        var floor = placement != LabelPlacement.Above || Multiline;

        var row = new Row(gap: gap)
        {
            Height = floor ? SizeValue.Hug : SizeValue.Fill,
            Cross = Multiline ? CrossAlign.Start : CrossAlign.Center,
        };
        if (Leading is { } leading) row.Add(Beside(Dressed(theme, parts.Leading, leading), first, slot.MultilineAlign));

        // On the control's own box, with no box more: a field given more lines keeps its element, and the keyboard with it.
        var control = ControlBox(theme, parts, rests, Multiline && !moves ? aboveAndBelow : EdgeInsets.Zero);
        if (moves)
        {
            // An affix stands on the first of several lines.
            var words = new Row(gap: gap) { Width = SizeValue.Fill, Cross = Multiline ? CrossAlign.Start : CrossAlign.Center };
            if (Prefix is { } before) words.Add(Affix(theme, parts.Prefix, before, rests));
            words.Add(new Flexible(control, 1));
            if (Suffix is { } after) words.Add(Affix(theme, parts.Suffix, after, rests));
            var content = new Column(gap: 0) { Width = SizeValue.Fill, Padding = Multiline ? aboveAndBelow : EdgeInsets.Zero };
            var label = parts.Label ?? new PartStyle();
            // Inside, the content starts under a raised label's line.
            if (placement == LabelPlacement.Inside) content.Add(RaisedLine(theme, label));
            content.Add(words);
            var travel = Held(height, outer);
            travel.Add(LabelSlot(context, slot, parts, label, title!, placement, padding, edge, rests));
            travel.Add(content);
            row.Add(new Flexible(travel, 1));
        }
        else
        {
            VisualNode held = control;
            if (placement != LabelPlacement.Above)
            {
                var strut = Held(height, outer);
                strut.Add(control);
                held = strut;
            }
            if (Prefix is { } before) row.Add(Beside(Affix(theme, parts.Prefix, before, rests), first, CrossAlign.Start));
            row.Add(new Flexible(held, 1));
            if (Suffix is { } after) row.Add(Beside(Affix(theme, parts.Suffix, after, rests), first, CrossAlign.Start));
        }
        if (TrailingBuilder is { } builds) row.Add(builds(parts.Trailing ?? new PartStyle(), box.Height));
        else if (Trailing is { } trailing) row.Add(Beside(Dressed(theme, parts.Trailing, trailing), first, slot.MultilineAlign));

        var column = new Column(gap: 0) { Width = box.Width };
        if (title is not null && placement == LabelPlacement.Above)
        {
            // A label that stays above takes no populated type: there is nowhere for it to travel to.
            var label = parts.Label ?? new PartStyle();
            if (label.Populated is { } populated)
                label = label with { Populated = populated with { Role = null, Type = null } };
            var drawn = new Box(Spaced(Look(theme, label), bottom: slot.LabelGap ?? 0), title);
            column.Add(TitleNames ? new LabelPart(drawn) : drawn);
        }

        var surface = Surface(theme, parts, box, floor, height + box.Border.Room.Vertical, outer, placement, rests, moves, row);
        column.Add(ContainerBuilder is { } wrap ? wrap(surface) : surface);
        if (Supporting(theme, slot, parts, error) is { } below) column.Add(below);
        return new Primitives.Control(column, Disabled, Populated);
    }

    /// <summary>
    /// One set of the slot's parts, layer by layer: each layer's parts, then what its own ladder states of the size, so a
    /// nearer layer's part or size beats both of a farther one. The size's looks go over the rest set, and a condition's set,
    /// laid over the whole, takes the outline width alone, so an error's outline is as wide as the field's. The theme's own
    /// ladder is a button's, and a field's parts state their type and their icon size without it.
    /// </summary>
    private static FieldParts Layered(ComponentContext context, SizeVariant size, (InputTheme? Slot, bool Themed)[] layers,
        Func<InputTheme, FieldParts?> set, bool sized)
    {
        var parts = new FieldParts();
        foreach (var (layer, themed) in layers)
        {
            if (layer is null) continue;
            var padding = Stated(set(layer)?.Container?.Padding, parts.Container?.Padding, themed);
            parts = FieldParts.Merge(parts, set(layer))!;
            if (sized) parts = Sized(context, size, parts, layer, padding);
            if (layer.Controls?.OutlineWidth?.Of(size) is { } wide && parts.Container is { } outlined)
                parts = parts with { Container = outlined.WithOutlineWidth(wide) };
        }
        return parts;
    }

    /// <summary>
    /// What a layer states of a value its ladder states too. The SDK's and an instance's records are read as they are
    /// written. A theme's carries the SDK's values (<see cref="AppThemeExtensions.With"/> lays a slot over them), so what it
    /// says equal to what is beneath is not told apart from carried, and is read as unsaid.
    /// </summary>
    private static EdgeInsets? Stated(EdgeInsets? own, EdgeInsets? beneath, bool themed) =>
        themed && own == beneath ? null : own;

    /// <summary>
    /// Whether what the slot states of the container's room in one case (no label drawn, several lines, a part at an end)
    /// holds at its sides: no layer nearer than the one that states it states the container's own padding, in its parts or in
    /// its size's ladder. So the sides an instance states of its container are its sides in every case.
    /// </summary>
    private static bool Holds(ComponentContext context, SizeVariant size, (InputTheme? Slot, bool Themed)[] layers,
        Func<InputTheme, EdgeInsets?> stated)
    {
        EdgeInsets? container = null;
        EdgeInsets? held = null;
        var holds = false;
        foreach (var (layer, themed) in layers)
        {
            if (layer is null) continue;
            var own = Stated(layer.Rest?.Container?.Padding, container, themed);
            if (own is not null || ControlMetrics.Laid(context, size, layer.Controls, null)?.Padding is not null
                || layer.Controls?.PaddingX?.Of(size, context.Density) is not null)
            {
                // Said again by the layer that does, or by a nearer one, it holds.
                held = null;
                holds = false;
            }
            if (Stated(stated(layer), held, themed) is { } value)
            {
                held = value;
                holds = true;
            }
            container = own ?? container;
        }
        return holds;
    }

    /// <summary>What a layer's ladder states of the size: its container's look over the field's, that look's type over what
    /// the field writes and its icon size over its glyphs, and its side padding where neither the layer's parts
    /// (<paramref name="padding"/>) nor its look of the size state a padding.</summary>
    private static FieldParts Sized(ComponentContext context, SizeVariant size, FieldParts parts, InputTheme layer,
        EdgeInsets? padding)
    {
        var look = ControlMetrics.Laid(context, size, layer.Controls, null);
        var container = PartStyle.Merge(parts.Container, look);
        if (padding is null && look?.Padding is null && layer.Controls?.PaddingX?.Of(size, context.Density) is { } side)
        {
            var stated = container?.Padding ?? EdgeInsets.Zero;
            container = PartStyle.Merge(container,
                new PartStyle { Padding = new EdgeInsets(side, stated.Top, side, stated.Bottom) });
        }
        parts = parts with { Container = container };
        if (look is null) return parts;
        var words = new PartStyle
        {
            Role = look.Role, Type = look.Type, Populated = Lettered(look.Populated), Disabled = Lettered(look.Disabled),
        };
        var glyphs = new PartStyle { IconSize = look.IconSize };
        return parts with
        {
            Input = PartStyle.Merge(parts.Input, words),
            Placeholder = PartStyle.Merge(parts.Placeholder, words),
            Prefix = PartStyle.Merge(parts.Prefix, words),
            Suffix = PartStyle.Merge(parts.Suffix, words),
            Leading = PartStyle.Merge(parts.Leading, glyphs),
            Trailing = PartStyle.Merge(parts.Trailing, glyphs),
        };
    }

    /// <summary>What a state says of the type alone.</summary>
    private static PartDiff? Lettered(PartDiff? state) =>
        state is null || (state.Role is null && state.Type is null) ? null : new PartDiff { Role = state.Role, Type = state.Type };

    /// <summary>The gap between the row's parts, layer by layer: a layer's own, or where it states none (<see cref="Stated"/>),
    /// its ladder's for the size.</summary>
    private static float? GapOf(SizeVariant size, (InputTheme? Slot, bool Themed)[] layers)
    {
        float? gap = null;
        foreach (var (layer, themed) in layers)
        {
            if (layer is null) continue;
            var own = themed && layer.Gap == gap ? null : layer.Gap;
            gap = own ?? layer.Controls?.Gap?.Of(size) ?? gap;
        }
        return gap;
    }

    /// <summary>The height of a line in a part's type: its own over its role's.</summary>
    private static float LineOf(ComponentContext context, TypeStyle? type, TypeRole? role) =>
        (type ?? context.Theme.Type(role ?? TypeRole.BodyL)).ScaledLineHeight(context.TypeScale);

    /// <summary>What stands beside the text: as it is in a field of one line, whose row centres it. Beside several,
    /// centred on the first, in a cell of the height a field of one line has around it, or where <paramref name="align"/>
    /// puts it beside them all.</summary>
    private VisualNode Beside(VisualNode part, float first, CrossAlign? align)
    {
        if (!Multiline) return part;
        var beside = align is null or CrossAlign.Start
            ? new Row { Height = first, Cross = CrossAlign.Center }
            : new Row { AlignSelf = align };
        beside.Add(part);
        return beside;
    }

    /// <summary>A stack that keeps a floored field's height inside its padding, what it holds in the middle of it, or at its
    /// top where the field holds several lines.</summary>
    private Stack Held(float height, EdgeInsets padding)
    {
        var held = new Stack(Multiline ? Alignment.TopStart : Alignment.CenterStart) { Width = SizeValue.Fill };
        held.Add(new Box(new BoxStyle { Height = Math.Max(0, height - padding.Vertical) }));
        return held;
    }

    /// <summary>The control in the box of its part, the placeholder drawn under it.</summary>
    private Box ControlBox(IAppTheme theme, FieldParts parts, bool rests, EdgeInsets around)
    {
        var style = Look(theme, ChildIsHint ? parts.Placeholder : parts.Input) with { Width = SizeValue.Fill };
        if (around.Vertical > 0) style = Spaced(style, around.Top, around.Bottom);
        if (!Multiline) style = OneLine(style);
        if (ChildIsHint && rests) style = HiddenAtRest(style);
        if (Placeholder is not { } placeholder) return new Box(style, Child);

        var hint = Look(theme, parts.Placeholder) with { Width = SizeValue.Fill };
        if (!Multiline) hint = OneLine(hint);
        if (rests) hint = HiddenAtRest(hint);
        // Gone once the control holds text, whatever the hint's own look says; what is drawn is left out of the tree, which
        // hears the entry's own placeholder.
        var shown = new Box(new BoxStyle { Width = SizeValue.Fill, Populated = new StyleDiff { Opacity = 0 } },
            new Box(hint, placeholder));
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new ExcludeSemantics(shown), top: 0, start: 0, end: 0, bottom: 0));
        stack.Add(Child);
        return new Box(style, stack);
    }

    /// <summary>
    /// The label inside or cut out, laid out once at its raised place: the slot around it goes down half its own height and
    /// the label up half its own, which centres it on the slot at rest, and both go back when the control is focused or
    /// holds text. No state moves the layout.
    /// </summary>
    private Positioned LabelSlot(ComponentContext context, InputTheme slot, FieldParts parts, PartStyle label,
        VisualNode title, LabelPlacement placement, EdgeInsets padding, float edge, bool rests)
    {
        var theme = context.Theme;
        var cutout = placement == LabelPlacement.Cutout;
        // Cut out, a label is raised to the start of the container, past what leads the row.
        var past = cutout && Leading is not null
            ? (parts.Leading?.IconSize ?? IconSize.Dense) + (parts.Leading?.Padding?.Horizontal ?? 0) + (slot.Gap ?? 10)
                + padding.Start - edge
            : 0;
        // A translation's x is physical on both targets, so it takes the reading direction here.
        var back = context.TextDirection == TextDirection.RightToLeft ? -past : past;

        // The focused label takes its populated look and then its focused one: the raised type is stated once.
        var raisedType = label.Populated;
        var look = label with { Focus = PartDiff.Merge(raisedType, label.Focus) };
        if (!rests) look = look with { Role = raisedType?.Role ?? look.Role, Type = raisedType?.Type ?? look.Type };
        var raised = cutout ? Transform2D.FractionalTranslate(0, -0.5f) : Transform2D.Translate(0, 0);
        // One line rests the label at the container's middle. Several rest it on their first line, as Compose's two fields
        // place it: cut out at the top padding, inside at half a raised line under it, which is the slot's travel.
        var resting = Multiline
            ? Transform2D.Translate(back, cutout ? padding.Top : 0)
            : Transform2D.Translate(back, 0).WithFractionalTranslate(0, -0.5f);
        var drawn = OneLine(Look(theme, look)) with { Width = SizeValue.Fill };
        drawn = Travels(drawn, rests, resting, raised);
        VisualNode text = cutout ? new BorderCutout(title, slot.CutoutPadding ?? 0) : title;
        VisualNode named = new Box(drawn, text);
        if (TitleNames) named = new LabelPart(named);

        var travel = new BoxStyle { Width = SizeValue.Fill, Transition = drawn.Transition };
        var travels = Multiline && cutout ? Transform2D.Translate(0, 0) : Transform2D.FractionalTranslate(0, 0.5f);
        travel = Travels(travel, rests, travels, Transform2D.Translate(0, 0));
        if (Multiline)
        {
            // Several lines: the slot is one raised line at the top.
            var line = new Stack { Width = SizeValue.Fill };
            line.Add(RaisedLine(theme, label));
            line.Add(new Positioned(named, top: 0, start: 0, end: 0));
            return new Positioned(new Box(travel, line), top: cutout ? 0 : padding.Top, start: -past, end: 0);
        }

        return new Positioned(new Box(travel with { Height = SizeValue.Fill }, named),
            top: cutout ? -padding.Top : 0,
            start: -past,
            end: 0,
            // Inside, the slot is the container less its top padding at both ends, so a resting label sits in the middle.
            bottom: cutout ? -padding.Bottom : padding.Top - padding.Bottom);
    }

    /// <summary>A line of the raised label's type with nothing to read in it: the room a raised label takes.</summary>
    private Box RaisedLine(IAppTheme theme, PartStyle label)
    {
        var raised = new PartStyle { Role = label.Populated?.Role ?? label.Role, Type = label.Populated?.Type ?? label.Type };
        return new Box(Look(theme, raised), new Text("\u00a0", excludeFromSemantics: true));
    }

    private Box Surface(IAppTheme theme, FieldParts parts, BoxStyle box, bool floor, float height,
        EdgeInsets padding, LabelPlacement placement, bool rests, bool moves, Row row)
    {
        // As wide as the field's column, which takes the container's width.
        var style = box with { Width = SizeValue.Fill, Padding = padding };
        if (floor) style = style with { Height = SizeValue.Hug, MinHeight = height };
        if (moves && placement == LabelPlacement.Cutout) style = CutOut(style, rests);

        VisualNode content = row;
        if (parts.Indicator is { } indicator && !indicator.StatesNothing())
        {
            var line = Look(theme, indicator) with { Width = SizeValue.Fill, Height = SizeValue.Fill };
            // As tall as the row it lies under: a floored field hugs it, and a height of Fill would take the parent's.
            var under = new Stack { Width = SizeValue.Fill, Height = floor ? SizeValue.Hug : SizeValue.Fill };
            // Painted under the row, so it takes no press from it, and out to the container's edges.
            under.Add(new Positioned(new Box(line), top: -padding.Top, start: -padding.Start, end: -padding.End,
                bottom: -padding.Bottom));
            under.Add(row);
            content = under;
        }
        return new Box(style, content);
    }

    /// <summary>The line under the container, the field's live region, and the count at its end.</summary>
    private VisualNode? Supporting(IAppTheme theme, InputTheme slot, FieldParts parts, VisualNode? error)
    {
        var text = error ?? Helper;
        if (text is null && Counter is null) return null;
        var top = slot.SupportingGap ?? 0;
        // The line is the field's LIVE REGION on every target (#1332): a message that appears in it is announced once, and
        // it is read once where it stands. Its part describes the control around the region, since a part inside it would
        // describe the region itself.
        VisualNode? described = text is null
            ? null
            : new DescriptionPart(new LiveRegion(new Box(OneLine(Spaced(Look(theme, parts.Supporting), top: top)), text)));
        if (Counter is not { } counter) return described;

        var line = new Row(gap: slot.Gap ?? 10) { Width = SizeValue.Fill, Cross = CrossAlign.Start };
        line.Add(new Flexible(described ?? new Spacer(), 1));
        line.Add(new Box(OneLine(Spaced(Look(theme, parts.Counter), top: top)), counter));
        return line;
    }

    private BoxStyle Look(IAppTheme theme, PartStyle? part) =>
        part is null ? new BoxStyle() : part.ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);

    /// <summary>A part that states nothing puts its content in the row as it is.</summary>
    private VisualNode Dressed(IAppTheme theme, PartStyle? part, VisualNode content) =>
        part is null || part.StatesNothing() ? content : new Box(Look(theme, part), content);

    private VisualNode Affix(IAppTheme theme, PartStyle? part, VisualNode content, bool rests)
    {
        var style = OneLine(Look(theme, part));
        return new Box(rests ? HiddenAtRest(style) : style, content);
    }

    /// <summary>A part's own padding with a gap the slot states added to it.</summary>
    private static BoxStyle Spaced(BoxStyle style, float top = 0, float bottom = 0)
    {
        var own = style.Padding;
        return style with { Padding = new EdgeInsets(own.Start, own.Top + top, own.End, own.Bottom + bottom) };
    }

    private static BoxStyle OneLine(BoxStyle style) =>
        style with { Content = ContentStyle.Merge(style.Content, new ContentStyle { MaxLines = 1 }) };

    /// <summary>Not seen while a label rests where it is: shown once the control is focused or holds text.</summary>
    private static BoxStyle HiddenAtRest(BoxStyle style) => style with
    {
        Opacity = 0,
        Populated = (style.Populated ?? new StyleDiff()) with { Opacity = style.Opacity ?? 1 },
        Focus = (style.Focus ?? new StyleDiff()) with { Opacity = style.Opacity ?? 1 },
    };

    private static BoxStyle Travels(BoxStyle style, bool rests, Transform2D resting, Transform2D raised)
    {
        if (!rests) return style with { Transform = raised };
        return style with
        {
            Transform = resting,
            Populated = (style.Populated ?? new StyleDiff()) with { Transform = raised },
            Focus = (style.Focus ?? new StyleDiff()) with { Transform = raised },
        };
    }

    /// <summary>The border makes way for the label raised onto it: in the states that raise it, or always.</summary>
    private static BoxStyle CutOut(BoxStyle style, bool rests)
    {
        if (!rests) return style with { Border = style.Border with { Cutout = true } };
        var focused = style.Focus?.Border ?? style.Border;
        var populated = style.Populated?.Border ?? style.Border;
        return style with
        {
            Populated = (style.Populated ?? new StyleDiff()) with { Border = populated with { Cutout = true } },
            Focus = (style.Focus ?? new StyleDiff()) with { Border = focused with { Cutout = true } },
        };
    }
}
