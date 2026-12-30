using System;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A <see cref="TextInput"/> bound to a form field — the seam between the model and the pixels.
/// <para>
/// It is deliberately thin, and thin is the design: everything about how a form BEHAVES lives in
/// <see cref="FormController"/>, where it can be tested without a screen, and everything about how
/// a field LOOKS already lives in TextInput. This node only knows which of the two owns what.
/// </para>
/// <para>
/// The three wires are the whole story. Typing calls <see cref="FormController.Set"/>, so
/// cross-field rules re-run. LEAVING calls <see cref="FormController.Touch"/>, which is the moment
/// a form is allowed to say what is wrong. And the error drawn is <see cref="FormField.VisibleError"/>,
/// never <c>Error</c> — the difference between the two is why a form does not shout at somebody
/// who has not typed yet.
/// </para>
/// </summary>
public sealed class FormInput : StatelessComponent
{
    public FormInput(FormController form, string name, VisualNode? title = null,
        string? placeholder = null, VisualNode? helper = null, VisualNode? leading = null,
        SizeVariant? size = null, TextEntryKind kind = TextEntryKind.Text,
        string? prefix = null, string? suffix = null, InputTheme? style = null, string? semanticLabel = null,
        FocusNode? focusNode = null, bool autofocus = false, ITextInputFormatter? formatter = null, int lines = 1,
        Autofill? autofill = null)
    {
        Form = form;
        Name = name;
        Title = title;
        SemanticLabel = semanticLabel;
        Placeholder = placeholder;
        Helper = helper;
        Leading = leading;
        Size = size;
        Kind = kind;
        Prefix = prefix;
        Suffix = suffix;
        Style = style;
        FocusNode = focusNode;
        Autofocus = autofocus;
        Formatter = formatter;
        Lines = lines;
        Autofill = autofill;
    }

    public FormController Form { get; init; }

    /// <summary>Which field of the form this draws. A name rather than the field itself, because a
    /// form rebuilds and the name is the part that does not change.</summary>
    public string Name { get; init; }

    /// <summary>What is drawn above the field, naming it through its part: <see cref="TextInput.Title"/>.</summary>
    public VisualNode? Title { get; init; }

    /// <summary>The field's name when it is not the title's words, never drawn: <see cref="TextInput.SemanticLabel"/>.</summary>
    public string? SemanticLabel { get; init; }
    public string? Placeholder { get; init; }

    /// <summary>The hint under the field while nothing is wrong. The error replaces it when there
    /// is one, and the line is always reserved, so a swap never shifts the form.</summary>
    public VisualNode? Helper { get; init; }

    /// <summary>What leads the field's row, handed to <see cref="TextInput.Leading"/>: <c>Icon(Icons.Mail)</c>, or a
    /// node of the developer's own (#2091).</summary>
    public VisualNode? Leading { get; }
    /// <summary>The field's size, or null for the theme's, as <see cref="TextInput.Size"/>.</summary>
    public SizeVariant? Size { get; init; }

    /// <summary>What the field takes, as <see cref="TextInput.Kind"/>: a form's e-mail or phone field
    /// opens that keyboard.</summary>
    public TextEntryKind Kind { get; init; }

    /// <summary>What is offered to fill the field with, when it is not what the kind implies:
    /// <see cref="TextInput.Autofill"/>.</summary>
    public Autofill? Autofill { get; }

    /// <summary>Drawn before the field's text and announced with its name, as <see cref="TextInput.Prefix"/>.</summary>
    public string? Prefix { get; init; }

    /// <summary>Drawn after the field's text and announced with its name, as <see cref="TextInput.Suffix"/>.</summary>
    public string? Suffix { get; init; }

    /// <summary>The field's own look, handed to the <see cref="TextInput"/> it draws.</summary>
    public InputTheme? Style { get; init; }

    /// <summary>The rule every edit passes through, handed to the <see cref="TextInput"/> it draws: <see cref="TextInput.Formatter"/>.</summary>
    public ITextInputFormatter? Formatter { get; }

    public bool Obscure { get; init; }

    /// <summary>The node that holds the field's focus, or null for one kept at the field's place:
    /// <see cref="TextInput.FocusNode"/>.</summary>
    public FocusNode? FocusNode { get; }

    /// <summary>Whether the field takes the keyboard when it first appears: <see cref="TextInput.Autofocus"/>.</summary>
    public bool Autofocus { get; }

    /// <summary>How many lines of text the field shows, a message's or a note's: <see cref="TextInput.Lines"/>.</summary>
    public int Lines { get; }
    public bool Disabled { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var field = Form.Field(Name);
        // A name nobody declared draws nothing rather than taking the page down. The form is
        // usually built a few lines above this call, and a typo there is a rename away from being
        // correct — a blank field is a visible, survivable answer.
        if (field is null) return new Box();

        var disabled = Disabled || Form.Submitting;
        var input = new TextInput(field.Value, value => Form.Set(Name, value), Title,
            Placeholder, Helper, field.VisibleError, Leading, Size, kind: Kind, prefix: Prefix, suffix: Suffix,
            style: Style, semanticLabel: SemanticLabel,
            disabled: disabled,
            autofocus: Autofocus,
            obscure: Obscure,
            focusNode: FocusNode,
            formatter: Formatter,
            lines: Lines,
            autofill: Autofill);
        // Leaving the field is what reveals its error. Arriving is not: a form that turned red
        // as your caret entered the box would be shouting before you had a chance to type.
        return new Focus(input,
            onFocusChange: focused =>
            {
                if (!focused) Form.Touch(Name);
            });
    }
}

/// <summary>
/// The button that submits a form. It reads the controller for everything it needs, so no page has
/// to remember the three rules it would otherwise re-implement: it spins while a submit is in
/// flight, it refuses to be pressed twice, and it stays PRESSABLE while the form is invalid.
/// <para>
/// That last one is a choice worth defending. A disabled submit button is the most common way to
/// make a form feel broken: the user cannot tell WHY it is disabled, and the field that is wrong is
/// usually one they never visited. Pressing it is what reveals the answer — the controller touches
/// every field, and the form finally says what it wants.
/// </para>
/// </summary>
public sealed class FormSubmit : StatelessComponent
{
    public FormSubmit(FormController form, VisualNode child, Func<Task> onSubmit,
        Variant variant = Variant.Primary, SizeVariant? size = null, ButtonTheme? style = null)
    {
        Form = form;
        Child = child;
        OnSubmit = onSubmit;
        Variant = variant;
        Size = size;
        Style = style;
    }

    public FormController Form { get; init; }

    /// <summary>What the submit button shows, handed to the <see cref="Button"/> it draws (#1607).</summary>
    public VisualNode Child { get; init; }
    public Func<Task> OnSubmit { get; init; }
    public Variant Variant { get; init; }
    /// <summary>The button's size, or null for the theme's, as <see cref="Button.Size"/>.</summary>
    public SizeVariant? Size { get; init; }

    /// <summary>Fills the row it sits in — what a dialog's confirm button does.</summary>
    public bool Wide { get; init; }

    /// <summary>
    /// The submit button's own style, which the <see cref="Button"/> it builds lays over the theme's
    /// <see cref="IAppTheme.Button"/> slot.
    /// </summary>
    public ButtonTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context) =>
        new Button(Child, Variant, Size, style: Style, loading: Form.Submitting, expand: Wide)
        {
            OnPressed = () => _ = Form.SubmitAsync(OnSubmit),
        };
}
