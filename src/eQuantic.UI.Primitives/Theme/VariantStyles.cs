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

    /// <summary>
    /// The look of <paramref name="variant"/> read through two tables, <paramref name="over"/> the nearer: what
    /// <c>Merge(under, over).Of(variant)</c> reads, with no other variant's member merged on the way. A component draws one
    /// variant at each build, so this is what it reads. Never null, as <see cref="Of"/> is not.
    /// </summary>
    public static PartStyle LookOf(VariantStyles? under, VariantStyles? over, Variant variant)
    {
        var near = over?.Of(variant);
        return under is null || ReferenceEquals(under, over)
            ? near ?? new PartStyle()
            : PartStyle.Merge(under.Of(variant), near)!;
    }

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
    /// <paramref name="over"/> laid over <paramref name="under"/>, where the NEAREST layer wins whole: a variant is read
    /// from <paramref name="over"/>'s own member, then <paramref name="over"/>'s <see cref="All"/>, then
    /// <paramref name="under"/>'s own member, then <paramref name="under"/>'s <see cref="All"/>. So a layer that states a
    /// member for every variant in <see cref="All"/> beats what a layer beneath it states for one variant: a theme that sets
    /// every kind's padding is not undone by the padding a recipe of the SDK states for its link. Merged part look by part
    /// look (<see cref="PartStyle.Merge"/>), null when both are.
    /// </summary>
    public static VariantStyles? Merge(VariantStyles? under, VariantStyles? over) =>
        under is null ? over : over is null ? under : new VariantStyles
        {
            All = PartStyle.Merge(under.All, over.All),
            Primary = Layered(under.Primary, over.All, over.Primary),
            Secondary = Layered(under.Secondary, over.All, over.Secondary),
            Destructive = Layered(under.Destructive, over.All, over.Destructive),
            Outline = Layered(under.Outline, over.All, over.Outline),
            Ghost = Layered(under.Ghost, over.All, over.Ghost),
            Link = Layered(under.Link, over.All, over.Link),
            Success = Layered(under.Success, over.All, over.Success),
            Warning = Layered(under.Warning, over.All, over.Warning),
            Info = Layered(under.Info, over.All, over.Info),
            Tertiary = Layered(under.Tertiary, over.All, over.Tertiary),
        };

    /// <summary>
    /// One variant's member after the merge: what the layer beneath states for it, then what the layer over states for every
    /// variant, then what that layer states for it. Read with the merged <see cref="All"/> beneath it, the look is the same
    /// as the four layers laid in order. Where the layer beneath states nothing for the variant, the layer over's own member
    /// stands, its <see cref="All"/> reaching the variant through the merged one.
    /// </summary>
    private static PartStyle? Layered(PartStyle? beneath, PartStyle? overAll, PartStyle? overOwn) =>
        PartStyle.Merge(beneath is null ? null : PartStyle.Merge(beneath, overAll), overOwn);
}
