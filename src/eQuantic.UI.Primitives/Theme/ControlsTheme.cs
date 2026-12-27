namespace eQuantic.UI.Primitives;

/// <summary>
/// The theme's control ladder, the slot every sized control reads (<c>docs/ELEMENT-TREE-PLAN.md</c>
/// §3.10): what a control of each size measures and looks like, which no theme reached before, so a theme that changes
/// how tall a control is changes every control of that size at once. Every member OPTIONAL: one left
/// null, or a rung of it, is the next step of the slot order's, and the last is <see cref="Sizing"/>.
/// <para>
/// A size states NUMBERS by size and density (<see cref="Height"/>, <see cref="PaddingX"/>), numbers by size alone
/// (<see cref="Gap"/>, <see cref="OutlineWidth"/>) and its LOOK as a part look (<see cref="Container"/>): the label's type
/// whole, the icon's size, the shape and what a press changes of it (#2570).
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>ThemeData</c>'s component themes and its
/// <c>VisualDensity</c>: a control's size is the theme's to say, and the density shifts it. Here a
/// value that varies by density holds both sides, picked at <c>context.Density</c>.
/// </para>
/// </summary>
public sealed record ControlsTheme
{
    /// <summary>The size a control takes when its call site states none. Null is the next step of the slot order's, and
    /// the last is the component's own.</summary>
    public SizeVariant? DefaultSize { get; init; }

    /// <summary>A control's height per size and density (<see cref="Sizing.Height"/>).</summary>
    public DensityLadder? Height { get; init; }

    /// <summary>The horizontal padding inside a control (<see cref="Sizing.PaddingX"/>).</summary>
    public DensityLadder? PaddingX { get; init; }

    /// <summary>The gap between a control's icon and its label (<see cref="Sizing.Gap"/>).</summary>
    public SizeLadder? Gap { get; init; }

    /// <summary>
    /// The width the outline of a control's kind is drawn at, per size: at rest and in each state and condition whose look
    /// states a border (<see cref="PartStyle.WithOutlineWidth"/>). A rung left null keeps the width the kind states, and a
    /// kind that states no border has none at any size.
    /// </summary>
    public SizeLadder? OutlineWidth { get; init; }

    /// <summary>The look of a control's container at each size: the label's type, the icon's size, the shape and what a
    /// state changes of it.</summary>
    public SizeStyles? Container { get; init; }

    /// <summary>What a compact target lays over <see cref="Container"/>: only what a pointer changes.</summary>
    public SizeStyles? CompactContainer { get; init; }

    /// <summary>What a control that toggles lays over its look while it is on, at each size: Material's selected shapes of
    /// an icon button (#2997).</summary>
    public SizeStyles? Selected { get; init; }

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static ControlsTheme? Merge(ControlsTheme? under, ControlsTheme? over) =>
        under is null ? over : over is null ? under : new ControlsTheme
        {
            DefaultSize = over.DefaultSize ?? under.DefaultSize,
            Height = DensityLadder.Merge(under.Height, over.Height),
            PaddingX = DensityLadder.Merge(under.PaddingX, over.PaddingX),
            Gap = SizeLadder.Merge(under.Gap, over.Gap),
            OutlineWidth = SizeLadder.Merge(under.OutlineWidth, over.OutlineWidth),
            Container = SizeStyles.Merge(under.Container, over.Container),
            CompactContainer = SizeStyles.Merge(under.CompactContainer, over.CompactContainer),
            Selected = SizeStyles.Merge(under.Selected, over.Selected),
        };
}
