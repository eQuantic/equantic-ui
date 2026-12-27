namespace eQuantic.UI.Primitives;

/// <summary>
/// What an interaction state, or the disabled condition, lays over a part's look (#2568): its fill, its ink, its border,
/// its elevation, its opacity, its shadows, its corners and its size, every member optional, each colour a
/// <see cref="ThemeColor"/> so a state names the roles a recipe names. <see cref="StyleDiff"/>'s mirror for a part, held to it by <c>PartStyleMirrorTests</c>; it is not a
/// <see cref="StyleDiff"/> because a state's colours name roles, as the look at rest does (Photon's hover is the variant's
/// <see cref="ColorRole.Hover"/>, a quiet button's is <see cref="ColorRole.SurfaceSubtle"/>, Material's is a layer of the
/// label's colour), and a <c>StyleDiff</c> holds tokens.
/// </summary>
public sealed record PartDiff
{
    /// <summary>The fill while the state is active. Null keeps the look's.</summary>
    public ThemeBrush? Background { get; init; }

    /// <summary>The ink of the text and icons inside that name none while the state is active. Null keeps the look's.</summary>
    public ThemeColor? Foreground { get; init; }

    /// <summary>The border while the state is active, replacing the look's own whole (<see cref="StyleDiff.Border"/>).
    /// Null keeps the look's.</summary>
    public ThemeBorder? Border { get; init; }

    /// <summary>The elevation while the state is active. Null keeps the look's.</summary>
    public int? Elevation { get; init; }

    /// <summary>The opacity while the state is active. Null keeps the look's.</summary>
    public float? Opacity { get; init; }

    /// <summary>The shadows while the state is active, replacing the look's own whole. Null keeps the look's.</summary>
    public IReadOnlyList<ThemeShadow>? Shadows { get; init; }

    /// <summary>The corners while the state is active, of its own. Wins over <see cref="Shape"/>. Null keeps the look's.
    /// </summary>
    public CornerRadii? CornerRadius { get; init; }

    /// <summary>The corners while the state is active, as a step of the theme's shape scale, read with
    /// <see cref="IAppTheme.Shape"/>. Null keeps the look's.</summary>
    public ShapeScale? Shape { get; init; }

    /// <summary>The width of the part's box while the state is active, about its centre (<see cref="StyleDiff.Width"/>).
    /// Null keeps the look's.</summary>
    public float? Width { get; init; }

    /// <summary>The height of the part's box while the state is active, as <see cref="Width"/> is its width. Null keeps
    /// the look's.</summary>
    public float? Height { get; init; }

    /// <summary>The role of the type the part hands down while the state is active (<see cref="StyleDiff.Type"/>), read
    /// from the theme. Null keeps the look's.</summary>
    public TypeRole? Role { get; init; }

    /// <summary>The type the part hands down while the state is active, over <see cref="Role"/>'s. Null keeps the look's.
    /// </summary>
    public TypeStyle? Type { get; init; }

    /// <summary>How a change glides into the state, laid over the look's by channel (<see cref="StyleDiff.Transition"/>,
    /// #3012). Null keeps the look's.</summary>
    public TransitionSpec? Transition { get; init; }

    /// <summary>
    /// The corners of two layers merged, here and in <see cref="PartStyle.Merge"/>: corners win over a step of the shape
    /// scale within one layer, so a nearer layer that names a step and no corners drops the corners beneath it, which the
    /// farther layer would otherwise draw the shape with.
    /// </summary>
    internal static CornerRadii? NearerCorners(CornerRadii? under, CornerRadii? over, ShapeScale? step) =>
        over ?? (step is null ? under : null);

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/> names wins,
    /// what it leaves null is <paramref name="under"/>'s. A <see cref="Shape"/> named without a
    /// <see cref="CornerRadius"/> drops the corners under it, which would otherwise win over the step. Null when both are.
    /// </summary>
    public static PartDiff? Merge(PartDiff? under, PartDiff? over) =>
        under is null ? over : over is null ? under : new PartDiff
        {
            Background = over.Background ?? under.Background,
            Foreground = over.Foreground ?? under.Foreground,
            Border = over.Border ?? under.Border,
            Elevation = over.Elevation ?? under.Elevation,
            Opacity = over.Opacity ?? under.Opacity,
            Shadows = over.Shadows ?? under.Shadows,
            CornerRadius = NearerCorners(under.CornerRadius, over.CornerRadius, over.Shape),
            Shape = over.Shape ?? under.Shape,
            Width = over.Width ?? under.Width,
            Height = over.Height ?? under.Height,
            Role = over.Role ?? under.Role,
            // A style rides the role it was written for, as PartStyle.Merge has it.
            Type = over.Type ?? (over.Role is null ? under.Type : null),
            Transition = TransitionSpec.Merge(under.Transition, over.Transition),
        };

    /// <summary>
    /// The diff the realizers draw: each colour read from <paramref name="theme"/> for <paramref name="variant"/>
    /// (<see cref="ThemeColor.Resolve"/>), the shape's step read from the theme's scale where the diff states no corners of
    /// its own, every other member as it is. A fill or an ink that resolves to nothing keeps the look's, as a member
    /// left null does. A border replaces the look's whole, so one whose colour is nothing takes the outline away.
    /// </summary>
    public StyleDiff Resolve(IAppTheme theme, Variant variant = Variant.Primary) => new()
    {
        Background = Background?.Resolve(theme, variant),
        Foreground = Foreground?.Resolve(theme, variant),
        Border = Border?.Resolve(theme, variant),
        Elevation = Elevation,
        Opacity = Opacity,
        Shadows = ThemeShadow.Resolve(Shadows, theme, variant),
        CornerRadius = CornerRadius ?? (Shape is { } step ? new CornerRadii(theme.Shape(step)) : (CornerRadii?)null),
        Width = Width,
        Height = Height,
        Type = Type ?? (Role is { } role ? theme.Type(role) : null),
        Transition = Transition,
    };
}
