namespace eQuantic.UI.Primitives;

/// <summary>
/// The slider's slot (<see cref="SelectionControlsTheme"/>): its parts. A slider has no condition of its own, so its parts
/// are the record's own members, and a part's hover, focus, press and disabled are its own diffs.
/// </summary>
public sealed record SliderTheme
{
    /// <summary>The box the control is laid out in; its <see cref="PartDiff.Opacity"/> while disabled dims the whole control as one group, the theme's <see cref="IAppTheme.DisabledOpacity"/> where it states none.</summary>
    public PartStyle? Container { get; init; }

    /// <summary>The track before the handle: its height, fill and corners.</summary>
    public PartStyle? ActiveTrack { get; init; }

    /// <summary>The track after it. Its padding insets the stop from its end.</summary>
    public PartStyle? InactiveTrack { get; init; }

    /// <summary>The handle: both its sides, so its hover, focus and press may state a size.</summary>
    public PartStyle? Handle { get; init; }

    /// <summary>The mark at the end of the inactive track. Drawn only where it states something.</summary>
    public PartStyle? Stop { get; init; }

    /// <summary>Between the handle and each of its tracks.</summary>
    public float? HandleGap { get; init; }

    /// <summary>The narrowest the control is in a container that hugs.</summary>
    public float? MinWidth { get; init; }

    /// <summary><paramref name="over"/>'s members laid over <paramref name="under"/>'s, each part merged member by member.
    /// Null when both are.</summary>
    public static SliderTheme? Merge(SliderTheme? under, SliderTheme? over) =>
        under is null ? over : over is null ? under : new SliderTheme
        {
            Container = PartStyle.Merge(under.Container, over.Container),
            ActiveTrack = PartStyle.Merge(under.ActiveTrack, over.ActiveTrack),
            InactiveTrack = PartStyle.Merge(under.InactiveTrack, over.InactiveTrack),
            Handle = PartStyle.Merge(under.Handle, over.Handle),
            Stop = PartStyle.Merge(under.Stop, over.Stop),
            HandleGap = over.HandleGap ?? under.HandleGap,
            MinWidth = over.MinWidth ?? under.MinWidth,
        };
}
