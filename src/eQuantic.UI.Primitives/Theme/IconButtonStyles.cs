namespace eQuantic.UI.Primitives;

/// <summary>
/// A part look per <see cref="IconButtonKind"/>, each optional, and <see cref="All"/>, laid UNDER each, in the shape
/// <see cref="VariantStyles"/> has for the variants: what <see cref="IconButtonTheme"/> states each kind of icon button to
/// be. A test holds the record to the enum.
/// </summary>
public sealed record IconButtonStyles
{
    /// <summary>What every kind's look states first; a kind's own member is laid over it.</summary>
    public PartStyle? All { get; init; }

    public PartStyle? Standard { get; init; }
    public PartStyle? Tonal { get; init; }
    public PartStyle? Filled { get; init; }
    public PartStyle? Outline { get; init; }

    /// <summary>The look of <paramref name="kind"/>: its own member laid over <see cref="All"/>. Never null.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value that is no kind.</exception>
    public PartStyle Of(IconButtonKind kind) => PartStyle.Merge(All, kind switch
    {
        IconButtonKind.Standard => Standard,
        IconButtonKind.Tonal => Tonal,
        IconButtonKind.Filled => Filled,
        IconButtonKind.Outline => Outline,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A kind this table has no member for."),
    }) ?? new PartStyle();

    /// <summary>A table with <paramref name="look"/> in every kind's member: how a named style replaces whatever kind it
    /// is drawn in.</summary>
    public static IconButtonStyles Every(PartStyle look) =>
        new() { Standard = look, Tonal = look, Filled = look, Outline = look };

    /// <summary><paramref name="over"/> laid over <paramref name="under"/>, where the nearest layer wins whole, as
    /// <see cref="VariantStyles.Merge"/> has it. Null when both are.</summary>
    public static IconButtonStyles? Merge(IconButtonStyles? under, IconButtonStyles? over) =>
        under is null ? over : over is null ? under : new IconButtonStyles
        {
            All = PartStyle.Merge(under.All, over.All),
            Standard = PartStyle.Layered(under.Standard, over.All, over.Standard),
            Tonal = PartStyle.Layered(under.Tonal, over.All, over.Tonal),
            Filled = PartStyle.Layered(under.Filled, over.All, over.Filled),
            Outline = PartStyle.Layered(under.Outline, over.All, over.Outline),
        };
}
