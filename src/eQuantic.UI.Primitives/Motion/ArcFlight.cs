namespace eQuantic.UI.Primitives;

/// <summary>
/// <see cref="FlightPath.Arc"/>'s rule, Flutter's <c>MaterialRectArcTween</c> (<c>material/arc.dart</c>) written again:
/// the two corners of the diagonal that points where the box is going each travel along a circle, and the box is what
/// they span. The numbers are double, as Dart's are, and each of the answer's four is rounded to a single once.
/// </summary>
[TwinIsTranspiled]
internal static class ArcFlight
{
    /// <summary>How close to an axis a corner's way is before it goes straight, in points.</summary>
    private const double OnAxis = 2;

    public static Rect At(Rect begin, Rect end, double t)
    {
        if (t == 0) return begin;
        if (t == 1) return end;

        double left = begin.X, top = begin.Y, right = left + begin.Width, bottom = top + begin.Height;
        double endLeft = end.X, endTop = end.Y, endRight = endLeft + end.Width, endBottom = endTop + end.Height;

        // Flutter takes the diagonal, of the two and in both directions, with the longest shadow on the way between the
        // centres. That is the one that falls as the way falls: from the top left when it goes down to the right or up
        // to the left, and on an axis, where both are as long, the one Flutter lists first.
        var across = endLeft + endRight - left - right;
        var down = endTop + endBottom - top - bottom;
        var falls = across * down >= 0;

        var a = Along(left, falls ? top : bottom, endLeft, falls ? endTop : endBottom, t);
        var b = Along(right, falls ? bottom : top, endRight, falls ? endBottom : endTop, t);
        return new Rect((float)Math.Min(a.X, b.X), (float)Math.Min(a.Y, b.Y),
            (float)Math.Abs(b.X - a.X), (float)Math.Abs(b.Y - a.Y));
    }

    /// <summary>Where a corner is on the circle through its start and its end (Flutter's <c>MaterialPointArcTween</c>):
    /// one centred on the end's row when it moves more down than across, and on the start's column when it moves more
    /// across.</summary>
    private static (double X, double Y) Along(double fromX, double fromY, double toX, double toY, double t)
    {
        var dx = toX - fromX;
        var dy = toY - fromY;
        var across = Math.Abs(dx);
        var down = Math.Abs(dy);
        if (across <= OnAxis || down <= OnAxis) return (fromX + dx * t, fromY + dy * t);

        var distance = Math.Sqrt(dx * dx + dy * dy);
        var rightward = dx > 0 ? 1 : -1;
        var downward = dy > 0 ? 1 : -1;
        var steep = across < down;
        var radius = distance * distance / (steep ? across : down) / 2;
        var sweep = 2 * Math.Asin(distance / (2 * radius));

        double centerX, centerY, start, finish;
        if (steep)
        {
            centerX = toX - radius * rightward;
            centerY = toY;
            finish = dx > 0 ? 0 : Math.PI;
            start = finish - sweep * rightward * downward;
        }
        else
        {
            centerX = fromX;
            centerY = fromY + radius * downward;
            start = -Math.PI / 2 * downward;
            finish = start + sweep * rightward * downward;
        }

        var angle = start + (finish - start) * t;
        return (centerX + Math.Cos(angle) * radius, centerY + Math.Sin(angle) * radius);
    }
}
