namespace eQuantic.UI.Primitives;

/// <summary>
/// A field's parts, each a look (#815): the union of the parts the design systems read give a text field. A member left
/// null is the next step of the slot order, and <see cref="InputTheme"/> states one set at rest and the sets laid over it
/// while the field has an error or is read-only. A part's hover, focus, press, disabled and populated looks are that
/// part's own diffs.
/// </summary>
public sealed record FieldParts
{
    /// <summary>The surface the entry sits in: its fill, border, shape, padding and elevation.</summary>
    public PartStyle? Container { get; init; }

    /// <summary>A line a field shows its state on, laid over the container (Material's active indicator, Fluent's focus
    /// line). A theme that states none draws none.</summary>
    public PartStyle? Indicator { get; init; }

    /// <summary>The field's title.</summary>
    public PartStyle? Label { get; init; }

    /// <summary>The entry's own text and caret: the box around the control.</summary>
    public PartStyle? Input { get; init; }

    /// <summary>The hint shown while the field holds nothing.</summary>
    public PartStyle? Placeholder { get; init; }

    /// <summary>What stands before the value.</summary>
    public PartStyle? Prefix { get; init; }

    /// <summary>What stands after the value.</summary>
    public PartStyle? Suffix { get; init; }

    /// <summary>What leads the row, handed an icon size and an ink.</summary>
    public PartStyle? Leading { get; init; }

    /// <summary>What ends the row. A look that states nothing puts the content in the row as it is.</summary>
    public PartStyle? Trailing { get; init; }

    /// <summary>The helper or error line under the container.</summary>
    public PartStyle? Supporting { get; init; }

    /// <summary>The count at the end of the supporting line.</summary>
    public PartStyle? Counter { get; init; }

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s, each part merged member by member
    /// (<see cref="PartStyle.Merge"/>). Null when both are.
    /// </summary>
    public static FieldParts? Merge(FieldParts? under, FieldParts? over) =>
        under is null ? over : over is null ? under : new FieldParts
        {
            Container = PartStyle.Merge(under.Container, over.Container),
            Indicator = PartStyle.Merge(under.Indicator, over.Indicator),
            Label = PartStyle.Merge(under.Label, over.Label),
            Input = PartStyle.Merge(under.Input, over.Input),
            Placeholder = PartStyle.Merge(under.Placeholder, over.Placeholder),
            Prefix = PartStyle.Merge(under.Prefix, over.Prefix),
            Suffix = PartStyle.Merge(under.Suffix, over.Suffix),
            Leading = PartStyle.Merge(under.Leading, over.Leading),
            Trailing = PartStyle.Merge(under.Trailing, over.Trailing),
            Supporting = PartStyle.Merge(under.Supporting, over.Supporting),
            Counter = PartStyle.Merge(under.Counter, over.Counter),
        };
}
