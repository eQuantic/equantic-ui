using System.Collections.Generic;

namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> answers for its <see cref="SliverConstraints"/> (Flutter's <c>SliverGeometry</c>, #2065):
/// the extent it occupies along the scroll axis, the part of it in view, and the range of its children it builds, from
/// <see cref="FirstBuilt"/> to <see cref="LastBuilt"/>, an empty range when it builds none. The range is ours: a scroll
/// that moves no sliver's range builds nothing, as the view builds in its build pass rather than in layout.
/// <para>
/// <see cref="MaxScrollObstructionExtent"/> is Flutter's: how much of the viewport's start the sliver keeps covered
/// however far the view scrolls, which a pinned header answers with its minimum extent. The view adds it to the
/// <see cref="SliverConstraints.Overlap"/> of the slivers after it.
/// </para>
/// <para>
/// <see cref="Inner"/> is the geometries of the slivers a group laid out, in order, or null for a sliver that is not
/// one or that built nothing. Equality of a record compares a list by reference, so two geometries with the same
/// children are not equal; what the view asks is whether a built range moved, which
/// <see cref="BuildsTheSameAs"/> answers by walking them.
/// </para>
/// </summary>
public sealed record SliverGeometry(
    float ScrollExtent,
    float PaintExtent,
    int FirstBuilt = 0,
    int LastBuilt = -1,
    float MaxScrollObstructionExtent = 0,
    IReadOnlyList<SliverGeometry>? Inner = null)
{
    /// <summary>Whether <paramref name="other"/> builds the same children as this one, and so does every geometry inside
    /// either: the question the view puts to decide it builds again.</summary>
    internal bool BuildsTheSameAs(SliverGeometry other)
    {
        if (FirstBuilt != other.FirstBuilt || LastBuilt != other.LastBuilt) return false;
        var mine = Inner?.Count ?? 0;
        if (mine != (other.Inner?.Count ?? 0)) return false;
        for (var i = 0; i < mine; i++)
            if (!Inner![i].BuildsTheSameAs(other.Inner![i])) return false;
        return true;
    }
}
