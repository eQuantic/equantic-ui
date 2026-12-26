namespace eQuantic.UI.Primitives;

/// <summary>
/// A colour a theme answers, named instead of copied: what a recipe says where it means "the border the theme draws
/// strong", "the fill of the variant being drawn" or "the ink on it", so the colour is read from the theme in effect
/// where the component builds (a <see cref="ThemeColor"/>) and a theme that recolours the role recolours every recipe
/// that names it (#2568).
/// <para>
/// One member per <see cref="ColorToken"/> property of <see cref="IAppTheme"/>, under the property's name, and one per
/// member of <see cref="VariantColors"/>, which a recipe reads for the variant it is drawn in unless the colour names
/// another. <c>ColorRoleTests</c> derives both lists by reflection and fails on a role with no member and on a member
/// with no role. The values are an ABI like every vocabulary enum's (<c>EnumValueAbiTests</c>): a member is appended,
/// never inserted or renumbered.
/// </para>
/// </summary>
public enum ColorRole : byte
{
    // The theme's own colours, in the order IAppTheme declares them.
    Background = 0,
    Surface = 1,
    SurfaceSubtle = 2,
    SurfaceHighlight = 3,
    Border = 4,
    BorderStrong = 5,
    TextPrimary = 6,
    TextSecondary = 7,
    TextMuted = 8,
    TextInverse = 9,
    FocusRing = 10,
    LinkColor = 11,
    Scrim = 12,
    Selection = 13,
    Placeholder = 14,
    ScrollbarThumb = 15,
    ScrollbarTrack = 16,

    // The members of VariantColors, read for a variant.
    /// <summary>The fill of the variant the part is drawn in.</summary>
    Base = 17,
    /// <summary>The ink on that fill.</summary>
    OnBase = 18,
    /// <summary>The fill while pressed.</summary>
    Pressed = 19,
    /// <summary>The tinted container of the variant.</summary>
    Subtle = 20,
    /// <summary>The ink on that container.</summary>
    OnSubtle = 21,
    /// <summary>The pointer-only hover fill of a filled control, the midpoint of the fill and the pressed fill.</summary>
    Hover = 22,
}
