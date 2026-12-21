namespace eQuantic.UI.Primitives;

/// <summary>
/// A part look per <see cref="Variant"/>, each optional, and <see cref="All"/>, laid UNDER each: what a family's slot holds
/// to state its kinds as recipes (#2568). A button's ten variants, a chip's, a badge's: the theme states what a kind IS as
/// data, and the component decides nothing by the variant it is drawn in. In the shape <see cref="SizeLadder"/> has, one
/// member per value of the enum, under its name. A test holds the record to <see cref="Variant"/>: a variant appended later
/// fails there until it has its member.
/// </summary>
public sealed record VariantStyles
{
    /// <summary>What every variant's look states first; a variant's own member is laid over it.</summary>
    public PartStyle? All { get; init; }

    public PartStyle? Primary { get; init; }
    public PartStyle? Secondary { get; init; }
    public PartStyle? Destructive { get; init; }
    public PartStyle? Outline { get; init; }
    public PartStyle? Ghost { get; init; }
    public PartStyle? Link { get; init; }
    public PartStyle? Success { get; init; }
    public PartStyle? Warning { get; init; }
    public PartStyle? Info { get; init; }
    public PartStyle? Tertiary { get; init; }

    /// <summary>The look of <paramref name="variant"/>: its own member laid over <see cref="All"/>, member by member
    /// (<see cref="PartStyle.Merge"/>). Never null: a variant that states nothing is drawn as the component's own.</summary>
    public PartStyle Of(Variant variant) => PartStyle.Merge(All, variant switch
    {
        Variant.Primary => Primary,
        Variant.Secondary => Secondary,
        Variant.Destructive => Destructive,
        Variant.Outline => Outline,
        Variant.Ghost => Ghost,
        Variant.Link => Link,
        Variant.Success => Success,
        Variant.Warning => Warning,
        Variant.Info => Info,
        Variant.Tertiary => Tertiary,
        _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, "A variant this table has no member for."),
    }) ?? new PartStyle();

    /// <summary>A table with <paramref name="look"/> in every variant's member: how a named kind replaces whatever variant it
    /// is drawn in, handed to one control as its style.</summary>
    public static VariantStyles Every(PartStyle look) => new()
    {
        Primary = look,
        Secondary = look,
        Destructive = look,
        Outline = look,
        Ghost = look,
        Link = look,
        Success = look,
        Warning = look,
        Info = look,
        Tertiary = look,
    };

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s, each part look merged in turn
    /// (<see cref="PartStyle.Merge"/>). Null when both are.
    /// </summary>
    public static VariantStyles? Merge(VariantStyles? under, VariantStyles? over) =>
        under is null ? over : over is null ? under : new VariantStyles
        {
            All = PartStyle.Merge(under.All, over.All),
            Primary = PartStyle.Merge(under.Primary, over.Primary),
            Secondary = PartStyle.Merge(under.Secondary, over.Secondary),
            Destructive = PartStyle.Merge(under.Destructive, over.Destructive),
            Outline = PartStyle.Merge(under.Outline, over.Outline),
            Ghost = PartStyle.Merge(under.Ghost, over.Ghost),
            Link = PartStyle.Merge(under.Link, over.Link),
            Success = PartStyle.Merge(under.Success, over.Success),
            Warning = PartStyle.Merge(under.Warning, over.Warning),
            Info = PartStyle.Merge(under.Info, over.Info),
            Tertiary = PartStyle.Merge(under.Tertiary, over.Tertiary),
        };
}
