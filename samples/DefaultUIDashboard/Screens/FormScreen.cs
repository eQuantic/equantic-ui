using System.ComponentModel.DataAnnotations;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The model the form comes from. Its annotations are read at BUILD time and emitted as calls to
/// the same <c>Rules</c> a hand-written form uses — so `SignUpForm.Create()` below is not a
/// different kind of form, it is the same object with its rules already on.
/// </summary>
[FormModel]
public sealed class SignUp
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password))] public string Confirm { get; set; } = "";
}

/// <summary>
/// What the server is asked to register. Its annotations are checked by the server before
/// <see cref="FormScreen.Register"/> runs, and a refusal comes back onto the form's field of the same
/// name with no line of the page's: <see cref="NotRegisteredAttribute"/> is the rule only the server
/// can answer.
/// </summary>
public sealed class Registration
{
    [Required, EmailAddress, NotRegistered] public string Email { get; set; } = "";
}

/// <summary>Whether an address has no account yet: a question for the server's data, which no rule in
/// the browser could answer. The demo's one registered address stands in for a database.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NotRegisteredAttribute() : ValidationAttribute("That address is already registered.")
{
    public override bool IsValid(object? value) =>
        value is not string address || address.Trim().ToLowerInvariant() != "ana@equantic.tech";
}

/// <summary>
/// A form, end to end: the model from <c>Primitives</c>, the fields bound to it, and a submit that
/// goes to the server and comes back with a verdict this page could not have known.
///
/// The page holds a <see cref="FormController"/> and subscribes ONCE — every value, flag and error
/// arrives through that one event, so nothing here tracks state a second time. What is worth
/// watching in the browser is the timing: type a broken email and nothing turns red, leave the
/// field and it does, fix it and the red goes on the keystroke that fixes it.
/// </summary>
[Page("/form", Title = "Form — eQuantic Console")]
public sealed class FormScreen : StatefulComponent
{
    // Generated from SignUp's annotations. What follows in the constructor is the part the
    // model does not describe — a form ADOPTS the bridge and can still outgrow it.
    private readonly FormController _form = SignUpForm.Create();
    private string? _created;
    private IAnalytics? _analytics;

    /// <summary>Page state, not form state — and the condition the phone field reads. Which is the
    /// point: a condition is ordinary C# that happens to be true or false right now.</summary>
    private bool _callMe;

    /// <summary>Two typed values that are page state, not form fields: an amount kept in cents, as money
    /// is kept, and a count with its unit. Neither is ever a free text box.</summary>
    private long? _budget = 25000;
    private int? _seats = 5;

    public FormScreen()
    {
        // Conditional: the phone is not a field with a passing rule while nobody asked to be
        // called, it is a field that is NOT BEING ASKED — no error, no vote on whether the form
        // is valid, and the page does not draw it. No annotation can say that, so it is written
        // here, on the form the generator built.
        _form.Add("Phone", relevantWhen: () => _callMe,
            rules: [Rules.Required("We need a number to call you on."), Rules.MinLength(9)]);
        _form.Changed += () => SetState(() => { });
    }

    /// <summary>
    /// The only validation that counts. The client's rules are a courtesy: the server checks the
    /// registration's annotations before this runs, where the data lives, and its verdict comes back
    /// onto the field it belongs to. Nothing here validates anything.
    /// </summary>
    [ServerAction]
    public async Task Register(Registration registration)
    {
        await Task.Delay(400);   // the round trip a real registration would take
    }

