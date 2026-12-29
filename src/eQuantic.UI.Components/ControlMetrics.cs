using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What the control ladder states for a sized control, each resolved in the order of
/// <c>docs/ELEMENT-TREE-PLAN.md</c> §3.10, the first that answers winning: the control's family slot (a
/// Button's <see cref="ButtonTheme.Controls"/>, with the instance's own laid over it), then the theme's
/// <see cref="IAppTheme.Controls"/>, then the family's own default where it states one, then
/// <see cref="Sizing"/>. A value that varies by density is read at
/// <c>context.Density</c> at every step, so a slot never bypasses the compact layout the fallback gives.
/// <para>
/// The theme is the one <c>context.Theme</c> answers; a theme a
/// subtree declares joins with the positional theme (#1387).
/// </para>
/// </summary>
internal static class ControlMetrics
{
    /// <summary>The size a control takes when its call site states none: the family's, then the theme's, then the family's
    /// own default, then <paramref name="byDefault"/>, the component's (#2570).</summary>
    public static SizeVariant DefaultSize(ComponentContext context, SizeVariant byDefault, ControlsTheme? family = null,
        ControlsTheme? floor = null) =>
        family?.DefaultSize ?? context.Theme.Controls?.DefaultSize ?? floor?.DefaultSize ?? byDefault;

    /// <summary>What the Segmented family's two controls read alike: the theme's slot with the instance's style laid over it,
    /// the size drawn, its height, and its look (the label's type and the corners).</summary>
    public static (SegmentedTheme? Slot, SizeVariant Size, float Height, PartStyle Look) Segmented(ComponentContext context,
        SizeVariant? size, SegmentedTheme? style)
    {
        var family = context.Theme.Segmented;
        var slot = SegmentedTheme.Merge(family, style);
        var ladder = slot?.Controls;
        var drawn = size ?? DefaultSize(context, SizeVariant.Medium, ladder);
        return (slot, drawn, Height(context, drawn, ladder), Container(context, drawn, family?.Controls, style?.Controls));
    }

    public static float Height(ComponentContext context, SizeVariant size, ControlsTheme? family = null,
        ControlsTheme? floor = null) =>
        family?.Height?.Of(size, context.Density)
        ?? context.Theme.Controls?.Height?.Of(size, context.Density)
        ?? floor?.Height?.Of(size, context.Density)
        ?? Sizing.Height(size, context.Density);

    public static float PaddingX(ComponentContext context, SizeVariant size, ControlsTheme? family = null,
        ControlsTheme? floor = null) =>
        family?.PaddingX?.Of(size, context.Density)
        ?? context.Theme.Controls?.PaddingX?.Of(size, context.Density)
        ?? floor?.PaddingX?.Of(size, context.Density)
        ?? Sizing.PaddingX(size, context.Density);

    public static float Gap(ComponentContext context, SizeVariant size, ControlsTheme? family = null,
        ControlsTheme? floor = null) =>
        family?.Gap?.Of(size) ?? context.Theme.Controls?.Gap?.Of(size) ?? floor?.Gap?.Of(size) ?? Sizing.Gap(size);

    /// <summary>The width a control's outline is drawn at, or null where no layer states one, so the outline keeps the
    /// width its kind states.</summary>
    public static float? OutlineWidth(ComponentContext context, SizeVariant size, ControlsTheme? family = null,
        ControlsTheme? floor = null) =>
        family?.OutlineWidth?.Of(size) ?? context.Theme.Controls?.OutlineWidth?.Of(size) ?? floor?.OutlineWidth?.Of(size);

    /// <summary>
    /// The look of a control's container at <paramref name="size"/>: the theme's ladder, then the family's
    /// <paramref name="slot"/>, then the instance's <paramref name="own"/>, each laid over the one beneath, the size's look
    /// first and on a compact target the compact one over it.
    /// </summary>
    public static PartStyle Container(ComponentContext context, SizeVariant size, ControlsTheme? slot = null,
        ControlsTheme? own = null)
    {
        var look = Laid(context, size, context.Theme.Controls, null);
        look = Laid(context, size, slot, look);
        return Laid(context, size, own, look) ?? new PartStyle();
    }

    /// <summary>One layer of the ladder laid over <paramref name="under"/>: its look of the size, then on a compact target
    /// its compact one, then the layer's look of the control's <paramref name="kind"/>, where it has one, so a kind's member
    /// beats a size's of the same layer and a nearer layer beats both of a farther one. A layer that states no table is skipped, and the first one that states a look is that look itself,
    /// not a copy of it laid over an empty one: a button is built on every press of its screen.</summary>
    public static PartStyle? Laid(ComponentContext context, SizeVariant size, ControlsTheme? layer, PartStyle? under,
        PartStyle? kind = null)
    {
        var look = under;
        if (layer?.Container is { } table) look = PartStyle.Merge(look, table.Of(size));
        if (context.Density == Density.Compact && layer?.CompactContainer is { } compact)
            look = PartStyle.Merge(look, compact.Of(size));
        return kind is null ? look : PartStyle.Merge(look, kind);
    }

    /// <summary>The corners <paramref name="look"/> states, of its own or as a step of the theme's scale, or where it states
    /// none, the ladder's radius (<see cref="Sizing.Radius"/>).</summary>
    public static CornerRadii Corners(ComponentContext context, PartStyle look, SizeVariant size) =>
        look.CornerRadius
        ?? new CornerRadii(look.Shape is { } step ? context.Theme.Shape(step) : Sizing.Radius(size));

    /// <summary>The label's type <paramref name="look"/> states, whole, or its role's, or where it states neither, the
    /// theme's <see cref="TypeRole.Label"/> at the ladder's size (<see cref="Sizing.LabelSize"/>).</summary>
    public static TypeStyle LabelType(ComponentContext context, PartStyle look, SizeVariant size) =>
        look.Type
        ?? (look.Role is { } role
            ? context.Theme.Type(role)
            : context.Theme.Type(TypeRole.Label).WithSize(Sizing.LabelSize(size, context.Density)));

    /// <summary>The side of <paramref name="value"/> for <paramref name="density"/>, or null for none: a
    /// value a control varies by density alone (a checkbox's box, a switch's track).</summary>
    public static float? AtDensity(DensityPair? value, Density density) =>
        density == Density.Compact ? value?.Compact : value?.Comfortable;
}
