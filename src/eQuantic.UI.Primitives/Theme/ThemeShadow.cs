namespace eQuantic.UI.Primitives;

/// <summary>
/// A shadow a part of a component states (#2482): <see cref="ShadowSpec"/> with its colour as a <see cref="ThemeColor"/>,
/// so a recipe names a role and a theme that recolours the role recolours the shadow. <see cref="ShadowSpec"/> converts to
/// one, a literal.
/// <code>
/// Shadows = [new ThemeShadow(0, 0, 0, 1, ColorRole.BorderStrong) { Inner = true }]   // a ring inside, in a role
/// Shadows = [new ShadowSpec(0, 2, 6, 0, brand)]                                       // a literal
/// </code>
/// <para>
/// <see cref="Resolve(IAppTheme, Variant)"/> answers the <see cref="ShadowSpec"/> a box takes, where the component builds
/// (<see cref="PartStyle.ApplyTo"/>), so no node ever holds a <c>ThemeShadow</c> and no realizer learns of a role. It is
/// the twin of <see cref="ShadowSpec"/> as <see cref="ThemeColor"/> is of <see cref="ColorToken"/>.
/// </para>
/// </summary>
/// <param name="OffsetX"><see cref="ShadowSpec.OffsetX"/>.</param>
/// <param name="OffsetY"><see cref="ShadowSpec.OffsetY"/>.</param>
/// <param name="Blur"><see cref="ShadowSpec.Blur"/>.</param>
/// <param name="Spread"><see cref="ShadowSpec.Spread"/>.</param>
/// <param name="Color">The colour, resolved where the part is drawn.</param>
public readonly record struct ThemeShadow(float OffsetX, float OffsetY, float Blur, float Spread, ThemeColor Color)
{
    /// <summary><see cref="ShadowSpec.Inner"/>.</summary>
    public bool Inner { get; init; }

    /// <summary>A literal: a shadow whose colour the theme does not answer.</summary>
    public static implicit operator ThemeShadow(ShadowSpec shadow) =>
        new(shadow.OffsetX, shadow.OffsetY, shadow.Blur, shadow.Spread, shadow.Color) { Inner = shadow.Inner };

    /// <summary>The shadow this is under <paramref name="theme"/> (<see cref="ThemeColor.Resolve"/>), for a part drawn in
    /// <paramref name="variant"/>. Null when its colour resolves to none, which is a shadow nobody sees.</summary>
    public ShadowSpec? Resolve(IAppTheme theme, Variant variant = Variant.Primary) =>
        Color.Resolve(theme, variant) is { } color
            ? new ShadowSpec(OffsetX, OffsetY, Blur, Spread, color) { Inner = Inner }
            : null;

    /// <summary>A list resolved, a shadow whose colour is none left out, the order kept. Null for no list, which keeps what
    /// is under it, where an empty one replaces it with no shadow.</summary>
    internal static IReadOnlyList<ShadowSpec>? Resolve(IReadOnlyList<ThemeShadow>? shadows, IAppTheme theme, Variant variant)
    {
        if (shadows is null) return null;
        var resolved = new List<ShadowSpec>(shadows.Count);
        foreach (var shadow in shadows)
            if (shadow.Resolve(theme, variant) is { } spec) resolved.Add(spec);
        return resolved;
    }
}
