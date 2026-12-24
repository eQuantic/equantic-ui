using eQuantic.UI.Primitives;

namespace eQuantic.UI;

/// <summary>
/// A gradient's line between two points that runs along one axis of its box (#2528), which CSS states as the side it
/// runs toward and stops moved along it. A line on a diagonal has no such form: the angle that joins its points depends
/// on the box's shape.
/// </summary>
internal static class AxisLine
{
    /// <summary>Whether <paramref name="line"/> joins two points along one axis.</summary>
    public static bool Is(GradientLine line) =>
        line.Kind == GradientLineKind.Between && (line.Start.X == line.End.X || line.Start.Y == line.End.Y);

    /// <summary>Where a stop <paramref name="offset"/> of the way along <paramref name="line"/> stands, as a fraction of
    /// the box measured toward the side the line runs to.</summary>
    public static float At(GradientLine line, float offset)
    {
        var (start, end) = line.Start.Y == line.End.Y ? (line.Start.X, line.End.X) : (line.Start.Y, line.End.Y);
        // Toward the left or the top, CSS measures from the far edge.
        if (end < start) (start, end) = (1 - start, 1 - end);
        return start + offset * (end - start);
    }
}
