namespace eQuantic.UI.Primitives;

/// <summary>
/// The slot of what shows something is on its way: the ProgressBar, the PullToRefresh and the Skeleton. Each part is a
/// <see cref="PartStyle"/>, and what is no box's look (the anatomy, the motions, the pull) a member of its own, every one
/// OPTIONAL and laid over <see cref="Default"/>'s recipes: the components write no look of their own.
/// <para>
/// A bar's <see cref="Track"/>, <see cref="Indicator"/> and <see cref="Stop"/> are every size's, and
/// <see cref="BarSizes"/> states what each size lays over them.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>ProgressIndicatorThemeData</c>, a member per number and a flag,
/// <c>year2023</c>, between its two anatomies; no size, no motion, and no theme for a skeleton, which it does not ship.
/// </para>
/// </summary>
public sealed record ProgressTheme
{
    /// <summary>A bar's track, at every size: its thickness is <see cref="PartStyle.Height"/>, and its padding insets
    /// what it holds, the <see cref="Stop"/> from its end among it.</summary>
    public PartStyle? Track { get; init; }

    /// <summary>The part of a bar that says how far along it is, as high as the track where it states no height.</summary>
    public PartStyle? Indicator { get; init; }

    /// <summary>The mark at the end of a determinate bar. Drawn only where it states something.</summary>
    public PartStyle? Stop { get; init; }

    /// <summary>What each size of a bar lays over <see cref="Track"/>, <see cref="Indicator"/> and <see cref="Stop"/>.
    /// </summary>
    public ProgressSizes? BarSizes { get; init; }

    /// <summary>Whether a determinate bar's track runs under its indicator or over what remains.</summary>
    public ProgressTrack? TrackExtent { get; init; }

    /// <summary>Between the indicator and what remains of the track, where <see cref="TrackExtent"/> is
    /// <see cref="ProgressTrack.Remaining"/>.</summary>
    public float? TrackGap { get; init; }

    /// <summary>How long an indeterminate bar's sweep takes, and on which curve.</summary>
    public MotionSpec? Sweep { get; init; }

    /// <summary>The room a pull to refresh uncovers: how far its content is pulled, and what a release must pass.
    /// </summary>
    public float? RefreshThreshold { get; init; }

    /// <summary>The box a refresh's spinner stands in the middle of. Drawn only where it states something.</summary>
    public PartStyle? RefreshSurface { get; init; }

    /// <summary>The refresh's spinner: its size (<see cref="PartStyle.IconSize"/>) and its ink
    /// (<see cref="PartStyle.Foreground"/>).</summary>
    public PartStyle? RefreshSpinner { get; init; }

    /// <summary>A skeleton block.</summary>
    public PartStyle? Skeleton { get; init; }

    /// <summary>A skeleton line.</summary>
    public PartStyle? SkeletonLine { get; init; }

    /// <summary>A skeleton circle.</summary>
    public PartStyle? SkeletonCircle { get; init; }

    /// <summary>The band of light that crosses a skeleton.</summary>
    public ThemeColor? SkeletonGlint { get; init; }

    /// <summary>How long the glint takes to cross a skeleton, and on which curve.</summary>
    public MotionSpec? Shimmer { get; init; }

    /// <summary>
    /// The SDK's own (spec B14 to B16), what a theme that states no recipe draws, from that theme's roles: a bar 4 high
    /// with a fill over a whole subtle track (2, 3, 8 and 12 at its other sizes), swept every 1.2s; a pull of 64 that
    /// uncovers a primary spinner of 20; and a subtle skeleton, a line 12 high, crossed by a glint every 1.4s.
    /// </summary>
    public static ProgressTheme Default { get; } = Recipes();

    private static ProgressTheme Recipes()
    {
        var placeholder = new PartStyle { Background = ColorRole.SurfaceSubtle };
        return new ProgressTheme
        {
            Track = new PartStyle { Height = 4, Shape = ShapeScale.Full, Background = ColorRole.SurfaceSubtle },
            Indicator = new PartStyle { Shape = ShapeScale.Full, Background = ColorRole.Base },
            BarSizes = new ProgressSizes
            {
                XSmall = Thick(2),
                Small = Thick(3),
                Large = Thick(8),
                XLarge = Thick(12),
            },
            TrackExtent = ProgressTrack.Whole,
            Sweep = new MotionSpec(1200, Curve.Linear),
            RefreshThreshold = 64,
            RefreshSpinner = new PartStyle
            {
                IconSize = IconSize.Dense,
                Foreground = ThemeColor.Of(ColorRole.Base, Variant.Primary),
            },
            Skeleton = placeholder with { Shape = ShapeScale.Medium },
            SkeletonLine = placeholder with { Height = 12, Shape = ShapeScale.Full },
            SkeletonCircle = placeholder with { Shape = ShapeScale.Full },
            SkeletonGlint = ColorRole.SurfaceHighlight,
            Shimmer = new MotionSpec(1400, Curve.Linear),
        };
    }

    private static ProgressParts Thick(float height) => new() { Track = new PartStyle { Height = height } };

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s, each part merged member by member. What
    /// <paramref name="over"/> states of a bar for every size is laid over each size <paramref name="under"/> states, so the
    /// nearer record beats both of the farther one's looks. Null when both are.
    /// </summary>
    public static ProgressTheme? Merge(ProgressTheme? under, ProgressTheme? over) =>
        under is null ? over : over is null ? under : new ProgressTheme
        {
            Track = PartStyle.Merge(under.Track, over.Track),
            Indicator = PartStyle.Merge(under.Indicator, over.Indicator),
            Stop = PartStyle.Merge(under.Stop, over.Stop),
            BarSizes = ProgressSizes.Layered(under.BarSizes,
                new ProgressParts { Track = over.Track, Indicator = over.Indicator, Stop = over.Stop }, over.BarSizes),
            TrackExtent = over.TrackExtent ?? under.TrackExtent,
            TrackGap = over.TrackGap ?? under.TrackGap,
            Sweep = over.Sweep ?? under.Sweep,
            RefreshThreshold = over.RefreshThreshold ?? under.RefreshThreshold,
            RefreshSurface = PartStyle.Merge(under.RefreshSurface, over.RefreshSurface),
            RefreshSpinner = PartStyle.Merge(under.RefreshSpinner, over.RefreshSpinner),
            Skeleton = PartStyle.Merge(under.Skeleton, over.Skeleton),
            SkeletonLine = PartStyle.Merge(under.SkeletonLine, over.SkeletonLine),
            SkeletonCircle = PartStyle.Merge(under.SkeletonCircle, over.SkeletonCircle),
            SkeletonGlint = over.SkeletonGlint ?? under.SkeletonGlint,
            Shimmer = over.Shimmer ?? under.Shimmer,
        };
}
