using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Popover (wave 3): arbitrary anchored content on an E2 Surface card —
/// the generic sibling of <see cref="Menu"/> for rich panels (filters, pickers, share sheets).
/// Fully CONTROLLED: the caller owns <see cref="Open"/> (its trigger already toggles state);
/// outside taps fire <see cref="OnDismiss"/>. The panel carries Radius.Md, 1dp Border, S3 padding;
/// the caller composes everything inside from the ordinary vocabulary.
/// v1 fences: arrow/caret pointing at the anchor. NOT focus-trapped by design — a popover is a
/// non-modal surface (WAI-ARIA), so Tab walks out of it; the modal trap belongs to Dialog,
/// BottomSheet and Drawer (§10). Its own Escape-to-close joins the Anchored dismiss path.
/// </summary>
public sealed class Popover : StatelessComponent
{
    public Popover(VisualNode trigger, VisualNode content, bool open, Action? onDismiss = null, MenuTheme? style = null,
        AnchorPlacement placement = AnchorPlacement.BottomStart)
    {
        Placement = placement;
        Trigger = trigger;
        Content = content;
        Open = open;
        OnDismiss = onDismiss;
        Style = style;
    }

    public VisualNode Trigger { get; init; }
    public VisualNode Content { get; init; }
    public bool Open { get; init; }
    public Action? OnDismiss { get; init; }

    /// <summary>
    /// This popover's own style, member by member ahead of the theme's <see cref="IAppTheme.Menu"/> slot: a
    /// member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public MenuTheme? Style { get; init; }

    /// <summary>Where the panel stands against its trigger, under its start edge by default: the constructor's last
    /// parameter, as the factory's (#2140).</summary>
    public AnchorPlacement Placement { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // Its own style over the menus' slot (docs/ELEMENT-TREE-PLAN.md §3.10): each value either names, or
        // today's.
        var slot = MenuTheme.Merge(theme.Menu, Style);

        var panel = new Box(new BoxStyle
        {
            Background = theme.Surface,
            CornerRadius = new CornerRadii(theme.Shape(slot?.PanelShape ?? ShapeScale.Medium)),
            BorderWidth = slot?.PanelBorderWidth ?? 1,
            BorderColor = theme.Border,
            Elevation = slot?.PanelElevation ?? 2,
            Padding = slot?.PopoverPadding ?? EdgeInsets.All(Space.S3),
        }, Content);

        // ASKED TO DRAW IN THE FLOW: the panel is the popover; the ANCHORING to a trigger — and
        // the trigger itself — is how it is normally presented, not what it is (see InFlow).
        if (context.InFlow) return panel;

        return new Anchored(Trigger, panel, placement: Placement, open: Open, onDismiss: OnDismiss);
    }
}
