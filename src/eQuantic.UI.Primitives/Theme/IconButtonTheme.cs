namespace eQuantic.UI.Primitives;

/// <summary>
/// The IconButton's slot (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10): what makes an icon button look like itself, every
/// member OPTIONAL. A member left null is the next step of the slot order: for a number of the ladder, the slot's own
/// <see cref="Controls"/>, then the theme's <see cref="IAppTheme.Controls"/>, then <see cref="Sizing"/>; for the look of
/// each kind and size, the same order with <see cref="Default"/>'s recipes beneath the theme's ladder.
/// <para>
/// A kind is a recipe: <see cref="Container"/> states each <see cref="IconButtonKind"/>'s container and glyph ink, at rest
/// and in each state, <see cref="Unselected"/> what a toggle that is off lays over it and <see cref="Selected"/> what one
/// that is on does, and <c>IconButton</c> decides nothing by its kind, its size or whether it is selected. The button is a
/// square of its ladder's height unless its size's look states a <see cref="PartStyle.Width"/>.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>IconButtonThemeData</c> and its <c>ButtonStyle</c>, whose states a toggle adds
/// <c>selected</c> to; here each condition is a table of its own, data a census reads.
/// </para>
/// </summary>
public sealed record IconButtonTheme
{
    /// <summary>A ladder for icon buttons alone, ahead of the theme's: the side, the default size, the outline's width, and
    /// each size's look (<see cref="ControlsTheme.Container"/>, <see cref="ControlsTheme.Selected"/>). An icon button
    /// holds one glyph, so it reads no <see cref="ControlsTheme.PaddingX"/> and no <see cref="ControlsTheme.Gap"/>.</summary>
    public ControlsTheme? Controls { get; init; }

    /// <summary>The look of the button in each kind, at rest and in each state.</summary>
    public IconButtonStyles? Container { get; init; }

    /// <summary>What a toggle that is off lays over its kind's look. A button that does not toggle takes none of it.</summary>
    public IconButtonStyles? Unselected { get; init; }

    /// <summary>What a toggle that is on lays over its kind's look, after the size's selected look.</summary>
    public IconButtonStyles? Selected { get; init; }

    /// <summary>
    /// The SDK's own icon button, what a theme that states no recipe draws, from that theme's roles (spec A13): the four
    /// glyph sizes and the circle at each size, the standard and outline kinds in the secondary ink on a subtle surface
    /// under the pointer and the press, the tonal kind on the variant's tint, the filled one on its fill, a 1dp outline in
    /// the strong border, and the two quiet kinds in the primary ink when on.
    /// </summary>
    public static IconButtonTheme Default { get; } = Recipes();

    private static IconButtonTheme Recipes()
    {
        var quiet = new PartDiff { Background = ColorRole.SurfaceSubtle };
        var standard = new PartStyle { Foreground = ColorRole.TextSecondary, Hover = quiet, Pressed = quiet };
        var tonalPress = ColorRole.Pressed.WithOpacity(0.24f);
        var on = new PartStyle { Foreground = ColorRole.Base };
        return new IconButtonTheme
        {
            Controls = new ControlsTheme
            {
                Container = SizeStyles.Each(size => new PartStyle
                {
                    IconSize = Glyph(size),
                    Shape = ShapeScale.Full,
                }),
            },
            Container = new IconButtonStyles
            {
                Standard = standard,
                Outline = standard with { Border = new ThemeBorder(1, ColorRole.BorderStrong) },
                Tonal = new PartStyle
                {
                    Background = ColorRole.Subtle,
                    Foreground = ColorRole.OnSubtle,
                    Hover = new PartDiff { Background = ColorRole.Subtle.MidpointWith(tonalPress) },
                    Pressed = new PartDiff { Background = tonalPress },
                },
                Filled = new PartStyle
                {
                    Background = ColorRole.Base,
                    Foreground = ColorRole.OnBase,
                    Hover = new PartDiff { Background = ColorRole.Hover },
                    Pressed = new PartDiff { Background = ColorRole.Pressed },
                },
            },
            Selected = new IconButtonStyles { Standard = on, Outline = on },
        };
    }

    private static float Glyph(SizeVariant size) => size switch
    {
        SizeVariant.XSmall => IconSize.Sm,
        SizeVariant.Small => IconSize.Sm,
        SizeVariant.Medium => IconSize.Dense,
        SizeVariant.Large => IconSize.Md,
        SizeVariant.XLarge => IconSize.Md,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "A size an icon button has no glyph for."),
    };

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static IconButtonTheme? Merge(IconButtonTheme? under, IconButtonTheme? over) =>
        under is null ? over : over is null ? under : new IconButtonTheme
        {
            Controls = ControlsTheme.Merge(under.Controls, over.Controls),
            Container = IconButtonStyles.Merge(under.Container, over.Container),
            Unselected = IconButtonStyles.Merge(under.Unselected, over.Unselected),
            Selected = IconButtonStyles.Merge(under.Selected, over.Selected),
        };
}
