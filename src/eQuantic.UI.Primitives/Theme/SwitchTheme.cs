namespace eQuantic.UI.Primitives;

/// <summary>
/// The switch's slot (<see cref="SelectionControlsTheme"/>): a set of parts for the look at rest and one per condition,
/// laid over it.
/// </summary>
public sealed record SwitchTheme
{
    /// <summary>Every switch, and one that is off.</summary>
    public SwitchParts? Rest { get; init; }

    /// <summary>Laid over on a compact target: only what a pointer changes.</summary>
    public SwitchParts? Compact { get; init; }

    /// <summary>Laid over while it is on.</summary>
    public SwitchParts? Selected { get; init; }

    /// <summary><paramref name="over"/>'s members laid over <paramref name="under"/>'s, each set merged part by part.
    /// Null when both are.</summary>
    public static SwitchTheme? Merge(SwitchTheme? under, SwitchTheme? over) =>
        under is null ? over : over is null ? under : new SwitchTheme
        {
            Rest = SwitchParts.Merge(under.Rest, over.Rest),
            Compact = SwitchParts.Merge(under.Compact, over.Compact),
            Selected = SwitchParts.Merge(under.Selected, over.Selected),
        };
}
