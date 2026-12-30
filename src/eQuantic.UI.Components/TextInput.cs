using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's TextInput (spec B9): text entry, of one line or of several, in a stateful container — title above
/// (Label role, 6dp gap), Radius.Md box with 1dp BorderStrong on Surface (2dp Primary when focused,
/// padding compensates -1dp; Destructive when errored, focus keeps it), leading icon slot, and the
/// helper/error line ALWAYS reserved below (5dp gap) so error swaps never shift layout. The FIRST
/// stateful library component: focus is INTERNAL state fed by the <see cref="Focus"/> around the entry — the
/// positional reconciler retains the instance across the form's controlled re-renders while
/// <see cref="AdoptConfig"/> carries each fresh value in. v1 fences: keyboard hints and the trailing
/// slot (clear/eye/counter) land with IME at M4; disabled shows the SurfaceSubtle fill (the 38%
/// opacity group joins with the engine's opacity primitive).
/// </summary>
public sealed class TextInput : StatefulComponent
{
    private bool _focused;

    /// <summary>
    /// The size a field of text is given, or null for the theme's. It has no small one (spec B9), which is refused where it
    /// is written, not at the first build, inside the page's error boundary.
    /// </summary>
    internal static SizeVariant? FieldSize(SizeVariant? size)
    {
        if (size is SizeVariant.Small or SizeVariant.XSmall)
            throw new ArgumentOutOfRangeException(nameof(size),
                $"A text field has no Small or XSmall size: text and padding cannot fit 32dp or less (spec B9), and {size} was asked for.");
        return size;
    }

    public TextInput(string value, Action<string>? onChanged = null, VisualNode? title = null,
        string? placeholder = null, VisualNode? helper = null, VisualNode? error = null,
        VisualNode? leading = null, SizeVariant? size = null, VisualNode? trailing = null,
        TextEntryKind kind = TextEntryKind.Text, string? prefix = null, string? suffix = null,
        InputTheme? style = null, string? semanticLabel = null, bool disabled = false, bool autofocus = false,
        bool obscure = false, FocusNode? focusNode = null, ITextInputFormatter? formatter = null, int lines = 1,
        Autofill? autofill = null)
    {
        Value = value;
        OnChanged = onChanged;
        Title = title;
        SemanticLabel = semanticLabel;
        Placeholder = placeholder;
        Helper = helper;
        Error = error;
        Leading = leading;
        Trailing = trailing;
        Size = FieldSize(size);
        Kind = kind;
        Prefix = prefix;
        Suffix = suffix;
        Style = style;
        Disabled = disabled;
        Autofocus = autofocus;
        Obscure = obscure;
        FocusNode = focusNode;
        Formatter = formatter;
        Lines = LinesOf(lines, obscure);
        Autofill = autofill;
    }

    /// <summary>The lines a field is made with, refused where it is made: a field has one at least, and no target hides
    /// what is typed in several.</summary>
    private static int LinesOf(int lines, bool obscure)
    {
        if (lines < 1) throw new ArgumentOutOfRangeException(nameof(lines), "A text field has one line at least.");
        if (lines > 1 && obscure)
            throw new ArgumentException("A field that hides what is typed has one line: no target hides several.", nameof(lines));
        return lines;
    }

    public string Value { get; private set; }
    public Action<string>? OnChanged { get; private set; }
    /// <summary>
    /// What is drawn above the box, in the label role and the secondary colour when it names neither: a string,
    /// or a node of the app's own. It names the entry through its part (#1916), so a title
    /// that is a component of the app's own names the field by the words it draws. Flutter's
    /// <c>InputDecoration.label</c>.
    /// </summary>
    public VisualNode? Title { get; private set; }

    /// <summary>
    /// The field's name when it is not the title's words, a string never drawn: for a form that draws its labels
    /// in a cell of its own, where a part beside the field would reach every field of the form. It names the
    /// entry over the title, the affixes after it. Flutter's <c>semanticLabel</c>.
    /// </summary>
    public string? SemanticLabel { get; private set; }

