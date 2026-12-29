namespace eQuantic.UI.Primitives;

/// <summary>
/// The Chip's slot (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10), every member OPTIONAL, laid over <see cref="Default"/>'s
/// recipes. A kind is a recipe: <see cref="Container"/> states each <see cref="ChipKind"/>'s height, padding, shape, fill,
/// outline and label, <see cref="Selected"/> what a selected chip lays over it, <see cref="Icon"/> and
/// <see cref="SelectedIcon"/> what leads the label, and <c>Chip</c> decides no look by its kind.
/// <para>
/// A chip has one height, its container look's (<see cref="PartStyle.Height"/>); where no layer states one, it is the
/// theme's ladder at the small size (<see cref="IAppTheme.Controls"/>, then <see cref="Sizing"/>).
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>ChipThemeData</c>: one flat record of nullable members for every chip widget;
/// here a kind and a condition each state their own look.
/// </para>
/// </summary>
public sealed record ChipTheme
{
    /// <summary>The gap between the glyphs and the label (6).</summary>
    public float? Gap { get; init; }

    /// <summary>The look of the chip in each kind, at rest and in each state.</summary>
    public ChipStyles? Container { get; init; }

    /// <summary>What a compact target lays over <see cref="Container"/>: only what a pointer changes.</summary>
    public ChipStyles? CompactContainer { get; init; }

    /// <summary>What a selected chip lays over its kind's look.</summary>
    public ChipStyles? Selected { get; init; }

    /// <summary>What a chip with something leading its label, the avatar or the check, lays over its kind's look. Of a
    /// padding it states, the chip takes the start's: the side the condition is about.</summary>
    public ChipStyles? WithLeading { get; init; }

    /// <summary>What a chip with a remove glyph after its label lays over its kind's look. Of a padding it states, the
    /// chip takes the end's.</summary>
    public ChipStyles? WithRemove { get; init; }

    /// <summary>The look of what leads the label, the avatar or the check, in each kind, as
    /// <see cref="ButtonTheme.Icon"/>: where it states nothing, what leads takes the chip's ink.</summary>
    public ChipStyles? Icon { get; init; }

    /// <summary>What a selected chip lays over <see cref="Icon"/>.</summary>
    public ChipStyles? SelectedIcon { get; init; }

    /// <summary>The look of the input chip's remove glyph: its ink (<see cref="ThemeColor.None"/> for the label's) and its
    /// size, and what the states change of it.</summary>
    public PartStyle? Remove { get; init; }

    /// <summary>
    /// The SDK's own chip, what a theme that states no recipe draws, from that theme's roles (spec B8): a pill padded 12,
    /// its label at 13 over 16 semi-bold, a filter chip outlined in the strong border and on the variant's tint when
    /// selected, an input chip on the subtle surface, a tag on its variant's tint, and the remove glyph a tier muted.
    /// </summary>
    public static ChipTheme Default { get; } = Recipes();

    private static ChipTheme Recipes()
    {
        var quiet = new PartDiff { Background = ColorRole.SurfaceSubtle };
        var subtle = ThemeColor.Of(ColorRole.Subtle, Variant.Primary);
        var primary = ThemeColor.Of(ColorRole.Base, Variant.Primary);
        return new ChipTheme
        {
            Gap = 6,
            Container = new ChipStyles
            {
                All = new PartStyle
                {
                    Padding = EdgeInsets.Symmetric(Space.S3, 0),
                    Shape = ShapeScale.Full,
                    Role = TypeRole.Caption,
                    Type = new TypeStyle(13, 16, FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f)),
                    IconSize = IconSize.Sm,
                    Foreground = ColorRole.TextPrimary,
                },
                Filter = new PartStyle
                {
                    Border = new ThemeBorder(1, ColorRole.BorderStrong),
                    Hover = quiet,
                    Pressed = quiet,
                },
                Input = new PartStyle { Background = ColorRole.SurfaceSubtle },
                Tag = new PartStyle { Background = ColorRole.Subtle, Foreground = ColorRole.OnSubtle },
            },
            Selected = new ChipStyles
            {
                Filter = new PartStyle
                {
                    Background = subtle,
                    Foreground = ThemeColor.Of(ColorRole.OnSubtle, Variant.Primary),
                    Border = new ThemeBorder(1, primary),
                    Hover = new PartDiff { Background = subtle.MidpointWith(primary) },
                    Pressed = new PartDiff { Background = ThemeColor.Of(ColorRole.Pressed, Variant.Primary).WithOpacity(0.24f) },
                },
            },
            Remove = new PartStyle { Foreground = ColorRole.TextMuted, IconSize = IconSize.Dense },
        };
    }

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static ChipTheme? Merge(ChipTheme? under, ChipTheme? over) =>
        under is null ? over : over is null ? under : new ChipTheme
        {
            Gap = over.Gap ?? under.Gap,
            Container = ChipStyles.Merge(under.Container, over.Container),
            CompactContainer = ChipStyles.Merge(under.CompactContainer, over.CompactContainer),
            Selected = ChipStyles.Merge(under.Selected, over.Selected),
            WithLeading = ChipStyles.Merge(under.WithLeading, over.WithLeading),
            WithRemove = ChipStyles.Merge(under.WithRemove, over.WithRemove),
            Icon = ChipStyles.Merge(under.Icon, over.Icon),
            SelectedIcon = ChipStyles.Merge(under.SelectedIcon, over.SelectedIcon),
            Remove = PartStyle.Merge(under.Remove, over.Remove),
        };
}
