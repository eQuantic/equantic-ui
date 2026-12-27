namespace eQuantic.UI.Primitives;

/// <summary>
/// A <see cref="Space"/> per <see cref="SizeVariant"/>, each OPTIONAL: what <see cref="SizeLadder"/> is for a size, for a distance
/// that moves with a control's size. A rung is a step of the theme's scale or a number of dp. One left null is the next step of the
/// slot order's.
/// </summary>
public sealed record SpaceLadder
{
    public Space? Small { get; init; }
    public Space? Medium { get; init; }
    public Space? Large { get; init; }
    public Space? XLarge { get; init; }

    /// <summary>
    /// <paramref name="over"/>'s rungs laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static SpaceLadder? Merge(SpaceLadder? under, SpaceLadder? over) =>
        under is null ? over : over is null ? under : new SpaceLadder
        {
            Small = over.Small ?? under.Small,
            Medium = over.Medium ?? under.Medium,
            Large = over.Large ?? under.Large,
            XLarge = over.XLarge ?? under.XLarge,
        };
}
