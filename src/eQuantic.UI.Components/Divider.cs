using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>Divider inset (spec A7): full-bleed, leading (lists — 16, or further in when the row
/// above has a leading slot), middle 16 (card interiors).</summary>
public enum DividerInset : byte
{
    None = 0,
    Leading = 1,
    Middle = 2,
}

public enum DividerAxis : byte
{
    Horizontal = 0,
    Vertical = 1,
}

/// <summary>
/// The design system's Divider (spec A7): a 1dp hairline in the Border token that consumes exactly
/// its thickness — vertical rhythm comes from the parent's gap, never from Divider spacing props
/// (it has none). Insets realize as padding on the wrapper so the LINE is inset, not the slot.
/// </summary>
public sealed class Divider : StatelessComponent
{
    public Divider(DividerInset inset = DividerInset.None, DividerAxis axis = DividerAxis.Horizontal,
        ListTheme? style = null, Space? leadingInset = null)
    {
        Inset = inset;
        Axis = axis;
        Style = style;
        LeadingInset = leadingInset;
    }

    public DividerInset Inset { get; }
    public DividerAxis Axis { get; }

    /// <summary>
    /// How far in the LINE starts, for <see cref="DividerInset.Leading"/>. Null is the plain 16.
    /// <para>
    /// A list whose rows carry a leading slot needs the hairline to begin where the TEXT does —
    /// 16 + leading + gap, the handoff's B2 rule — or it cuts across the icons and reads as a
    /// mistake. <see cref="List"/> passes the row's own figure; nothing else needs to.
    /// </para>
    /// </summary>
    public Space? LeadingInset { get; }

    /// <summary>
    /// This divider's own style, member by member ahead of the theme's <see cref="IAppTheme.List"/> slot: a member
    /// left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ListTheme? Style { get; }

    public override VisualNode Build(ComponentContext context)
    {
        // The divider's own style over the theme's List slot (§3.10).
        var slot = ListTheme.Merge(context.Theme.List, Style);
        var thickness = slot?.DividerThickness ?? 1;
        var line = new Box(new BoxStyle
        {
            Width = Axis == DividerAxis.Vertical ? SizeValue.Fixed(thickness) : SizeValue.Fill,
            Height = Axis == DividerAxis.Vertical ? SizeValue.Fill : SizeValue.Fixed(thickness),
            Background = slot?.DividerColor ?? context.Theme.Border,
        });

        if (Inset == DividerInset.None) return line;

        var inset = slot?.DividerInset ?? Space.S4;
        var padding = Inset == DividerInset.Leading
            ? new EdgeInsets(LeadingInset ?? inset, 0, 0, 0)
            : EdgeInsets.Symmetric(inset, 0);
        return new Box(new BoxStyle { Width = SizeValue.Fill, Padding = padding }, line);
    }
}
