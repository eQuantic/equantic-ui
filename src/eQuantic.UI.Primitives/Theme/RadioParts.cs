namespace eQuantic.UI.Primitives;

/// <summary>
/// The parts of a radio group, each a <see cref="PartStyle"/>: one set for the look at rest and one per condition
/// (<see cref="RadioTheme"/>).
/// </summary>
public sealed record RadioParts
{
    /// <summary>An option's circle: its size and its border.</summary>
    public PartStyle? Ring { get; init; }

    /// <summary>The centre of the selected circle: its size and its fill.</summary>
    public PartStyle? Dot { get; init; }

    /// <summary>What stands beside the circle: its ink, its type and, disabled, its ink.</summary>
    public PartStyle? Label { get; init; }

    /// <summary>The box of its own size and shape, centred on the circle and outside layout, that shows the option's hover, focus and press. Drawn only where it states something.</summary>
    public PartStyle? StateLayer { get; init; }

    /// <summary>The heading above the options: its ink and its type.</summary>
    public PartStyle? Title { get; init; }

    /// <summary><paramref name="over"/>'s parts laid over <paramref name="under"/>'s, each merged member by member
    /// (<see cref="PartStyle.Merge"/>). Null when both are.</summary>
    public static RadioParts? Merge(RadioParts? under, RadioParts? over) =>
        under is null ? over : over is null ? under : new RadioParts
        {
            Ring = PartStyle.Merge(under.Ring, over.Ring),
            Dot = PartStyle.Merge(under.Dot, over.Dot),
            Label = PartStyle.Merge(under.Label, over.Label),
            StateLayer = PartStyle.Merge(under.StateLayer, over.StateLayer),
            Title = PartStyle.Merge(under.Title, over.Title),
        };
}
