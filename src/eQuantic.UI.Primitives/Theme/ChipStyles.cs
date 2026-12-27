namespace eQuantic.UI.Primitives;

/// <summary>
/// A part look per <see cref="ChipKind"/>, each optional, and <see cref="All"/>, laid UNDER each, in the shape
/// <see cref="VariantStyles"/> has for the variants: what <see cref="ChipTheme"/> states each kind of chip to be. A test
/// holds the record to the enum.
/// </summary>
public sealed record ChipStyles
{
    /// <summary>What every kind's look states first; a kind's own member is laid over it.</summary>
    public PartStyle? All { get; init; }

    public PartStyle? Filter { get; init; }
    public PartStyle? Input { get; init; }
    public PartStyle? Tag { get; init; }

    /// <summary>The look of <paramref name="kind"/>: its own member laid over <see cref="All"/>. Never null.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value that is no kind.</exception>
    public PartStyle Of(ChipKind kind) => PartStyle.Merge(All, kind switch
    {
        ChipKind.Filter => Filter,
        ChipKind.Input => Input,
        ChipKind.Tag => Tag,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A kind this table has no member for."),
    }) ?? new PartStyle();

    /// <summary>A table with <paramref name="look"/> in every kind's member: how a named style replaces whatever kind it
    /// is drawn in.</summary>
    public static ChipStyles Every(PartStyle look) => new() { Filter = look, Input = look, Tag = look };

    /// <summary><paramref name="over"/> laid over <paramref name="under"/>, where the nearest layer wins whole, as
    /// <see cref="VariantStyles.Merge"/> has it. Null when both are.</summary>
    public static ChipStyles? Merge(ChipStyles? under, ChipStyles? over) =>
        under is null ? over : over is null ? under : new ChipStyles
        {
            All = PartStyle.Merge(under.All, over.All),
            Filter = PartStyle.Layered(under.Filter, over.All, over.Filter),
            Input = PartStyle.Layered(under.Input, over.All, over.Input),
            Tag = PartStyle.Layered(under.Tag, over.All, over.Tag),
        };
}
