using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Tooltip (wave 3b): a short hint on an INVERSE pill (TextPrimary fill /
/// TextInverse caption — the Toast pair, flipping correctly in both modes) that shows while the
/// pointer hovers the child. Pure mechanics on both targets: the Anchored hover reveal is CSS-only
/// on web (zero JS, never on touch) and rides the host's hover pipeline on Photon. Keep it to a few
/// words — tooltips are hints, not documentation. Keyboard FOCUS reveals it exactly like hover
/// (:has(:focus-visible), still zero JS), and the panel is a real <c>role="tooltip"</c> the anchor
/// points at with <c>aria-describedby</c> — a screen reader hears the hint after the control's
/// name whether or not anything is visually revealed.
/// Escape hides a revealed tooltip without moving pointer or focus (WCAG 1.4.13), and the next
/// hover or focus reveals it again — Esc is a "not now", never a "never again".
/// A hint that fits only on the other side of its control opens there (<see cref="PanelPlacement"/>, #2696).
/// v1 fences: show/hide delay, arrow caret.
/// </summary>
public sealed class Tooltip : StatelessComponent
{
    public Tooltip(VisualNode child, VisualNode message, MenuTheme? style = null,
        AnchorPlacement placement = AnchorPlacement.TopCenter)
    {
        Placement = placement;
        Child = child;
        Message = message;
        Style = style;
    }

    public VisualNode Child { get; init; }

    /// <summary>
    /// What the pill says: its words, or a node of the developer's own (#1613), Flutter's <c>Tooltip.message</c> and
    /// <c>richMessage</c> in one. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is
    /// drawn in <see cref="TypeRole.Caption"/> on one line, in the pill's text colour. A reader hears it after the
    /// anchor's own name.
    /// </summary>
    public VisualNode Message { get; init; }
    public AnchorPlacement Placement { get; }

    /// <summary>
    /// This tooltip's own style, member by member ahead of the theme's <see cref="IAppTheme.Menu"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public MenuTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // Its own style over the menus' slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either names, or
        // today's.
        var slot = MenuTheme.Merge(theme.Menu, Style);

        var pill = new Box(new BoxStyle
        {
            Background = slot?.TooltipFill ?? theme.TextPrimary,
            CornerRadius = new CornerRadii(theme.Shape(slot?.TooltipShape ?? ShapeScale.Small)),
            Padding = slot?.TooltipPadding ?? EdgeInsets.Symmetric(Space.S2, Space.S1),
            // The message's look is stated on the pill, for whatever the developer handed.
            Foreground = slot?.TooltipText ?? theme.TextInverse,
            Content = new ContentStyle { Role = TypeRole.Caption, MaxLines = 1 },
        }, Message);

        return new Anchored(Child, pill, placement: Placement, openOnHover: true, describesAnchor: true);
    }
}
