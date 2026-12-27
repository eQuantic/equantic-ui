using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Toast/Snackbar (spec C3): a TRANSIENT, NON-MODAL notice anchored to the
/// bottom — an inverse-surface pill (TextPrimary fill / TextInverse label, the pair that flips
/// correctly in both modes), E3, Radius.Full, with an optional single action. DECLARATIVE presence
/// like the Dialog: the app shows it by building it and hides it by not building it — the
/// auto-dismiss TIMER is the app's (or the host clock's) concern, not the component's. The layer is
/// non-modal: everything behind stays clickable; only the pill (and its action) takes input.
/// v1 fences: enter/exit motion (state-transition system) and toast queueing (one at a time).
/// </summary>
public sealed class Toast : StatelessComponent
{
    public Toast(VisualNode content, Variant status = Variant.Info,
        VisualNode? action = null, Action? onAction = null, NoticeTheme? style = null)
    {
        Content = content;
        Status = status;
        Action = action;
        OnAction = onAction;
        Style = style;
    }

    /// <summary>
    /// What the toast says: its words, or a node of the developer's own (#1613), Flutter's
    /// <c>SnackBar.content</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is
    /// drawn in <see cref="TypeRole.BodyM"/> on up to two lines, in the pill's text colour.
    /// </summary>
    public VisualNode Content { get; init; }
    public Variant Status { get; init; }

    /// <summary>
    /// What the single action shows, a node of the developer's own or its words (#1613). A <c>string</c> converts to a
    /// node, and a <see cref="Text"/> that names nothing is drawn in <see cref="TypeRole.Label"/>, in the pill's text
    /// colour. The action is named by the words inside it, on both targets.
    /// </summary>
    public VisualNode? Action { get; init; }
    public Action? OnAction { get; init; }

    /// <summary>
    /// This toast's own style, member by member ahead of the theme's <see cref="IAppTheme.Notice"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public NoticeTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The toast's own style over the notices' slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either
        // names, or today's.
        var slot = NoticeTheme.Merge(theme.Notice, Style);
        var text = slot?.ToastText ?? theme.TextInverse;

        var row = new Row(gap: slot?.ToastGap ?? Space.S3) { Cross = CrossAlign.Center };
        // The status dot: the one splash of role color on the inverse pill.
        row.Add(new Box(new BoxStyle
        {
            Width = slot?.ToastDot ?? 8, Height = slot?.ToastDot ?? 8,
            Background = theme.Colors(Status).Base,
            CornerRadius = new CornerRadii(Radius.Full),
        }));
        // The content and the action each state the look they were always drawn in, on the box around them, for
        // whatever the developer handed (#1613): a string or a bare Text is drawn exactly as before, and a node that
        // names its own look keeps it.
        row.Add(new Box(new BoxStyle
        {
            Foreground = text,
            Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 2 },
        }, Content));
        if (Action is { } action)
        {
            // No Label: the action is named by the words of its content, as both targets name a control that states
            // none, so an action that is a component of the developer's own still names its button.
            row.Add(new Pressable(new Box(new BoxStyle
            {
                Padding = EdgeInsets.Symmetric(Space.S2, Space.S1),
                Foreground = text,
                Content = new ContentStyle { Role = TypeRole.Label },
            }, action), OnAction));
        }

        var pill = new Box(new BoxStyle
        {
            Background = slot?.ToastFill ?? theme.TextPrimary,
            CornerRadius = new CornerRadii(theme.Shape(slot?.ToastShape ?? ShapeScale.Full)),
            Elevation = slot?.ToastElevation ?? 3,
            Padding = slot?.ToastPadding ?? EdgeInsets.Symmetric(Space.S4, Space.S3),
            MaxWidth = slot?.ToastMaxWidth ?? 480,
        }, row);

        var anchor = new Column(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Main = MainAlign.End,
            Cross = CrossAlign.Center,
            Padding = slot?.ToastMargin ?? EdgeInsets.Symmetric(Space.S4, Space.S6),
        };
        // Spec C4: a POLITE live region — the toast tells the user what just happened and must not
        // cut off whatever a reader is saying. It wraps the PILL rather than the layer: the layer
        // fills the viewport, and a live region that size would hand a reader the whole screen as
        // the announcement. The Overlay below cannot carry this itself — both realizers strip every
        // semantic from a non-modal layer, which is exactly why this row stayed open.
        var announced = new LiveRegion(pill);

        // Enter motion (spec §06): the pill rises into place (SlideUp) — the toast entrance.
        anchor.Add(new Presence(announced, PresenceMotion.SlideUp));

        return new Overlay(anchor, modal: false);
    }
}
