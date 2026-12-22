using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> reads of the view it is in, handed beside its <see cref="SliverConstraints"/> to every
/// <see cref="Sliver.Layout"/> and <see cref="Sliver.Build"/>: what a Flutter sliver reads from its <c>BuildContext</c>
/// (its <c>SliverAppBar</c> reads <c>Theme.of(context)</c> and bakes the extents into its delegate). A sliver's geometry
/// can depend on it, a bar's toolbar height being the theme's, so the view lays out with the same one it builds with.
/// <para>
/// The theme is ambient and the same for every sliver of a view, which is why it is not a member of the constraints:
/// those are geometric and computed from each sliver's position, and the theme in them would join its equality. It is the
/// place for the text direction and the text scale when a sliver needs them.
/// </para>
/// <para>
/// What is the sliver's own is its place in the view, which is where the view keeps the measurement of a box
/// (<see cref="MeasuredExtent"/>, <see cref="Measure"/>, #2067). A sliver that holds other slivers hands each its own
/// context, <see cref="At"/>.
/// </para>
/// </summary>
/// <param name="Theme">The theme the view builds in.</param>
public sealed record SliverContext(IAppTheme Theme)
{
    /// <summary>What the view remembers of its boxes, or null with no view around the sliver.</summary>
    internal SliverExtents? Extents { get; init; }

    /// <summary>Where this sliver stands: the places of the groups around it and its own in its parent.</summary>
    internal string Place { get; init; } = "";

    /// <summary>
    /// The height the box this sliver holds was last laid out at, 0 when it never was measured, or with no view around
    /// it. It also records that the box now stands where <paramref name="constraints"/> say, which is what the view reads
    /// to hold what is being read when the box resizes above the offset. So a sliver asks it on every
    /// <see cref="Sliver.Layout"/>, with the constraints it was handed, and never keeps the answer.
    /// </summary>
    public float MeasuredExtent(SliverConstraints constraints) => Extents?.Ask(Place, constraints) ?? 0;

    /// <summary>
    /// The node that measures <paramref name="child"/> for this sliver: a <see cref="Measured"/> around it, keyed as it
    /// is, or by this sliver's place when it has no key, whose report the view keeps at that place. One box for each place:
    /// a sliver that holds two hands each its own context (<see cref="At"/>).
    /// </summary>
    /// <exception cref="InvalidOperationException">A second box measured at this place in one build.</exception>
    public VisualNode Measure(VisualNode child) =>
        Extents is null ? new Measured(child, _ => { }) { Key = child.Key } : Extents.Measure(Place, child);

    /// <summary>
    /// The context of the sliver a group holds at <paramref name="index"/>: the same view, at that sliver's place. A group
    /// of the app's own hands it to the sliver's <see cref="Sliver.Layout"/> and to its <see cref="Sliver.Build"/>, so the
    /// boxes in it keep a measurement each. A box keeps its own by its key, wherever its siblings move it.
    /// </summary>
    public SliverContext At(int index, Sliver sliver) =>
        Extents is null ? this : this with { Place = Extents.PlaceOf(Place, index, sliver.PlaceKey) };
}