    /// <summary>
    /// Whether the title is left out of the drawing, for a form that draws its labels itself: nothing above the
    /// box repeats the one the form already drew (#1780). The field is then named by
    /// <see cref="SemanticLabel"/>, which it refuses to be without. Backed by a field, so
    /// <see cref="AdoptConfig"/> can carry it.
    /// </summary>
    public bool TitleHidden { get => _titleHidden; init => _titleHidden = value; }
    private bool _titleHidden;
    public string? Placeholder { get; private set; }

    /// <summary>What the line below the box says while there is no error, in the caption role and the muted
    /// colour when it names neither: a string, or a node of the app's own. It describes the entry through its
    /// part (#1916).</summary>
    public VisualNode? Helper { get; private set; }

    /// <summary>Non-null switches the container/helper to Destructive (validation is the APP's
    /// call — on blur or submit, never per keystroke on first entry; spec B9). Drawn in the line below the box
    /// in the destructive colour when it names none, it describes the entry in the helper's place.</summary>
    public VisualNode? Error { get; private set; }

    /// <summary>
    /// What leads the row inside the field's box: <c>Icon(Icons.Search)</c>, or a node of the developer's own, a flag
    /// beside a dialling code (#2091). It is drawn in a box that states the slot's icon size and the muted text colour
    /// (spec B9), so an <see cref="Icon"/> that names neither is drawn as the leading glyph always was. In a field of
    /// several <see cref="Lines"/> it stands beside the first.
    /// </summary>
    public VisualNode? Leading { get; private set; }

    /// <summary>
    /// What sits at the end of the row, INSIDE the field's box — a slot rather than a glyph,
    /// because the things that belong there are interactive: the button that opens a date
    /// picker, a clear affordance, a password reveal.
    /// <para>
    /// A slot and not an <c>Icons</c> plus a callback, so the caller owns the semantics. A date
    /// field's opener has to be the ANCHOR of its own popover, and only the caller can hand that
    /// in already wired.
    /// </para>
    /// <para>In a field of several <see cref="Lines"/> it stands beside the first.</para>
    /// </summary>
    public VisualNode? Trailing { get; private set; }

    /// <summary>The field's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Large"/> where no theme states one. A field has no rung under the medium (spec B9).</summary>
    public SizeVariant? Size { get; private set; }

    /// <summary>What the field takes (<see cref="TextEntry.Kind"/>): the keyboard a phone opens, the
    /// autofill offered, and whether the text is prose.</summary>
    public TextEntryKind Kind { get; private set; }

    /// <summary>What the browser or the platform offers to fill the field with, when it is not what the
    /// <see cref="Kind"/> implies: a name, a postal code, the code a message brought. Null leaves it to the kind
    /// (<see cref="TextEntry.Autofill"/>).</summary>
    public Autofill? Autofill { get; private set; }

    /// <summary>
    /// Text drawn before the entry, inside the field's box, in the muted colour: a currency's symbol.
    /// Part of the value rather than a label, as <see cref="Stepper.Suffix"/> is. A field named by its
    /// <see cref="SemanticLabel"/> is announced with it after the name (<c>Price (€)</c>), and beside a title
    /// it is read where it stands, after the title and before the entry. Flutter's
    /// <c>InputDecoration.prefixText</c>.
    /// </summary>
    public string? Prefix { get; private set; }

    /// <summary>Text drawn after the entry, inside the field's box, in the muted colour: a unit, or a
    /// currency's symbol where the culture writes it after the amount. Announced as
    /// <see cref="Prefix"/> is. Flutter's <c>InputDecoration.suffixText</c>.</summary>
    public string? Suffix { get; private set; }

    /// <summary>
    /// The rule every edit of the field passes through before it lands, handed to its entry (#1974): a mask's
    /// <c>MaskFormatter</c>, or an app's own. It keeps its own state (a history, an overwrite mode), so a parent keeps
    /// one instance across its rebuilds.
    /// </summary>
    public ITextInputFormatter? Formatter { get; private set; }

    /// <summary>This field's own look, laid over the theme's <see cref="IAppTheme.Input"/> slot with
    /// <see cref="InputTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public InputTheme? Style { get; private set; }

