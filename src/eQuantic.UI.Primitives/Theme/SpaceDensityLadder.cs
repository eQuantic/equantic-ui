namespace eQuantic.UI.Primitives;

/// <summary>
/// A <see cref="SpaceLadder"/> per <see cref="Density"/>, for a distance that moves with the control's size AND with the
/// target's density: a control's padding is one under a thumb and another under a pointer. Both ride in the theme's JSON, since
/// the density is the browser's to report. A side left null is the next step of the slot order's.
/// </summary>
public sealed record SpaceDensityLadder
{
    /// <summary>Under a thumb, <see cref="Density.Comfortable"/>.</summary>
    public SpaceLadder? Comfortable { get; init; }

    /// <summary>Under a pointer, <see cref="Density.Compact"/>.</summary>
    public SpaceLadder? Compact { get; init; }

    private static readonly SpaceLadder Unstated = new();

    /// <summary>The rung for <paramref name="size"/> on <paramref name="density"/>'s side, or null where that side states
    /// none.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value that is no size.</exception>
    public Space? Of(SizeVariant size, Density density) =>
        ((density == Density.Compact ? Compact : Comfortable) ?? Unstated).Of(size);

    /// <summary>
    /// <paramref name="over"/>'s sides laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static SpaceDensityLadder? Merge(SpaceDensityLadder? under, SpaceDensityLadder? over) =>
        under is null ? over : over is null ? under : new SpaceDensityLadder
        {
            Comfortable = SpaceLadder.Merge(under.Comfortable, over.Comfortable),
            Compact = SpaceLadder.Merge(under.Compact, over.Compact),
        };
}
