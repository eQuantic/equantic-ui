using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The decoration of a field (#815): a title, a container around any control, what stands at each end of its row, and the
/// helper or error line under it. Every part is drawn from the theme's <see cref="IAppTheme.Input"/> slot laid over the
/// SDK's own fields (<see cref="InputTheme.Default"/>), with this instance's <see cref="Style"/> over both.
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

    /// <summary>The trailing content was dressed by the component that built it, as a search field's clear button is, whose
    /// states are its own.</summary>
    internal bool TrailingDressed { get => _trailingDressed; init => _trailingDressed = value; }
    private bool _trailingDressed;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The SDK's fields, the theme's over them and the instance's over both (§3.10).
        var slot = InputTheme.Merge(InputTheme.Merge(InputTheme.Default, theme.Input), Style)!;
        var size = Size ?? ControlMetrics.DefaultSize(context, SizeVariant.Large, slot.Controls);
        // A theme's default may be a size a field has no rung for, one stated for every control of a subtree: the field
        // takes its smallest.
        if (size is SizeVariant.Small or SizeVariant.XSmall) size = SizeVariant.Medium;

        var error = TextInput.Drawn(Error);
        var parts = slot.Rest ?? new FieldParts();
        if (ReadOnly) parts = FieldParts.Merge(parts, slot.ReadOnly)!;
        if (error is not null) parts = FieldParts.Merge(parts, slot.Error)!;

        var placement = slot.LabelPlacement ?? LabelPlacement.Above;
        var title = TitleHidden ? null : TextInput.Drawn(Title);
        // A label that sits in the container travels between two places, unless the theme keeps it raised.
        var moves = title is not null && placement != LabelPlacement.Above;
        var rests = moves && slot.LabelAlwaysRaised != true;

        // A size lays its look over the container's, from the fields' own ladder only: the theme's states a button's type.
        var container = ControlMetrics.Laid(context, size, slot.Controls, parts.Container) ?? new PartStyle();
        var padding = container.Padding ?? EdgeInsets.Zero;
        if (!moves && placement != LabelPlacement.Above && slot.UnlabelledPadding is { } unlabelled) padding = unlabelled;
        if (Multiline && slot.MultilinePadding is { } several) padding = several;
        var gap = slot.Gap ?? 10;
        var height = ControlMetrics.Height(context, size, slot.Controls);
        // A label inside or several lines make the field's height its floor, held by a strut in the control's place: a box
        // that only states a minimum would leave a short row at its top.
        var floor = placement != LabelPlacement.Above || Multiline;

        var row = new Row(gap: gap) { Height = floor ? SizeValue.Hug : SizeValue.Fill, Cross = CrossAlign.Center };
        if (Leading is { } leading) row.Add(Dressed(theme, parts.Leading, leading));

        var control = ControlBox(theme, parts, rests);
        if (moves)
        {
            var line = new Row(gap: gap) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
            if (Prefix is { } before) line.Add(Affix(theme, parts.Prefix, before, rests));
            line.Add(new Flexible(control, 1));
            if (Suffix is { } after) line.Add(Affix(theme, parts.Suffix, after, rests));
            var content = new Column(gap: 0) { Width = SizeValue.Fill };
            var label = parts.Label ?? new PartStyle();
            // Inside, the content starts under a raised label's line.
            if (placement == LabelPlacement.Inside) content.Add(RaisedLine(theme, label));
            content.Add(line);
            var travel = Held(height, padding);
            travel.Add(LabelSlot(context, slot, parts, label, title!, placement, padding, rests));
            travel.Add(content);
            row.Add(new Flexible(travel, 1));
        }
        else
        {
            VisualNode held = control;
            if (floor)
            {
                var strut = Held(height, padding);
                strut.Add(control);
                held = strut;
            }
            if (Prefix is { } before) row.Add(Affix(theme, parts.Prefix, before, rests));
            row.Add(new Flexible(held, 1));
            if (Suffix is { } after) row.Add(Affix(theme, parts.Suffix, after, rests));
        }
        if (Trailing is { } trailing) row.Add(TrailingDressed ? trailing : Dressed(theme, parts.Trailing, trailing));

        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        if (title is not null && placement == LabelPlacement.Above)
        {
            // A label that stays above takes no populated type: there is nowhere for it to travel to.
            var label = parts.Label ?? new PartStyle();
            if (label.Populated is { } populated)
                label = label with { Populated = populated with { Role = null, Type = null } };
            var style = Look(theme, label) with { Padding = new EdgeInsets(0, 0, 0, slot.LabelGap ?? 0) };
            var drawn = new Box(style, title);
            column.Add(TitleNames ? new LabelPart(drawn) : drawn);
        }

        var surface = Surface(theme, parts, container, height, floor, padding, placement, rests, moves, row);
        column.Add(ContainerBuilder is { } wrap ? wrap(surface) : surface);
        if (Supporting(theme, slot, parts, error) is { } below) column.Add(below);
        return new Primitives.Control(column, Disabled, Populated);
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
    private Box ControlBox(IAppTheme theme, FieldParts parts, bool rests)
    {
        var style = Look(theme, ChildIsHint ? parts.Placeholder : parts.Input) with { Width = SizeValue.Fill };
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
        VisualNode title, LabelPlacement placement, EdgeInsets padding, bool rests)
    {
        var theme = context.Theme;
        var cutout = placement == LabelPlacement.Cutout;
        // Cut out, a label is raised to the start of the container, past what leads the row.
        var past = cutout && Leading is not null
            ? (parts.Leading?.IconSize ?? IconSize.Dense) + (slot.Gap ?? 10)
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
            return new Positioned(new Box(travel, line), top: cutout ? -padding.Top : 0, start: -past, end: 0);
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

    private Box Surface(IAppTheme theme, FieldParts parts, PartStyle container, float height, bool floor,
        EdgeInsets padding, LabelPlacement placement, bool rests, bool moves, Row row)
    {
        var style = Look(theme, container) with { Width = SizeValue.Fill, Padding = padding };
        style = floor ? style with { MinHeight = height } : style with { Height = height };
        if (moves && placement == LabelPlacement.Cutout) style = CutOut(style, rests);

        VisualNode content = row;
        if (parts.Indicator is { } indicator && !indicator.StatesNothing())
        {
            var line = Look(theme, indicator) with { Width = SizeValue.Fill, Height = SizeValue.Fill };
            var under = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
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
        var top = new EdgeInsets(0, slot.SupportingGap ?? 0, 0, 0);
        // The line is the field's LIVE REGION on every target (#1332): a message that appears in it is announced once, and
        // it is read once where it stands. Its part describes the control around the region, since a part inside it would
        // describe the region itself.
        VisualNode? described = text is null
            ? null
            : new DescriptionPart(new LiveRegion(new Box(OneLine(Look(theme, parts.Supporting)) with { Padding = top }, text)));
        if (Counter is not { } counter) return described;

        var line = new Row(gap: slot.Gap ?? 10) { Width = SizeValue.Fill, Cross = CrossAlign.Start };
        line.Add(new Flexible(described ?? new Spacer(), 1));
        line.Add(new Box(OneLine(Look(theme, parts.Counter)) with { Padding = top }, counter));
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
