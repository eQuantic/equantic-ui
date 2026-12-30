namespace eQuantic.UI.Primitives;

/// <summary>
/// Text ENTRY (the B9/B10 primitive), of one line or of several (<see cref="Lines"/>): value + placeholder +
/// change/submit callbacks. Its focus is the node of the <see cref="Focus"/> around it, as any other control's is (#1900).
/// The web realizer lowers it to a real chrome-less <c>&lt;input&gt;</c> or <c>&lt;textarea&gt;</c> (the browser owns
/// caret/selection/IME), and Photon draws the text, the caret and the selection itself. The CONTAINER chrome (border,
/// states, label) belongs to the composing component.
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
        Action? onSubmit = null, TextEntryKind kind = TextEntryKind.Text, ITextInputFormatter? formatter = null,
        TypeRole? role = null, bool selectOnFocus = false, int lines = 1, bool drawsPlaceholder = true,
        bool readOnly = false, Autofill? autofill = null)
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
        Kind = kind;
        Formatter = formatter;
        Role = role;
        SelectOnFocus = selectOnFocus;
        Lines = lines;
        DrawsPlaceholder = drawsPlaceholder;
        ReadOnly = readOnly;
        Autofill = autofill ?? ImpliedBy(kind, obscure, lines);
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

    /// <summary>
    /// Called when the keyboard submits the field: Enter, or a phone's action key. In a field of several
    /// <see cref="Lines"/> Enter writes a line, and Ctrl+Enter (⌘Enter on a Mac) submits, writing none.
    /// </summary>
    public Action? OnSubmit { get; }

    public bool Disabled { get; }

    /// <summary>Password entry: glyphs render obscured (web <c>type=password</c>).</summary>
    public bool Obscure { get; }

    /// <summary>
    /// What the field takes: an e-mail address, a telephone number, a web address, a whole number or
    /// a number with a fraction, each with or without a sign, or prose (the default). A
    /// phone opens that kind's keyboard, the browser and the platform offer its <see cref="Autofill"/> unless the field
    /// names another, and a value is not spell-checked or autocorrected. Independent of <see cref="Obscure"/>: a PIN is a <see cref="TextEntryKind.Number"/>
    /// that hides what is typed. A multi-line field is prose whatever its kind.
    /// </summary>
    public TextEntryKind Kind { get; }

    /// <summary>
    /// What the browser or the platform offers to fill the field with: what the field was given, or what its
    /// <see cref="Kind"/> implies, and null when neither says. A field that hides what is typed and one of several
    /// lines are implied none, and either may still name one: a password, a street address (#1762).
    /// </summary>
    public Autofill? Autofill { get; }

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
    /// Selects all of the text whenever the entry takes the keyboard, by Tab or by the <see cref="FocusNode"/> it
    /// stands under, so what is typed first replaces it: a rename field's, an address bar's. A press inside the entry
    /// still puts the caret where it pressed.
    /// </summary>
    public bool SelectOnFocus { get; }

    /// <summary>
    /// How many lines of text the field holds. <c>1</c> (the default) is the single-line entry;
    /// anything greater makes it a MULTI-LINE field of exactly that many lines tall — the message
    /// box of a contact form, a note, a description. The count is the field's HEIGHT, not a limit:
    /// the text wraps to the field's width, and what goes past its lines scrolls (web <c>textarea rows</c>).
    /// Enter writes a line in it, and a paste keeps its breaks.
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

    /// <summary>The autofill a kind implies, the one place it is said: a saved address has no place in a field that hides
    /// what is typed, and one of several lines is prose.</summary>
    private static Autofill? ImpliedBy(TextEntryKind kind, bool obscure, int lines) => obscure || lines > 1 ? null : kind switch
    {
        TextEntryKind.Email => Primitives.Autofill.Email,
        TextEntryKind.Phone => Primitives.Autofill.Phone,
        TextEntryKind.Url => Primitives.Autofill.Url,
        _ => null,
    };

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
