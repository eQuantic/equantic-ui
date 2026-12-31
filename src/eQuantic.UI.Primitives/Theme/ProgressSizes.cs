using System;

namespace eQuantic.UI.Primitives;

/// <summary>
/// A progress bar's parts by size (<see cref="ProgressTheme.BarSizes"/>): what each size lays over the parts the slot
/// states for every size, and the size a bar takes when its call site states none.
/// </summary>
public sealed record ProgressSizes
{
    /// <summary>The size a bar takes when none is stated, ahead of the theme's <see cref="ControlsTheme.DefaultSize"/>.
    /// </summary>
    public SizeVariant? DefaultSize { get; init; }

    public ProgressParts? Small { get; init; }
    public ProgressParts? Medium { get; init; }
    public ProgressParts? Large { get; init; }
    public ProgressParts? XLarge { get; init; }
    public ProgressParts? XSmall { get; init; }

    /// <summary>What the table states for <paramref name="size"/>, or null where it states nothing.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value that is no size.</exception>
    public ProgressParts? Of(SizeVariant size) => size switch
    {
        SizeVariant.Small => Small,
        SizeVariant.Medium => Medium,
        SizeVariant.Large => Large,
        SizeVariant.XLarge => XLarge,
        SizeVariant.XSmall => XSmall,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "A size this table has no member for."),
    };

    /// <summary><paramref name="over"/> laid over <paramref name="under"/>, size by size. Null when both are.</summary>
    public static ProgressSizes? Merge(ProgressSizes? under, ProgressSizes? over) =>
        under is null ? over : over is null ? under : new ProgressSizes
        {
            DefaultSize = over.DefaultSize ?? under.DefaultSize,
            Small = ProgressParts.Merge(under.Small, over.Small),
            Medium = ProgressParts.Merge(under.Medium, over.Medium),
            Large = ProgressParts.Merge(under.Large, over.Large),
            XLarge = ProgressParts.Merge(under.XLarge, over.XLarge),
            XSmall = ProgressParts.Merge(under.XSmall, over.XSmall),
        };

    /// <summary>The table after a merge of two slots: <paramref name="overEvery"/>, what the slot over states for every
    /// size, laid under each size it states and over each size the slot beneath states (<see cref="ProgressTheme.Merge"/>).
    /// </summary>
    internal static ProgressSizes? Layered(ProgressSizes? beneath, ProgressParts overEvery, ProgressSizes? over) =>
        beneath is null ? over : new ProgressSizes
        {
            DefaultSize = over?.DefaultSize ?? beneath.DefaultSize,
            Small = ProgressParts.Layered(beneath.Small, overEvery, over?.Small),
            Medium = ProgressParts.Layered(beneath.Medium, overEvery, over?.Medium),
            Large = ProgressParts.Layered(beneath.Large, overEvery, over?.Large),
            XLarge = ProgressParts.Layered(beneath.XLarge, overEvery, over?.XLarge),
            XSmall = ProgressParts.Layered(beneath.XSmall, overEvery, over?.XSmall),
        };
}