    /// <summary>A constructor argument, as the three settings after it are (#2142): this instance is kept across the
    /// parent's rebuilds, and <see cref="AdoptConfig"/> carries each from the fresh one.</summary>
    public bool Disabled { get; private set; }

    /// <summary>Whether the field takes the keyboard when it first appears, a search overlay's, unless somebody is
    /// typing in another field of the same scope: Flutter's <c>autofocus</c>, asked once.</summary>
    public bool Autofocus { get; private set; }
    public bool Obscure { get; private set; }

    /// <summary>
    /// The node that holds the field's focus, kept by the component that builds the field, or null for one kept at the
    /// field's place: Flutter's <c>TextField.focusNode</c> (#1900). It puts the keyboard in the field
    /// (<c>email.RequestFocus()</c>) and says whether it is there. Its <c>CanRequestFocus</c> is the field's: false while
    /// it is disabled. A <see cref="Focus"/> around the field hears it change too, which is where a form learns that the
    /// field was left and may say what is wrong with it.
    /// </summary>
    public FocusNode? FocusNode { get; private set; }

    /// <summary>
    /// How many lines of text the field shows (<see cref="TextEntry.Lines"/>): one, or several for a message, a note or a
    /// description (#2836). The box is as tall as they are, whatever is typed, and what goes past them scrolls. The first
    /// stands where the text of a field of one line does, and <see cref="Leading"/>, <see cref="Prefix"/>,
    /// <see cref="Suffix"/> and <see cref="Trailing"/> stand beside it, each centred on it.
    /// <para>
    /// Enter writes a line in it, where in a field of one line it writes nothing. Flutter's <c>TextField.maxLines</c> and
    /// <c>minLines</c>, given the same number.
    /// </para>
    /// </summary>
    public int Lines { get; private set; }

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not TextInput fresh) return;
        Value = fresh.Value;
        OnChanged = fresh.OnChanged;
        Title = fresh.Title;
        SemanticLabel = fresh.SemanticLabel;
        _titleHidden = fresh.TitleHidden;
        Placeholder = fresh.Placeholder;
        Helper = fresh.Helper;
        Error = fresh.Error;
        Leading = fresh.Leading;
        Trailing = fresh.Trailing;
        Size = fresh.Size;
        Kind = fresh.Kind;
        Prefix = fresh.Prefix;
        Suffix = fresh.Suffix;
        Style = fresh.Style;
        Formatter = fresh.Formatter;
        Disabled = fresh.Disabled;
        Autofocus = fresh.Autofocus;
        Obscure = fresh.Obscure;
        FocusNode = fresh.FocusNode;
        Lines = fresh.Lines;
        Autofill = fresh.Autofill;
    }

    public override VisualNode Build(ComponentContext context)
    {
        // A hidden title draws nothing, so the field would be named by nothing at all: refused, as loudly as a
        // form would otherwise go silent for a screen reader.
        // A name of nothing but spaces is no name, as a select's label of spaces is none (#1988).
        var named = !string.IsNullOrWhiteSpace(SemanticLabel);
        if (TitleHidden && !named)
            throw new InvalidOperationException(
                "A field whose title is hidden is named by its semanticLabel (a DateTimePicker's dateSemanticLabel): "
                + "give it one, with the words the form draws beside it, or show the title (#1609).");
        var theme = context.Theme;
        // The instance's style over the theme's Input slot, then its control ladder, then the component's own (§3.10).
        var slot = InputTheme.Merge(theme.Input, Style);
        var size = Size ?? ControlMetrics.DefaultSize(context, SizeVariant.Large, slot?.Controls);
        // A theme's default may be a size a field has no rung for, one stated for every control of a subtree: the field
        // takes its smallest.
        if (size is SizeVariant.Small or SizeVariant.XSmall) size = SizeVariant.Medium;
        var height = ControlMetrics.Height(context, size, slot?.Controls);

        // An empty string draws nothing, as it did when these were strings: no error, no helper, no title above.
        var title = Drawn(Title);
        var error = Drawn(Error);
        var hasError = error is not null;
        var borderColor = hasError
            ? theme.Colors(Variant.Destructive).Base
            : _focused ? theme.Colors(Variant.Primary).Base : slot?.BorderColor ?? theme.BorderStrong;
        var restBorder = slot?.BorderWidth ?? 1f;
        var focusBorder = slot?.FocusBorderWidth ?? 2f;
        var borderWidth = _focused ? focusBorder : restBorder;
        // spec: the thicker focus border takes its extra width from the padding, so the text stays put
        var restPadding = slot?.PaddingX ?? 14f;
        var paddingX = _focused ? restPadding - (focusBorder - restBorder) : restPadding;

        // The caption is both the VISIBLE helper/error line below and the entry's accessible description, through
        // its part: what a screen reader hears is exactly what the sighted user reads.
        var caption = error ?? Drawn(Helper) ?? new Text("");
        // The title names the entry through its part, unless the app names the field itself (SemanticLabel), which
        // then names it with the affixes in parentheses as the entry's own label. Beside a title the affixes are
        // read where they stand: a part inside the row would reach the entry there first and claim it, and the
        // title and the line below, one level out, would then name and describe the dialog around the field.

        // A field of several lines is as tall as they are, and its first line is a field of one: the text starts where
        // that field centres its own, and what stands beside it stands in a cell as tall as that field's box is inside its
        // border. The thicker focus border takes its extra from both, so nothing moves and the box does not grow, whether
        // or not a large line leaves it room: the cell at rest keeps what the thicker border will take.
        var several = Lines > 1;
        var line = theme.Type(TypeRole.BodyL).ScaledLineHeight(context.TypeScale);
        var cell = MathF.Max(height - 2 * borderWidth, line + 2 * (MathF.Max(restBorder, focusBorder) - borderWidth));

        // Fill the container's content box so Cross=Center centers within the 48dp frame —
        // a hug-height row would sit at the top of the Box on both targets.
        var row = several
            ? new Row(gap: slot?.Gap ?? 10) { Cross = CrossAlign.Start }
            : new Row(gap: slot?.Gap ?? 10) { Height = SizeValue.Fill, Cross = CrossAlign.Center };
        if (Leading is { } leading)
        {
            // Spec B9: the 20dp leading glyph in the muted colour, stated for whatever the node is (#2091).
            row.Add(Beside(new Box(new BoxStyle
            {
                Foreground = theme.TextMuted,
                Content = new ContentStyle { IconSize = slot?.IconSize ?? IconSize.Dense },
            }, leading), several, cell));
        }
        if (Prefix is { Length: > 0 } prefix) row.Add(Beside(Affix(prefix, theme), several, cell));
        // The field keeps what was typed on its position until the page builds it again (#996), and
        // this component holds the field but not the value: it rebuilds on its own when the focus
        // moves, from the value its parent last handed it. So it keeps the last value the field
        // reported, until its parent configures it again (AdoptConfig) with what the page holds.
        // Without it, a form that kept the value without SetState saw the field go back to the
        // value it held before the typing the moment the focus left. With no handler there is no page
        // to tell, and the field stays one nobody edits: it gets no handler of this component's either.
        var entry = new TextEntry(Value, OnChanged is null ? null : value =>
        {
            Value = value;
            OnChanged?.Invoke(value);
        },
            label: named ? AccessibleName(SemanticLabel!) : null,
            placeholder: Placeholder,
            disabled: Disabled,
            obscure: Obscure,
            invalid: hasError,
            kind: Kind,
            formatter: Formatter,
            role: TypeRole.BodyL,
            lines: Lines,
            autofill: Autofill);
        // The entry's focus is the node's (#1900). What the node may do is written at every build, as Flutter's TextField
        // writes it: a disabled entry is no control, and a Focus around no control is a stop of its own. It stands around
        // what places a field of several lines, so its node stays where it is when the app gives the field more of them.
        var focusable = new Focus(several
                ? new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.Symmetric(0, (cell - line) / 2) }, entry)
                : entry,
            FocusNode, Autofocus,
            onFocusChange: focused => SetState(() => _focused = focused),
            canRequestFocus: !Disabled);
        row.Add(new Flexible(focusable, 1));
        if (Suffix is { Length: > 0 } suffix) row.Add(Beside(Affix(suffix, theme), several, cell));
        if (Trailing is { } trailing)
        {
            row.Add(Beside(trailing, several, cell));
        }

        var container = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = several ? SizeValue.Hug : height,
            MinHeight = several ? height : 0,
            Background = Disabled ? (slot?.DisabledFill ?? theme.SurfaceSubtle) : (slot?.Fill ?? theme.Surface),
            // The entry takes the ink and the type of the box it is in, so a field says both: the app may put it in a
            // section of another ink.
            Foreground = theme.TextPrimary,
            CornerRadius = new CornerRadii(slot?.Radius ?? theme.Shape(ShapeScale.Medium)),
            Border = new Border(borderWidth, borderColor),
            Padding = EdgeInsets.Symmetric(paddingX, 0),
        }, row);

        // The title, the box and the line below it are one column's children, so the parts beside the entry reach it
        // together: a part that reached it claims it, and one further out would describe the dialog around the
        // field instead. The gaps are the title's and the line's own padding.
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        if (title is not null && !TitleHidden)
        {
            var drawn = new Box(new BoxStyle
            {
                Foreground = theme.TextSecondary,
                Content = new ContentStyle { Role = slot?.LabelRole ?? TypeRole.Label },
                Padding = new EdgeInsets(0, 0, 0, slot?.LabelGap ?? 6),
            }, title);
            column.Add(named ? drawn : new LabelPart(drawn));
        }
        column.Add(container);

        // The helper/error line is ALWAYS reserved — swaps never shift the form (spec B9).
        var captionColor = hasError ? theme.Colors(Variant.Destructive).Base : theme.TextMuted;
        // The line is the field's LIVE REGION on every target (#1332): it is always there, so a message that
        // appears in it is announced once, and it is read once where it stands. Its part describes the entry by
        // the same words, around the region, since a part inside it would describe the region itself.
        column.Add(new DescriptionPart(new LiveRegion(new Box(new BoxStyle
        {
            Foreground = captionColor,
            Content = new ContentStyle { Role = slot?.CaptionRole ?? TypeRole.Caption, MaxLines = 1 },
            Padding = new EdgeInsets(0, slot?.CaptionGap ?? 5, 0, 0),
        }, caption))));
        return column;
    }

    /// <summary>What a part draws: null for a text of nothing but spaces, which drew nothing when the parts were
    /// strings and must not reserve a title's gap or turn the field red now. Read through its plain words, since a
    /// text built from runs keeps them there and not in its content.</summary>
    internal static VisualNode? Drawn(VisualNode? node) =>
        node is Text text && string.IsNullOrWhiteSpace(text.PlainContent) ? null : node;

    /// <summary>What stands beside the text of a field: as it is in a field of one line, whose row centres it, and in a
    /// field of several centred in <paramref name="cell"/>, the height that row has, so it stands beside the first
    /// line.</summary>
    private static VisualNode Beside(VisualNode node, bool several, float cell)
    {
        if (!several) return node;
        var beside = new Row { Height = cell, Cross = CrossAlign.Center };
        beside.Add(node);
        return beside;
    }

    /// <summary>A prefix or a suffix: the entry's type role, so the two share a baseline, in the muted
    /// colour, and never wrapped.</summary>
    private static Text Affix(string text, IAppTheme theme) =>
        new Text(text, TypeRole.BodyL, theme.TextMuted, maxLines: 1);

    /// <summary>
    /// The entry's name when the app names the field itself: <paramref name="label"/>, and the affixes in
    /// parentheses after it (<c>Price (€)</c>, <c>Weight (g)</c>), since what is drawn beside the entry is part of
    /// what it holds.
    /// </summary>
    private string AccessibleName(string label)
    {
        var affixes = (Prefix ?? "") + (Prefix is { Length: > 0 } && Suffix is { Length: > 0 } ? " " : "") + (Suffix ?? "");
        return affixes.Length > 0 ? SdkStrings.NamedWithAffixes(label, affixes) : label;
    }
}
