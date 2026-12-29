namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="ColorRole"/> can be asked: the colour it names under a theme, and the two operations a recipe
/// states on a colour, an opacity and a layer laid over another, as <see cref="ThemeColor"/> has them. The runtime
/// provides its twin (<c>ColorRoleExtensions</c> in <c>part-style.ts</c>), so a call in code that crosses to the browser
/// goes to that static home with the role first.
/// </summary>
[RuntimeProvided]
public static class ColorRoleExtensions
{
    /// <summary>
    /// The colour the role names under <paramref name="theme"/>: the theme's own member for a role of the theme, and
    /// the member of <paramref name="variant"/>'s <see cref="IAppTheme.Colors"/> for a role of a variant.
    /// </summary>
    public static ColorToken Resolve(this ColorRole role, IAppTheme theme, Variant variant = Variant.Primary) => role switch
    {
        ColorRole.Background => theme.Background,
        ColorRole.Surface => theme.Surface,
        ColorRole.SurfaceSubtle => theme.SurfaceSubtle,
        ColorRole.SurfaceHighlight => theme.SurfaceHighlight,
        ColorRole.Border => theme.Border,
        ColorRole.BorderStrong => theme.BorderStrong,
        ColorRole.TextPrimary => theme.TextPrimary,
        ColorRole.TextSecondary => theme.TextSecondary,
        ColorRole.TextMuted => theme.TextMuted,
        ColorRole.TextInverse => theme.TextInverse,
        ColorRole.FocusRing => theme.FocusRing,
        ColorRole.LinkColor => theme.LinkColor,
        ColorRole.Scrim => theme.Scrim,
        ColorRole.Selection => theme.Selection,
        ColorRole.Placeholder => theme.Placeholder,
        ColorRole.ScrollbarThumb => theme.ScrollbarThumb,
        ColorRole.ScrollbarTrack => theme.ScrollbarTrack,
        ColorRole.Base => theme.Colors(variant).Base,
        ColorRole.OnBase => theme.Colors(variant).OnBase,
        ColorRole.Pressed => theme.Colors(variant).Pressed,
        ColorRole.Subtle => theme.Colors(variant).Subtle,
        ColorRole.OnSubtle => theme.Colors(variant).OnSubtle,
        ColorRole.Hover => theme.Colors(variant).Hover,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "A colour role the theme does not name."),
    };

    /// <summary>The role taken at <paramref name="opacity"/>: every leg's alpha scaled, as <see cref="ColorToken.WithOpacity"/>.</summary>
    public static ThemeColor WithOpacity(this ColorRole role, float opacity) => ((ThemeColor)role).WithOpacity(opacity);

    /// <summary>The role laid over <paramref name="under"/>, source-over leg by leg (<see cref="ThemeColor.Over"/>).</summary>
    public static ThemeColor Over(this ColorRole role, ThemeColor under) => ((ThemeColor)role).Over(under);

    /// <summary>The colour half way between <paramref name="role"/> and <paramref name="other"/>
    /// (<see cref="ThemeColor.MidpointWith"/>).</summary>
    public static ThemeColor MidpointWith(this ColorRole role, ThemeColor other) => ((ThemeColor)role).MidpointWith(other);
}
