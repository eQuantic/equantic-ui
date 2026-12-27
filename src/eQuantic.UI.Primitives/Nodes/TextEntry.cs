namespace eQuantic.UI.Primitives;

/// <summary>
/// Single-line text ENTRY (the B9/B10 primitive): value + placeholder + change/submit/focus
/// callbacks. The web realizer lowers it to a real chrome-less <c>&lt;input&gt;</c> (the browser
/// owns caret/selection/IME); the CONTAINER chrome (border, states, label) belongs to the
/// composing component. Native renders the layout-correct one-line frame through the W4 text
/// placeholder pattern — caret/selection/IME land at M4, and the spec fixes the visual contract
/// NOW so forms don't re-layout later (spec B9).
/// </summary>
public sealed class TextEntry : VisualNode
{
    public override string NodeKind => "textEntry";

    /// <summary>
    /// Every knob is an argument, which the <c>TextEntry</c> factory mirrors, so a screen never sets one in an
    /// initializer (#2142). The four a factory tail used to carry come first, in its order.
    /// </summary>
    public TextEntry(string value, Action<string>? onChanged = null, string? label = null, string? placeholder = null,
        bool disabled = false, bool obscure = false, string? description = null, bool invalid = false,
        Action? onSubmit = null, Action<bool>? onFocusChanged = null, TextEntryKind kind = TextEntryKind.Text,
        ITextInputFormatter? formatter = null, TypeRole? role = null, bool autofocus = false,
        bool selectOnFocus = false, int lines = 1, bool drawsPlaceholder = true, bool readOnly = false)
    {
        Value = value;
        OnChanged = onChanged;
        Label = label;
        Placeholder = placeholder;
        Disabled = disabled;
        Obscure = obscure;
        Description = description;
        Invalid = invalid;
        OnSubmit = onSubmit;
        OnFocusChanged = onFocusChanged;
        Kind = kind;
        Formatter = formatter;
        Role = role;
        Autofocus = autofocus;
        SelectOnFocus = selectOnFocus;
        Lines = lines;
        DrawsPlaceholder = drawsPlaceholder;
        ReadOnly = readOnly;
    }

    public string Value { get; }
    public Action<string>? OnChanged { get; }

    /// <summary>Shown in TextMuted while <see cref="Value"/> is empty — never a label substitute.</summary>
    public string? Placeholder { get; }

    /// <summary>The accessible NAME assistive tech announces (aria-label on web, the AX label on
    /// native). A placeholder disappears the moment the field holds text — it is a hint, not a
    /// name — so a field without a visible label states one here.</summary>
    public string? Label { get; }

    /// <summary>The accessible DESCRIPTION — the caption text (helper or error) the composing
    /// component shows beside the field. The web realizer keeps a visually hidden twin of it
    /// INSIDE the entry (the association target, and a polite live region so swaps announce),
    /// because the visible caption is a sibling node the entry cannot reference. Native fence:
    /// joins when the semantics tree carries descriptions.</summary>
    public string? Description { get; }

    /// <summary>The value currently FAILS validation — surfaced as a STATE (web
    /// <c>aria-invalid</c>, the semantics tree's <see cref="SemanticNode.Invalid"/> on Photon), never
    /// worded into the name or description.</summary>
    public bool Invalid { get; }

    /// <summary>Keyboard submit (Enter / the keyboard's return action).</summary>
    public Action? OnSubmit { get; }

    /// <summary>Focus transitions — the composing component's state hook (focused border etc.).</summary>
    public Action<bool>? OnFocusChanged { get; }

    public bool Disabled { get; }

    /// <summary>Password entry: glyphs render obscured (web <c>type=password</c>).</summary>
    public bool Obscure { get; }

    /// <summary>
    /// What the field takes: an e-mail address, a telephone number, a web address, a whole number or
    /// a number with a fraction, each with or without a sign, or prose (the default). A
    /// phone opens that kind's keyboard, the browser and the platform offer its autofill, and a value is
    /// not spell-checked or autocorrected. Independent of <see cref="Obscure"/>: a PIN is a <see cref="TextEntryKind.Number"/>
    /// that hides what is typed. A multi-line field is prose whatever its kind.
    /// </summary>
    public TextEntryKind Kind { get; }

    /// <summary>
    /// The rule every edit of the field passes through before it lands, and the door its undo, redo and overwrite
    /// commands reach (#1966): a mask's <c>MaskFormatter</c>, or an app's own. Null takes every edit as it is made.
    /// </summary>
    public ITextInputFormatter? Formatter { get; }

    /// <summary>
    /// Type role of the entry text. Null takes the type the box around it hands down (<see cref="BoxStyle.Content"/>),
    /// as a <see cref="Text"/> does, and <see cref="TypeRole.BodyL"/> where none is handed down. Its ink is the
    /// foreground handed down the same way (#3010).
    /// </summary>
    public TypeRole? Role { get; }

    /// <summary>
    /// Takes focus when it MOUNTS (the command-palette contract: the field is ready to type into
    /// the instant the dialog appears). Web sets the attribute AND focuses on mount — the attribute
    /// alone only fires on the initial document parse, never on a client-rendered dialog. Use once
    /// per surface; native fence: the host focus system.
    /// </summary>
    public bool Autofocus { get; }

    /// <summary>
    /// Selects all of the text whenever the entry takes the keyboard, by <see cref="Autofocus"/> or by Tab,
    /// so what is typed first replaces it: a rename field's, an address bar's. A press inside the entry still
    /// puts the caret where it pressed.
    /// </summary>
    public bool SelectOnFocus { get; }

    /// <summary>
    /// How many lines of text the field holds. <c>1</c> (the default) is the single-line entry;
    /// anything greater makes it a MULTI-LINE field of exactly that many lines tall — the message
    /// box of a contact form, a note, a description. The count is the field's HEIGHT, not a limit:
    /// content beyond it scrolls (web <c>textarea rows</c>). Native measures the same line count,
    /// so a form's geometry matches before the caret/IME stack lands.
    /// </summary>
    public int Lines { get; }

    /// <summary>
    /// Whether the entry draws its <see cref="Placeholder"/> itself. False draws none, and the entry still announces it
    /// as its placeholder: a field that draws its own, as a part a theme styles and a state hides (#3010). The
    /// <see cref="Text"/> that draws those words is marked <see cref="Text.ExcludeFromSemantics"/>, or a reader hears them
    /// twice.
    /// </summary>
    public bool DrawsPlaceholder { get; }

    /// <summary>
    /// The text can be read, selected and reached by the keyboard, and not changed, and a screen reader is told it is
    /// read-only (#3010). A disabled entry is out of reach; a read-only one is not.
    /// </summary>
    public bool ReadOnly { get; }

    /// <summary>The look the entry takes from <paramref name="around"/> where it names none of its own: the role, and the
    /// style cut for it, as a <see cref="Text"/>'s (<see cref="Text.Under"/>).</summary>
    [ServerOnly]
    public TextLook Under(ContentStyle? around) => new(
        Role ?? around?.Role ?? TypeRole.BodyL,
        Role is null ? around?.Type : null,
        Lines,
        TextAlignment.Start);

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
