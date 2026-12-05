using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>One dialog action (spec C2): safe action = Ghost FIRST, committing = Primary/Destructive.</summary>
public sealed record DialogAction(string Label, Action? OnPressed = null, Variant Variant = Variant.Primary);

/// <summary>
/// The design system's Modal/Dialog (spec C2): an interrupting decision — centered card
/// min(480, screen − 48), Radius.Xl, E5 over the Scrim, Title + BodyM TextSecondary body (8dp gap),
/// right-aligned Medium action buttons (8dp gap, 20dp above). Max 2 actions — a third means an
/// ActionSheet or a screen. DECLARATIVE presence: the app shows it by building it
/// (`if (_confirming) … new Dialog(…)`) and resolves it through the action callbacks;
/// <c>Dismissible</c> (default FALSE — destructive confirms) arms the scrim tap with
/// <c>OnDismiss</c>. The layer is a modal dialog on web (§10): role (alertdialog when an
/// action is destructive), the TITLE as its accessible name, aria-modal, Tab trapped inside,
/// initial focus on the SAFE action (the Ghost — Enter on reflex cancels instead of committing),
/// focus restored to the invoker on every close path. v1 fences: enter/exit motion
/// (state-transition system); stacked modals are a spec violation — don't.
/// </summary>
public sealed class Dialog : StatelessComponent
{
    public Dialog(string title, string body, DialogAction[] actions,
        bool dismissible = false, Action? onDismiss = null, ModalTheme? style = null)
    {
        if (actions.Length is 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(actions),
                "A Dialog carries 1-2 actions — a third means an ActionSheet or a screen (spec C2).");
        Title = title;
        Body = body;
        Actions = actions;
        Dismissible = dismissible;
        OnDismiss = onDismiss;
        Style = style;
    }

    public string Title { get; init; }
    public string Body { get; init; }
    public DialogAction[] Actions { get; init; }

    /// <summary>Scrim tap/back dismiss. FALSE by default: a destructive confirm must be resolved
    /// by a button — the scrim swallows taps without reacting (spec C2).</summary>
    public bool Dismissible { get; init; }

    public Action? OnDismiss { get; init; }

    /// <summary>
    /// This dialog's own style, member by member ahead of the theme's <see cref="IAppTheme.Modal"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ModalTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // This surface's own style over the surfaces' slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either
        // names, or today's.
        var slot = ModalTheme.Merge(theme.Modal, Style);

        var content = new Column(gap: slot?.DialogTextGap ?? 8);
        content.Add(new Text(Title, TypeRole.Title));
        content.Add(new Text(Body, TypeRole.BodyM, theme.TextSecondary, maxLines: 6));

        var actions = new Row(gap: slot?.DialogActionGap ?? 8) { Main = MainAlign.End };
        // §10 initial focus: the SAFE action (the Ghost) takes it, so Enter pressed on reflex
        // cancels instead of committing. Exactly one gets the marker.
        var safe = Actions.FirstOrDefault(action => action.Variant == Variant.Ghost);
        foreach (var action in Actions)
        {
            actions.Add(new Button(action.Label, action.Variant, SizeVariant.Medium, action.OnPressed)
            {
                InitialFocus = ReferenceEquals(action, safe),
            });
        }

        var body = new Column(gap: slot?.DialogGap ?? 20) { Width = SizeValue.Fill };
        body.Add(content);
        body.Add(actions);

        // The scrim is a full-viewport Pressable UNDER the card: dismissible arms it with
        // OnDismiss; otherwise it stays disabled — swallowing taps without reacting, exactly the
        // native hit-dispatch contract ("disabled regions swallow") and a dead click on web.
        var scrim = new Pressable(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Scrim,
        }), Dismissible ? OnDismiss : null)
        {
            Disabled = !Dismissible,
            Label = SdkStrings.Dismiss,
        };

        // The card: one Box carries ALL the chrome (fill, radius, E5 shadow — the shadow follows
        // the same rrect) around the layout-only column. Gutters keep it at min(480, screen − 48).
        var elevated = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            MaxWidth = slot?.DialogMaxWidth ?? 480,
            Background = theme.Surface,
            CornerRadius = new CornerRadii(theme.Shape(slot?.DialogShape ?? ShapeScale.ExtraLarge)),
            Elevation = slot?.DialogElevation ?? 5,
            Padding = slot?.DialogPadding ?? EdgeInsets.All(Space.S5),
        }, body);
        // ASKED TO DRAW IN THE FLOW: the card is the dialog; the scrim, the viewport-sized centring,
        // the portal and the Escape binding are the LAYER that carries it. A page showing a dialog
        // wants the first and none of the second — see InFlow.
        if (context.InFlow) return elevated;

        var centering = new Column(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
            Padding = EdgeInsets.Symmetric(slot?.DialogGutter ?? Space.S6, 0),
        };
        centering.Add(elevated);

        var layers = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        layers.Add(scrim);
        layers.Add(centering);
        // Enter motion (spec §06): the whole layer fades in as one — scrim and card together.
        // Escape closes it, the way every dialog on every platform does. Declared as an ordinary
        // Shortcut rather than taught to each realizer: the node already exists on web and native,
        // and its "last registered wins" dispatch IS the stacking rule — a sheet opened over a
        // dialog takes the key, and closes first.
        // The layer says its NAME (the title) and, when an action is destructive, that it is an
        // ALERT — the assertive announcement a destructive confirm deserves.
        var layer = new Overlay(new Presence(layers))
        {
            Label = Title,
            Alert = Actions.Any(action => action.Variant == Variant.Destructive),
        };
        return Dismissible && OnDismiss is { } escape ? new Shortcut(layer, KeyChord.Escape, escape) : layer;
    }
}
