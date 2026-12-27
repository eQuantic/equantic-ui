namespace eQuantic.UI.Primitives;

/// <summary>
/// The parts of a checkbox, each a <see cref="PartStyle"/>: one set for the look at rest and one per condition
/// (<see cref="CheckboxTheme"/>).
/// </summary>
public sealed record CheckboxParts
{
    /// <summary>The square: its size, corner, fill and border.</summary>
    public PartStyle? Box { get; init; }

    /// <summary>The check or the dash inside it: its ink and its size.</summary>
    public PartStyle? Mark { get; init; }

    /// <summary>What stands beside the box: its ink, its type and, disabled, its ink.</summary>
    public PartStyle? Label { get; init; }

    /// <summary>The box of its own size and shape, centred on the square and outside layout, that shows the control's hover, focus and press. Drawn only where it states something.</summary>
    public PartStyle? StateLayer { get; init; }

    /// <summary><paramref name="over"/>'s parts laid over <paramref name="under"/>'s, each merged member by member
    /// (<see cref="PartStyle.Merge"/>). Null when both are.</summary>
    public static CheckboxParts? Merge(CheckboxParts? under, CheckboxParts? over) =>
        under is null ? over : over is null ? under : new CheckboxParts
        {
            Box = PartStyle.Merge(under.Box, over.Box),
            Mark = PartStyle.Merge(under.Mark, over.Mark),
            Label = PartStyle.Merge(under.Label, over.Label),
            StateLayer = PartStyle.Merge(under.StateLayer, over.StateLayer),
        };
}
