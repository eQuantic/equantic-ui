using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>One BottomNavigation destination (spec B4): an icon node, an optional selected icon (outline/filled
/// by convention) and a REQUIRED label; <see cref="BadgeCount"/> anchors a count Badge (B7) to the icon's
/// top-end corner. As Flutter's <c>NavigationDestination(icon:, selectedIcon:, label:)</c>, the icons are nodes
/// the app writes as <c>Icon(Icons.Mail)</c> (or a pack's glyph, or an avatar) and the label is the destination's
/// name. The bar draws the node inside the pill and hands it the selection's tint and the slot's icon size; a
/// node that names its own colour keeps it, which is what <paramref name="SelectedIcon"/> is for.</summary>
public sealed record NavItem(VisualNode Icon, string Label, VisualNode? SelectedIcon = null)
{
    public int BadgeCount { get; init; }
}

/// <summary>
/// The design system's BottomNavigation (spec B4), CONTROLLED: 3–5 destinations (2 → use Tabs;
/// 6+ → Drawer; out of range throws), equal-width columns where the WHOLE column is the target.
/// Item = icon in a 56×26 pill slot + 11/700 label — labels are ALWAYS visible (icon-only nav
/// fails review). Active: Primary-subtle pill + filled glyph + OnSubtle label; inactive: TextMuted
/// outline glyph. Badges anchor to the icon's top-end. v1 fences: the E2 top shadow joins the
/// engine shadow primitive; the bottom safe-area inset joins the host insets.
/// </summary>
public sealed class BottomNavigation : StatelessComponent
{
    public BottomNavigation(IReadOnlyList<NavItem> items, int selected, Action<int>? onSelect = null,
        NavigationTheme? style = null, Func<int, VisualNode>? destinationBuilder = null)
    {
        Items = items;
        Selected = selected;
        OnSelect = onSelect;
        Style = style;
        DestinationBuilder = destinationBuilder;
    }

    /// <summary>
    /// The 3-5 destinations of spec B4, checked HERE rather than inside Build: a contract enforced
    /// mid-render throws once per frame, far from the line that got it wrong, and the boundary that
    /// keeps one component's failure off the rest of the page would (correctly) contain it into a
    /// red panel instead of naming the mistake. Dialog and TextInput already validate this way.
    /// </summary>
    public IReadOnlyList<NavItem> Items
    {
        get;
        init => field = value.Count is < 3 or > 5
            ? throw new ArgumentException("BottomNavigation takes 3-5 destinations (spec B4): 2 → Tabs, 6+ → Drawer.", nameof(Items))
            : value;
    }
    public int Selected { get; init; }
    public Action<int>? OnSelect { get; init; }

    /// <summary>This component's own look, laid over the theme's <see cref="IAppTheme.Navigation"/> slot with
    /// <see cref="NavigationTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public NavigationTheme? Style { get; init; }

    /// <summary>
    /// Draws a destination's LABEL, by its index in <see cref="Items"/>, under the pill. The bar keeps the
    /// chrome (the pill with the destination's glyph, its badge and the selection) and hands the content the
    /// colour and the type the label is drawn in; the item's text stays the destination's accessible name.
    /// Null draws the text.
    /// </summary>
    public Func<int, VisualNode>? DestinationBuilder { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var primary = theme.Colors(Variant.Primary);
        // The instance's style over the theme's Navigation slot, then the component's own (§3.10).
        var slot = NavigationTheme.Merge(theme.Navigation, Style);
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var isActive = i == Selected;
            var index = i;

            var icon = isActive ? item.SelectedIcon ?? item.Icon : item.Icon;
            var tint = isActive ? primary.OnSubtle : slot?.InactiveColor ?? theme.TextMuted;

            var iconNode = item.BadgeCount > 0 ? Badge.Over(icon, item.BadgeCount) : icon;

            var pillContent = iconNode.Centered();
            var pill = new Box(new BoxStyle
            {
                // The selection's tint and the slot's icon size, handed down to the developer's node as
                // Flutter's IconTheme hands them to an Icon: one that names neither takes these, one that
                // names its own colour keeps it.
                Foreground = tint,
                Content = new ContentStyle { IconSize = slot?.BarIconSize ?? IconSize.Md },
                Width = slot?.BarPillWidth ?? 56,
                Height = slot?.BarPillHeight ?? 26,
                Background = isActive ? primary.Subtle : null,
                CornerRadius = new CornerRadii(slot?.PillRadius ?? theme.Shape(ShapeScale.Full)),
                // B4: "Press-down shows the pill at 40%". The press previews the selection's own pill,
                // never SurfaceSubtle, which B4 gives the hover, and stays on the pill, never on the
                // whole column. The selected destination's pill already shows, and a press never
                // trades it for another fill: that would read as the selection going away.
                Pressed = isActive ? null : new StyleDiff { Background = primary.Subtle.WithOpacity(slot?.PillPressOpacity ?? 0.4f) },
            }, pillContent);

            var column = new Column(gap: slot?.PillLabelGap ?? 2)
            {
                Height = SizeValue.Fill,
                Main = MainAlign.Center,
                Cross = CrossAlign.Center,
            };
            column.Add(pill);
            var type = new TypeStyle(slot?.BarLabelSize ?? 11, slot?.BarLabelLineHeight ?? 14,
                slot?.BarLabelWeight ?? FontWeight.Bold, slot?.BarLabelTracking ?? 0.1f, TypeScaling.Linear(1, 1.3f));
            // The developer's content, when they drew it, in the colour and the type the label takes;
            // the item's text otherwise.
            if (DestinationBuilder is { } builder)
                column.Add(new Box(new BoxStyle
                {
                    Foreground = tint,
                    Content = new ContentStyle { Role = TypeRole.Caption, Type = type, MaxLines = 1 },
                }, builder(index)));
            else
                column.Add(new Text(item.Label, TypeRole.Caption, tint, maxLines: 1) { StyleOverride = type });

            row.Add(new Flexible(new Pressable(column, OnSelect is null ? null : () => OnSelect(index))
            {
                Label = item.Label,
                // The pill and the tint say "you are here" to everyone who can see them. This says
                // it to everyone else: aria-current="page" on the web, the selected trait on both
                // mobiles.
                Role = PressableRole.Destination,
                Selected = isActive,
            }));
        }

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = slot?.BarHeight ?? 56,
            Background = slot?.Background ?? theme.Surface,
        }, row);
    }
}
