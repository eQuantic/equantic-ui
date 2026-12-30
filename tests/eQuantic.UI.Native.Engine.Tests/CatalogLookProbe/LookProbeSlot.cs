using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>
/// THE SLOT RECORD OF THE CENSUS'S OWN COMPONENTS (#2567): a record a theme carries in its values, with a member for each case
/// the census must tell apart. <see cref="Dead"/> is read by no component.
/// </summary>
internal sealed record LookProbeSlot
{
    /// <summary>The role of a title: read by <see cref="ReadsItsSlot"/>.</summary>
    public TypeRole? TitleRole { get; init; }

    /// <summary>A distance: read by most of the probe's components, with the SDK's own number as the fallback.</summary>
    public float? Gap { get; init; }

    /// <summary>A member no component reads.</summary>
    public float? Dead { get; init; }

    /// <summary>The width of an outline: read by the outline variant of <see cref="ReadsInOneVariantOnly"/> alone.</summary>
    public float? OutlineWidth { get; init; }

    /// <summary>The colour of a separator: read by <see cref="ReadsFromTheSecondItem"/>, between two items and never before the first.</summary>
    public ColorToken? SeparatorColor { get; init; }

    /// <summary>A size a component adds half a point to before it hands it to an <see cref="Icon"/>: no value it could be moved to is one
    /// of the four the component draws, so it refuses every one of them.</summary>
    public float? StrictSize { get; init; }

    /// <summary>The size of an icon: a component that draws four sizes hands it to an <see cref="Icon"/> and refuses every other.</summary>
    public float? IconSize { get; init; }

    /// <summary>The padding of a row of one line: read by <see cref="ReadsAtAnIntegersDefault"/>, only while an integer it may go
    /// without is at its default.</summary>
    public float? OneLinePadding { get; init; }

    /// <summary>A distance a component clamps to a floor, so some of the values the census moves it to change nothing.</summary>
    public float? Clamped { get; init; }

    /// <summary>A distance <see cref="TakesOneFromAnother"/> adds.</summary>
    public float? Added { get; init; }

    /// <summary>A distance <see cref="TakesOneFromAnother"/> takes off <see cref="Added"/>.</summary>
    public float? TakenOff { get; init; }

    /// <summary>A table no component reads: none of its leaves moves anything.</summary>
    public DensityLadder? Unread { get; init; }

    /// <summary>A table <see cref="ReadsOneRung"/> reads one rung of: one of its sides holds a rung that moves, the other none.</summary>
    public DensityLadder? Rungs { get; init; }
}
