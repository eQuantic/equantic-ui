using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's TextInput (spec B9): a <see cref="TextEntry"/> of one line or of several in a <see cref="Field"/>,
/// which draws its title, its container, what stands at each end and the helper or error line under it from the theme's
/// fields (<see cref="IAppTheme.Input"/>). The line is ALWAYS reserved, so error swaps never shift layout. Neither the
/// focus nor a keystroke builds it again: what its parts show of them is the theme's rules.
/// </summary>
public sealed class TextInput : StatefulComponent
{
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
        bool obscure = false, FocusNode? focusNode = null, ITextInputFormatter? formatter = null,
        int lines = 1, bool readOnly = false, VisualNode? counter = null)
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
        ReadOnly = readOnly;
        Counter = counter;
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
    /// Enter writes a line in it, where in a field of one line it writes nothing. Photon draws the box and one line of the
    /// text, and writes no line, until #2925. Flutter's <c>TextField.maxLines</c> and <c>minLines</c>, given the same number.
    /// </para>
    /// </summary>
    public int Lines { get; private set; }

    /// <summary>Whether the text is read and not written (<see cref="TextEntry.ReadOnly"/>), drawn as the theme's read-only
    /// parts state.</summary>
    public bool ReadOnly { get; private set; }

    /// <summary>A count at the end of the line under the field: <c>12/100</c>. Flutter's
    /// <c>InputDecoration.counter</c>.</summary>
    public VisualNode? Counter { get; private set; }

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
        ReadOnly = fresh.ReadOnly;
        Counter = fresh.Counter;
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
        // The field keeps what was typed on its position until the page builds it again (#996), and this component holds the
        // field but not the value: it keeps the last value the field reported, until its parent configures it again
        // (AdoptConfig) with what the page holds, so a build of its own never brings an older value back. With no handler
        // there is no page to tell, and the field stays one nobody edits.
        var entry = new TextEntry(Value, OnChanged is null ? null : value =>
        {
            Value = value;
            OnChanged?.Invoke(value);
        },
            label: named ? AccessibleName(SemanticLabel!) : null,
            placeholder: Placeholder,
            disabled: Disabled,
            obscure: Obscure,
            invalid: Drawn(Error) is not null,
            kind: Kind,
            formatter: Formatter,
            lines: Lines,
            drawsPlaceholder: false,
            readOnly: ReadOnly);
        // The entry's focus is the node's (#1900). What the node may do is written at every build, as Flutter's TextField
        // writes it: a disabled entry is no control, and a Focus around no control is a stop of its own.
        var focused = new Focus(entry, FocusNode, Autofocus, canRequestFocus: !Disabled);
        // The title names the entry through its part, unless the app names the field itself (SemanticLabel), which then
        // names it with the affixes in parentheses as the entry's own label. Beside a title the affixes are read where they
        // stand. An empty string draws nothing: no error, no helper, no title.
        return new Field(focused, title: Title, helper: Drawn(Helper) ?? new Text(""), error: Error, leading: Leading,
            trailing: Trailing, prefix: Affix(Prefix), suffix: Affix(Suffix),
            placeholder: Placeholder is { Length: > 0 } hint ? new Text(hint) : null, counter: Counter, disabled: Disabled,
            readOnly: ReadOnly, titleHidden: TitleHidden, size: Size, style: Style, titleNames: !named,
            multiline: Lines > 1);
    }

    /// <summary>What a part draws: null for a text of nothing but spaces, which drew nothing when the parts were
    /// strings and must not reserve a title's gap or turn the field red now. Read through its plain words, since a
    /// text built from runs keeps them there and not in its content.</summary>
    internal static VisualNode? Drawn(VisualNode? node) =>
        node is Text text && string.IsNullOrWhiteSpace(text.PlainContent) ? null : node;

    private static Text? Affix(string? text) => text is { Length: > 0 } ? new Text(text) : null;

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
