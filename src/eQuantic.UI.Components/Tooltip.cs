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
/// v1 fences: show/hide delay, arrow caret.
/// </summary>
public sealed class Tooltip : StatelessComponent
{
    public Tooltip(VisualNode child, string text, MenuTheme? style = null)
    {
        Child = child;
        Text = text;
        Style = style;
    }

    public VisualNode Child { get; init; }
    public string Text { get; init; }
    public AnchorPlacement Placement { get; init; } = AnchorPlacement.TopCenter;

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
        }, new Text(Text, TypeRole.Caption, slot?.TooltipText ?? theme.TextInverse, maxLines: 1));

        return new Anchored(Child, pill)
        {
            Placement = Placement,
            OpenOnHover = true,
            DescribesAnchor = true,
        };
    }
}
