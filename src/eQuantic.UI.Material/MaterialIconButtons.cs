using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's icon buttons as the values a theme states them in (#2997), from Compose Material 3's token files at version
/// 41.1.19 (<c>IconButtonTokens</c>, <c>IconButtonXSmallTokens</c> to <c>IconButtonXLargeTokens</c>,
/// <c>StandardIconButtonTokens</c>, <c>FilledIconButtonTokens</c>, <c>FilledTonalIconButtonTokens</c>,
/// <c>OutlinedIconButtonTokens</c> and <c>StateLayerTokens</c>). <see cref="MaterialTheme"/> states the four kinds, their
/// toggle looks and the five sizes, with the small one as the default; the narrow and wide containers are styles a page
/// hands a button:
/// <code>IconButton(Icon(Icons.Close), "Close", style: MaterialIconButtons.Narrow)</code>
/// </summary>
public static class MaterialIconButtons
{
    // StateLayerTokens, and the icon buttons' own disabled opacities (DisabledOpacity, DisabledContainerOpacity).
    private const float Hover = 0.08f;
    private const float Focus = 0.1f;
    private const float Pressed = 0.1f;
    private const float DisabledIcon = 0.38f;
    private const float DisabledContainer = 0.1f;
    // OutlinedIconButtonTokens.DisabledOpacity, which outlinedIconButtonVibrantBorder gives the outline.
    private const float DisabledOutline = 0.38f;

    /// <summary>The narrow container of each size: its icon and the narrow leading and trailing spaces.</summary>
    public static IconButtonTheme Narrow { get; } = Widths(28, 32, 48, 64, 104);

    /// <summary>The wide container of each size: its icon and the wide leading and trailing spaces.</summary>
    public static IconButtonTheme Wide { get; } = Widths(40, 52, 72, 128, 184);

    private static IconButtonTheme Widths(float extraSmall, float small, float medium, float large, float extraLarge) => new()
    {
        Controls = new ControlsTheme
        {
            Container = new SizeStyles
            {
                XSmall = new PartStyle { Width = extraSmall },
                Small = new PartStyle { Width = small },
                Medium = new PartStyle { Width = medium },
                Large = new PartStyle { Width = large },
                XLarge = new PartStyle { Width = extraLarge },
            },
        },
    };

    /// <summary>The theme's slot, in the scheme's own tokens where the vocabulary names no role for Material's
    /// (<c>SurfaceContainer</c>, <c>InverseSurface</c>).</summary>
    internal static IconButtonTheme Slot(MaterialColorRoles roles)
    {
        var secondary = ThemeColor.Of(ColorRole.Base, Variant.Secondary);
        var onSecondary = ThemeColor.Of(ColorRole.OnBase, Variant.Secondary);
        var primary = ThemeColor.Of(ColorRole.Base, Variant.Primary);
        var outline = new ThemeBorder(1, ColorRole.Border) { Overlay = true };
        var dimmed = new ThemeBorder(1, ColorRole.Border.WithOpacity(DisabledOutline)) { Overlay = true };
        var quiet = Plain(ColorRole.TextSecondary);
        return new IconButtonTheme
        {
            Controls = new ControlsTheme
            {
                DefaultSize = SizeVariant.Small,
                Height = MaterialTheme.Both(MaterialTheme.Rungs(32, 40, 56, 96, 136)),
                OutlineWidth = MaterialTheme.Rungs(1, 1, 1, 2, 3),
                Container = new SizeStyles
                {
                    All = new PartStyle { Shape = ShapeScale.Full, Transition = MaterialButtons.Morph },
                    XSmall = Sized(20, ShapeScale.Small),
                    Small = Sized(24, ShapeScale.Small),
                    Medium = Sized(24, ShapeScale.Medium),
                    Large = Sized(32, ShapeScale.Large),
                    XLarge = Sized(40, ShapeScale.Large),
                },
                Selected = new SizeStyles
                {
                    XSmall = new PartStyle { Shape = ShapeScale.Medium },
                    Small = new PartStyle { Shape = ShapeScale.Medium },
                    Medium = new PartStyle { Shape = ShapeScale.Large },
                    Large = new PartStyle { Shape = ShapeScale.ExtraLarge },
                    XLarge = new PartStyle { Shape = ShapeScale.ExtraLarge },
                },
            },
            Container = new IconButtonStyles
            {
                Standard = quiet,
                Filled = Contained(ColorRole.Base, ColorRole.OnBase),
                Tonal = Contained(ThemeColor.Of(ColorRole.Subtle, Variant.Secondary), ThemeColor.Of(ColorRole.OnSubtle, Variant.Secondary)),
                Outline = quiet with
                {
                    Border = outline,
                    Disabled = new PartDiff
                    {
                        Foreground = ColorRole.TextPrimary.WithOpacity(DisabledIcon), Border = dimmed, Transition = TransitionSpec.Snap(),
                    },
                },
            },
            Unselected = new IconButtonStyles
            {
                Filled = Contained(roles.SurfaceContainer, ColorRole.TextSecondary),
            },
            Selected = new IconButtonStyles
            {
                Standard = Plain(primary),
                Tonal = Contained(secondary, onSecondary),
                Outline = Contained(roles.InverseSurface, ColorRole.TextInverse) with
                {
                    Border = new ThemeBorder(0, ThemeColor.None),
                    Disabled = new PartDiff
                    {
                        Background = ColorRole.TextPrimary.WithOpacity(DisabledContainer),
                        Foreground = ColorRole.TextPrimary.WithOpacity(DisabledIcon),
                        Border = new ThemeBorder(0, ThemeColor.None),
                        Transition = TransitionSpec.Snap(),
                    },
                },
            },
        };
    }

    // A size's icon and the step its container takes while pressed (PressedContainerShape).
    private static PartStyle Sized(float icon, ShapeScale pressed) =>
        new() { IconSize = icon, Pressed = new PartDiff { Shape = pressed } };

    // A look with no container: its ink, the state layers of the ink, and OnSurface at 0.38 while disabled.
    private static PartStyle Plain(ThemeColor ink) => new()
    {
        Foreground = ink,
        Hover = new PartDiff { Background = ink.WithOpacity(Hover) },
        Focus = new PartDiff { Background = ink.WithOpacity(Focus), Transition = MaterialButtons.IntoFocus },
        Pressed = new PartDiff { Background = ink.WithOpacity(Pressed) },
        Disabled = new PartDiff { Foreground = ColorRole.TextPrimary.WithOpacity(DisabledIcon), Transition = TransitionSpec.Snap() },
    };

    // A container and the ink on it, with the ink's state layers over it, and OnSurface at 0.1 and 0.38 while disabled.
    private static PartStyle Contained(ThemeColor container, ThemeColor ink) => new()
    {
        Background = container,
        Foreground = ink,
        Hover = new PartDiff { Background = ink.WithOpacity(Hover).Over(container) },
        Focus = new PartDiff { Background = ink.WithOpacity(Focus).Over(container), Transition = MaterialButtons.IntoFocus },
        Pressed = new PartDiff { Background = ink.WithOpacity(Pressed).Over(container) },
        Disabled = new PartDiff
        {
            Background = ColorRole.TextPrimary.WithOpacity(DisabledContainer),
            Foreground = ColorRole.TextPrimary.WithOpacity(DisabledIcon),
            Transition = TransitionSpec.Snap(),
        },
    };
}
