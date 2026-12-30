namespace eQuantic.UI.Primitives;

/// <summary>
/// A part look per <see cref="SizeVariant"/>, each optional, and <see cref="All"/>, laid UNDER each: what a control's
/// ladder holds to state what each size looks like (#2570), the label's type whole, the icon's size, the shape and what a
/// press changes of it. In the shape <see cref="VariantStyles"/> has for the kinds, one member per value of the enum,
/// under its name. A test holds the record to <see cref="SizeVariant"/>: a size appended later fails there until it has its
/// member.
/// <para>
/// <em>How does Flutter solve it?</em> It does not: a <c>ButtonStyle</c> has no axis for size, so a second size is a second
/// style an app hands to each button. Compose's Material 3 answers a size with five functions its caller wires. Here a
/// size is data in the theme, in the one type every part states its look in.
/// </para>
/// </summary>
public sealed record SizeStyles
{
    /// <summary>What every size's look states first; a size's own member is laid over it.</summary>
    public PartStyle? All { get; init; }

    public PartStyle? Small { get; init; }
    public PartStyle? Medium { get; init; }
    public PartStyle? Large { get; init; }
    public PartStyle? XLarge { get; init; }
    public PartStyle? XSmall { get; init; }

    /// <summary>The look of <paramref name="size"/>: its own member laid over <see cref="All"/>, member by member
    /// (<see cref="PartStyle.Merge"/>). Never null: a size that states nothing is drawn as the component's own.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value that is no size.</exception>
    public PartStyle Of(SizeVariant size) => PartStyle.Merge(All, size switch
    {
        SizeVariant.Small => Small,
        SizeVariant.Medium => Medium,
        SizeVariant.Large => Large,
        SizeVariant.XLarge => XLarge,
        SizeVariant.XSmall => XSmall,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "A size this table has no member for."),
    }) ?? new PartStyle();

    /// <summary>
    /// The look of <paramref name="size"/> read through two tables, <paramref name="over"/> the nearer: what
    /// <c>Merge(under, over).Of(size)</c> reads, with no other size's member merged on the way. Never null, as
    /// <see cref="Of"/> is not.
    /// </summary>
    public static PartStyle LookOf(SizeStyles? under, SizeStyles? over, SizeVariant size)
    {
        var near = over?.Of(size);
        return under is null || ReferenceEquals(under, over)
            ? near ?? new PartStyle()
            : PartStyle.Merge(under.Of(size), near)!;
    }

    /// <summary>
    /// <paramref name="over"/> laid over <paramref name="under"/>, where the NEAREST layer wins whole, as
    /// <see cref="VariantStyles.Merge"/> has it: a size is read from <paramref name="over"/>'s own member, then
    /// <paramref name="over"/>'s <see cref="All"/>, then <paramref name="under"/>'s own member, then
    /// <paramref name="under"/>'s <see cref="All"/>. Merged part look by part look (<see cref="PartStyle.Merge"/>), null
    /// when both are.
    /// </summary>
    public static SizeStyles? Merge(SizeStyles? under, SizeStyles? over) =>
        under is null ? over : over is null ? under : new SizeStyles
        {
            All = PartStyle.Merge(under.All, over.All),
            Small = Layered(under.Small, over.All, over.Small),
            Medium = Layered(under.Medium, over.All, over.Medium),
            Large = Layered(under.Large, over.All, over.Large),
            XLarge = Layered(under.XLarge, over.All, over.XLarge),
            XSmall = Layered(under.XSmall, over.All, over.XSmall),
        };

    /// <summary>A table with every size's member stated by <paramref name="look"/>, and no <see cref="All"/>: how the SDK's
    /// own ladders are written from <see cref="Sizing"/>.</summary>
    internal static SizeStyles Each(Func<SizeVariant, PartStyle> look) => new()
    {
        Small = look(SizeVariant.Small),
        Medium = look(SizeVariant.Medium),
        Large = look(SizeVariant.Large),
        XLarge = look(SizeVariant.XLarge),
        XSmall = look(SizeVariant.XSmall),
    };

    /// <summary>The step of the theme's shape scale the SDK's own controls take at <paramref name="size"/>: its medium one,
    /// its large one at the extra large, and its small one on a box 24 high, where the medium would draw nearly a pill.</summary>
    internal static ShapeScale CornerStep(SizeVariant size) => size switch
    {
        SizeVariant.XSmall => ShapeScale.Small,
        SizeVariant.Small => ShapeScale.Medium,
        SizeVariant.Medium => ShapeScale.Medium,
        SizeVariant.Large => ShapeScale.Medium,
        SizeVariant.XLarge => ShapeScale.Large,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "A size the SDK's ladder has no corner for."),
    };

    /// <summary>One size's member after the merge, as <see cref="VariantStyles"/> lays one kind's: read with the merged
    /// <see cref="All"/> beneath it, the look is the four layers laid in order.</summary>
    private static PartStyle? Layered(PartStyle? beneath, PartStyle? overAll, PartStyle? overOwn) =>
        PartStyle.Merge(beneath is null ? null : PartStyle.Merge(beneath, overAll), overOwn);
}