    public override VisualNode Build(ComponentContext context)
    {
        // Resolved here and held for the handlers — the pattern every capability consumer uses:
        // the page asks by interface, and never learns that on this app the listener happens to
        // be a GTM container the server installed.
        _analytics = context.GetService<IAnalytics>();
        var theme = context.Theme;
        var column = new Column(gap: Space.S4) { Width = SizeValue.Fill, Cross = CrossAlign.Start };

        // `Assets/mark.svg`, read at BUILD time into `Vectors.Mark` — the same drawing data the
        // browser gets as inline <svg> and a native window gets as GPU pixels. The tint answers
        // ONLY the two shapes the file left as currentColor, and it is a fixed light ink rather
        // than a theme token on purpose: the plate under them is part of the artwork and is dark
        // in both modes, so a token that flips would make the wordmark vanish in one of them.
        column.Add(new Drawing(Vectors.Mark, 240,
            tint: new ColorToken(Color.FromRgb(224, 231, 255)), label: "eQuantic"));
        column.Add(new Text("Create your account", TypeRole.Heading, theme.TextPrimary));
        column.Add(new Text(
            "Type a broken address and nothing turns red. Leave the field and it does. "
            + "Try ana@equantic.tech to see the server disagree with a valid-looking form.",
            TypeRole.BodyM, theme.TextSecondary, maxLines: 3));

        var card = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        // The kind opens the e-mail keyboard on a phone and offers the browser's autofill for it.
        card.Add(new FormInput(_form, "Email", "Email", placeholder: "you@example.com",
            helper: "We never share it.", kind: TextEntryKind.Email));
        // A password being chosen: the browser offers a strong one, and saves what is sent.
        card.Add(new FormInput(_form, "Password", "Password", helper: "At least 8 characters",
            autofill: Autofill.NewPassword) { Obscure = true });
        card.Add(new FormInput(_form, "Confirm", "Confirm password", autofill: Autofill.NewPassword) { Obscure = true });

        // Money in cents, written and read in the page's culture, with the decimal keypad on a phone; and
        // a whole number with its unit. Type 12,5 on a page in English: a phone's keypad may show the comma.
        card.Add(new MoneyInput(_budget, value => SetState(() => _budget = value), "Monthly budget", Currency.Euro,
            min: 0, helper: "What you plan to spend each month"));
        card.Add(new NumberInput(_seats, value => SetState(() => _seats = value), "Team size", "people",
            min: 1, max: 500));

        // The conditional half. The checkbox is page state, so the form is TOLD it changed —
        // the one case a value moving inside the form does not cover.
        card.Add(new Checkbox(_callMe, () => SetState(() =>
        {
            _callMe = !_callMe;
            _form.Revalidate();
        }), "Call me instead of emailing"));

        if (_form.Field("Phone") is { Relevant: true })
            card.Add(new FormInput(_form, "Phone", "Phone", placeholder: "+351 912 345 678", kind: TextEntryKind.Phone));

        if (_form.SubmitError is { } failure)
            card.Add(new Banner(Variant.Destructive, failure));

        if (_created is { } created)
            card.Add(new Banner(Variant.Success, $"Welcome, {created}."));

        var actions = new Row(gap: Space.S2) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        actions.Add(new FormSubmit(_form, "Create account", Submit));
        // The tooltip is a11y-complete now: keyboard focus reveals it exactly like hover, and
        // the pill is a real role=tooltip the button points at with aria-describedby — a screen
        // reader hears the hint after the button's name without anything being revealed at all.
        actions.Add(new Tooltip(
            new Button("Reset", Variant.Ghost) { OnPressed = () => _form.Reset() },
            "Back to the values the form opened with"));
        card.Add(actions);

        column.Add(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(420),
            Padding = EdgeInsets.All(Space.S4),
            Background = theme.Surface,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Large)),
            BorderWidth = 1,
            BorderColor = theme.Border,
        }, card));

        return new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(Space.S5) }, column);
    }

    /// <summary>
    /// The submit itself, which is ordinary C#: await the server action. The controller has already
    /// refused an invalid form, and a refusal of the server's lands on the field it names, so neither
    /// concern appears here.
    /// </summary>
    private async Task Submit()
    {
        var email = _form.Field("Email")!.Value;
        await Register(new Registration { Email = email });

        _created = email;
        _form.Accept();
        _analytics?.Track("sign_up");
    }
}
