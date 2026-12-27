namespace eQuantic.UI.Primitives;

/// <summary>
/// The checkbox's slot (<see cref="SelectionControlsTheme"/>): a set of parts for the look at rest and one per condition,
/// laid over it in the order they are declared here. Inside a part, hover, focus, press and disabled are its own diffs.
/// </summary>
public sealed record CheckboxTheme
{
    /// <summary>Every checkbox, and one that is unchecked.</summary>
    public CheckboxParts? Rest { get; init; }

    /// <summary>Laid over on a compact target: only what a pointer changes.</summary>
    public CheckboxParts? Compact { get; init; }

    /// <summary>Laid over while the box is checked.</summary>
    public CheckboxParts? Selected { get; init; }

    /// <summary>Laid over while it is indeterminate, in the place of <see cref="Selected"/>.</summary>
    public CheckboxParts? Mixed { get; init; }

    /// <summary>Laid over while it is in error.</summary>
    public CheckboxParts? Error { get; init; }

    /// <summary>Laid over last, while it is in error and checked or indeterminate.</summary>
    public CheckboxParts? SelectedError { get; init; }

    /// <summary>Between the box and its label.</summary>
    public float? Gap { get; init; }

    /// <summary><paramref name="over"/>'s members laid over <paramref name="under"/>'s, each set merged part by part.
    /// Null when both are.</summary>
    public static CheckboxTheme? Merge(CheckboxTheme? under, CheckboxTheme? over) =>
        under is null ? over : over is null ? under : new CheckboxTheme
        {
            Rest = CheckboxParts.Merge(under.Rest, over.Rest),
            Compact = CheckboxParts.Merge(under.Compact, over.Compact),
            Selected = CheckboxParts.Merge(under.Selected, over.Selected),
            Mixed = CheckboxParts.Merge(under.Mixed, over.Mixed),
            Error = CheckboxParts.Merge(under.Error, over.Error),
            SelectedError = CheckboxParts.Merge(under.SelectedError, over.SelectedError),
            Gap = over.Gap ?? under.Gap,
        };
}
