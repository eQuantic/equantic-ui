using System;
using System.Linq;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// One dialog action (spec C2): safe action = Ghost FIRST, committing = Primary/Destructive. Its
/// <paramref name="Child"/> is what the action's button shows, the words or a node of the developer's own (#1613): a
/// <c>string</c> converts to a node, and the button names itself by the words inside it.
/// </summary>
public sealed record DialogAction(VisualNode Child, Action? OnPressed = null, Variant Variant = Variant.Primary);

/// <summary>
/// The design system's Modal/Dialog (spec C2): an interrupting decision — centered card
/// min(480, screen − 48), Radius.Xl, E5 over the Scrim, Title + BodyM TextSecondary body (8dp gap),
/// right-aligned Medium action buttons (8dp gap, 20dp above). Max 2 actions — a third means an
/// ActionSheet or a screen. DECLARATIVE presence: the app shows it by building it
/// (`if (_confirming) … new Dialog(…)`) and resolves it through the action callbacks;
/// <c>Dismissible</c> (default FALSE — destructive confirms) arms the scrim tap with
/// <c>OnDismiss</c>. The layer is a modal dialog on web (§10): role (alertdialog when an
/// action is destructive), the TITLE as its accessible name (the words of the node the developer handed, through
/// a <see cref="LabelPart"/> that names only the dialog), aria-modal, Tab trapped inside,
/// initial focus on the SAFE action (the Ghost — Enter on reflex cancels instead of committing),
/// focus restored to the invoker on every close path. v1 fences: enter/exit motion
/// (state-transition system); stacked modals are a spec violation — don't.
/// </summary>
public sealed class Dialog : StatelessComponent
{
    public Dialog(VisualNode title, VisualNode content, DialogAction[] actions,
        bool dismissible = false, Action? onDismiss = null, ModalTheme? style = null)
    {
        if (actions.Length is 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(actions),
                "A Dialog carries 1-2 actions — a third means an ActionSheet or a screen (spec C2).");
        Title = title;
        Content = content;
        Actions = actions;
        Dismissible = dismissible;
        OnDismiss = onDismiss;
        Style = style;
    }

    /// <summary>
    /// What names the dialog: its words, or a node of the developer's own (#1613), Flutter's
    /// <c>AlertDialog.title</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is
    /// drawn in <see cref="TypeRole.Title"/>. Where the dialog is a layer the title is a <see cref="LabelPart"/> that
    /// names only the dialog, so a title that is a component still names it and a field in the content never takes it.
    /// </summary>
    public VisualNode Title { get; init; }

    /// <summary>
    /// What the dialog says: its words, or a node of the developer's own (#1613), Flutter's
    /// <c>AlertDialog.content</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is
    /// drawn in <see cref="TypeRole.BodyM"/> on up to six lines, in the secondary colour.
    /// </summary>
    public VisualNode Content { get; init; }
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

        // The title and the content each state the look they were always drawn in, on the box around them, for
        // whatever the developer handed (#1613): a string or a bare Text is drawn exactly as before. In a layer the
        // title is also a part naming ONLY the dialog (Flutter's namesRoute): the content's own fields, labelled or
        // not, one or two, never take it. In the flow there is no layer to name, and a part there would reach whatever
        // nameable stands around the card in the page, so the title is drawn where it stands, as the text it was.
        VisualNode title = new Box(new BoxStyle { Content = new ContentStyle { Role = TypeRole.Title } }, Title);
        if (!context.InFlow) title = new LabelPart(title, namesContainer: true);
        var texts = new Column(gap: slot?.DialogTextGap ?? 8);
        texts.Add(title);
        texts.Add(new Box(new BoxStyle
        {
            Foreground = theme.TextSecondary,
            Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 6 },
        }, Content));

        var actions = new Row(gap: slot?.DialogActionGap ?? 8) { Main = MainAlign.End };
        // §10 initial focus: the dialog starts on its SAFE action (the Ghost), so Enter pressed on reflex
        // cancels instead of committing. Exactly one asks for it, of the layer's scope (#1899). In the flow there is
        // no layer, and the ask would take the page's own focus.
        var safe = context.InFlow ? null : Actions.FirstOrDefault(action => action.Variant == Variant.Ghost);
        foreach (var action in Actions)
        {
            var button = new Button(action.Child, action.Variant, SizeVariant.Medium, action.OnPressed);
            actions.Add(ReferenceEquals(action, safe) ? new Focus(button, autofocus: true) : button);
        }

        var body = new Column(gap: slot?.DialogGap ?? 20) { Width = SizeValue.Fill };
        body.Add(texts);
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
        // The layer is NAMED by the title's part above and, when an action is destructive, says that it is an
        // ALERT — the assertive announcement a destructive confirm deserves.
        var layer = new Overlay(new Presence(layers),
            alert: Actions.Any(action => action.Variant == Variant.Destructive));
        return Dismissible && OnDismiss is { } escape ? new Shortcut(layer, KeyChord.Escape, escape) : layer;
    }
}
