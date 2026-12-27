namespace eQuantic.UI.Primitives;

/// <summary>
/// The parts of a switch, each a <see cref="PartStyle"/>: one set for the look at rest and one per condition
/// (<see cref="SwitchTheme"/>).
/// </summary>
public sealed record SwitchParts
{
    /// <summary>The track: its size, shape, fill and outline. The handle travels its width less its height.</summary>
    public PartStyle? Track { get; init; }

    /// <summary>The handle: its size, shape, fill and elevation, placed by its centre, half the track's height from the end it rests at.</summary>
    public PartStyle? Handle { get; init; }

    /// <summary>The box of its own size and shape, centred on the handle and outside layout, that shows the control's hover, focus and press. Drawn only where it states something.</summary>
    public PartStyle? StateLayer { get; init; }

    /// <summary><paramref name="over"/>'s parts laid over <paramref name="under"/>'s, each merged member by member
    /// (<see cref="PartStyle.Merge"/>). Null when both are.</summary>
    public static SwitchParts? Merge(SwitchParts? under, SwitchParts? over) =>
        under is null ? over : over is null ? under : new SwitchParts
        {
            Track = PartStyle.Merge(under.Track, over.Track),
            Handle = PartStyle.Merge(under.Handle, over.Handle),
            StateLayer = PartStyle.Merge(under.StateLayer, over.StateLayer),
        };
}
