namespace eQuantic.UI.Primitives;

/// <summary>
/// The parts of a stepper, each a <see cref="PartStyle"/> (<see cref="SegmentedTheme.Stepper"/>). A stepper is the
/// segmented family's other control: a frame around a button to take away, the value, and a button to add.
/// </summary>
public sealed record StepperParts
{
    /// <summary>The frame: its fill, border, corners and, disabled, what changes.</summary>
    public PartStyle? Container { get; init; }

    /// <summary>Each of the two buttons: the size and ink of its glyph, and what a hover, a focus, a press and the
    /// disabled condition change. A button at an end of the range is disabled.</summary>
    public PartStyle? Button { get; init; }

    /// <summary>The value between the buttons: its type, its ink and, disabled, its ink.</summary>
    public PartStyle? Value { get; init; }

    /// <summary><paramref name="over"/>'s parts laid over <paramref name="under"/>'s, each merged member by member
    /// (<see cref="PartStyle.Merge"/>). Null when both are.</summary>
    public static StepperParts? Merge(StepperParts? under, StepperParts? over) =>
        under is null ? over : over is null ? under : new StepperParts
        {
            Container = PartStyle.Merge(under.Container, over.Container),
            Button = PartStyle.Merge(under.Button, over.Button),
            Value = PartStyle.Merge(under.Value, over.Value),
        };
}
