namespace eQuantic.UI.Primitives;

/// <summary>
/// The radio group's slot (<see cref="SelectionControlsTheme"/>): a set of parts for the look at rest and one per condition,
/// laid over it.
/// </summary>
public sealed record RadioTheme
{
    /// <summary>Every option, and one that is not selected.</summary>
    public RadioParts? Rest { get; init; }

    /// <summary>Laid over on a compact target: only what a pointer changes.</summary>
    public RadioParts? Compact { get; init; }

    /// <summary>Laid over the selected option.</summary>
    public RadioParts? Selected { get; init; }

    /// <summary>Between a circle and its label.</summary>
    public float? Gap { get; init; }

    /// <summary>The height of an option's row.</summary>
    public float? RowHeight { get; init; }

    /// <summary>Between one option's row and the next.</summary>
    public float? OptionGap { get; init; }

    /// <summary><paramref name="over"/>'s members laid over <paramref name="under"/>'s, each set merged part by part.
    /// Null when both are.</summary>
    public static RadioTheme? Merge(RadioTheme? under, RadioTheme? over) =>
        under is null ? over : over is null ? under : new RadioTheme
        {
            Rest = RadioParts.Merge(under.Rest, over.Rest),
            Compact = RadioParts.Merge(under.Compact, over.Compact),
            Selected = RadioParts.Merge(under.Selected, over.Selected),
            Gap = over.Gap ?? under.Gap,
            RowHeight = over.RowHeight ?? under.RowHeight,
            OptionGap = over.OptionGap ?? under.OptionGap,
        };
}
