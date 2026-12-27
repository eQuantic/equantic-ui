using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The node a sliver that builds a window of its children writes: a column of a spacer for the extent before the first
/// child it builds, the children, and a spacer for the extent after the last, so the view's content keeps the sliver's
/// whole extent whatever is built. A sliver that builds nothing writes one spacer of its whole extent, which is
/// <see cref="Empty"/>. One shape for <see cref="SliverList"/>, <see cref="SliverGrid"/> and
/// <see cref="SliverMainAxisGroup"/>, so a sliver that windows cannot write it differently (#2066).
/// </summary>
internal sealed class SliverWindow
{
    private readonly Column _column = new() { Width = SizeValue.Fill };

    /// <param name="before">The extent before the first child built.</param>
    public SliverWindow(float before) => Pad(before);

    /// <summary>The window of a sliver of <paramref name="extent"/> that builds no child.</summary>
    public static Column Empty(float extent) => new SliverWindow(extent).Close(0);

    /// <summary>Adds a built child after those added before it.</summary>
    public void Add(VisualNode child) => _column.Add(child);

    /// <summary>The column, closed by a spacer of <paramref name="after"/>, the extent after the last child built.</summary>
    public Column Close(float after)
    {
        Pad(after);
        return _column;
    }

    private void Pad(float extent)
    {
        if (extent > 0) _column.Add(Spacer.Fixed(extent));
    }
}
