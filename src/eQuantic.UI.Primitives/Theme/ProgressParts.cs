namespace eQuantic.UI.Primitives;

/// <summary>
/// The parts of a progress bar at one size (<see cref="ProgressSizes"/>): what <see cref="ProgressTheme.Track"/>,
/// <see cref="ProgressTheme.Indicator"/> and <see cref="ProgressTheme.Stop"/> state for every size, restated for one.
/// </summary>
public sealed record ProgressParts
{
    /// <summary>The track.</summary>
    public PartStyle? Track { get; init; }

    /// <summary>The part that says how far along the bar is.</summary>
    public PartStyle? Indicator { get; init; }

    /// <summary>The mark at the end of a determinate bar.</summary>
    public PartStyle? Stop { get; init; }

    /// <summary><paramref name="over"/>'s parts laid over <paramref name="under"/>'s, member by member. Null when both
    /// are.</summary>
    public static ProgressParts? Merge(ProgressParts? under, ProgressParts? over) =>
        under is null ? over : over is null ? under : new ProgressParts
        {
            Track = PartStyle.Merge(under.Track, over.Track),
            Indicator = PartStyle.Merge(under.Indicator, over.Indicator),
            Stop = PartStyle.Merge(under.Stop, over.Stop),
        };

    /// <summary>One size after a merge of two slots, as <c>PartStyle.Layered</c> has it for a table of looks: what the
    /// slot beneath states for the size, then what the slot over states for every size, then what it states for this one.
    /// </summary>
    internal static ProgressParts? Layered(ProgressParts? beneath, ProgressParts overEvery, ProgressParts? overOwn) =>
        Merge(beneath is null ? null : Merge(beneath, overEvery), overOwn);
}
