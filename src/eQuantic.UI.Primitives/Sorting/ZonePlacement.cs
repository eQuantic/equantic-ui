namespace eQuantic.UI.Primitives;

/// <summary>
/// The arithmetic of a carry over a <see cref="DropZone"/>, written ONCE for every realizer (#2117): where in a zone a
/// carried item lands, snapped to the zone's steps and kept inside it, where a key moves it, and which zone of its group
/// the keyboard takes it to. The browser's controller runs its transpiled twin and the Photon host runs this, so the two
/// targets cannot place an item differently. What a realizer does on its own is only what it alone can: read the boxes
/// and the pointer. The pointer's thresholds, the copy's lean and the edge scroll are a sort's, in
/// <see cref="SortPlacement"/>.
/// </summary>
[TwinIsTranspiled]
public static class ZonePlacement
{
    /// <summary>
    /// The furthest an item's start may sit along one axis of a zone: the zone's <paramref name="extent"/> less the
    /// item's <paramref name="size"/>, never below 0, and on an axis with a <paramref name="step"/> the last step that
    /// fits, so an item kept inside the zone still stands on a step.
    /// </summary>
    public static float Furthest(float extent, float size, float step)
    {
        var room = Math.Max(0f, extent - size);
        return step > 0 ? MathF.Floor(room / step) * step : MathF.Floor(room);
    }

    /// <summary>
    /// Where an item's start sits along one axis of a zone, from the start <paramref name="at"/> it was carried to:
    /// snapped to the nearest <paramref name="step"/>, or to a whole pixel on an axis without one, and kept between the
    /// zone's start and <see cref="Furthest"/>.
    /// </summary>
    public static float Snap(float at, float extent, float size, float step) =>
        Math.Max(0f, Math.Min(Nearest(at, step), Furthest(extent, size, step)));

    /// <summary>The step an item's start stands nearest, or the whole pixel on an axis without one, inside the zone or
    /// past its edge.</summary>
    private static float Nearest(float at, float step) =>
        step > 0 ? MathF.Round(at / step) * step : MathF.Round(at);

    /// <summary>
    /// The place a carried item takes in a zone: its top-start corner, carried to (<paramref name="x"/>,
    /// <paramref name="y"/>) from the zone's reading start and top, snapped on each axis by <see cref="Snap"/>.
    /// </summary>
    /// <param name="x">The item's start, from the zone's reading start.</param>
    /// <param name="y">The item's top, from the zone's top.</param>
    /// <param name="item">The item's size.</param>
    /// <param name="zone">The zone's size.</param>
    /// <param name="step">The zone's steps, across and down; 0 on an axis without one.</param>
    public static Point Place(float x, float y, Size item, Size zone, Size step) =>
        new(Snap(x, zone.Width, item.Width, step.Width), Snap(y, zone.Height, item.Height, step.Height));

    /// <summary>
    /// The corner one place of a pointer's carry is told from the next by (#2832): <see cref="Place"/>'s before it is kept
    /// inside the zone. An item held at the zone's edge is still carried, and its pointer with it, so each step it goes
    /// past the edge is a place of its own: the guard is asked and the hover reported again, with the item's place kept
    /// where it is and the pointer where it went. An axis without a step is held at the edge where the zone has a step on the
    /// other one and no room for a second such item on this one: a day stepped by the half hour is one column, and an event
    /// that fills it but for its gutter is asked about once per half hour, however the pointer goes across.
    /// </summary>
    /// <param name="x">The item's start, from the zone's reading start.</param>
    /// <param name="y">The item's top, from the zone's top.</param>
    /// <param name="item">The item's size.</param>
    /// <param name="zone">The zone's size.</param>
    /// <param name="step">The zone's steps, across and down; 0 on an axis without one.</param>
    public static Point Carried(float x, float y, Size item, Size zone, Size step)
    {
        var still = step.Height > 0 && step.Width <= 0 && Furthest(zone.Width, item.Width, 0) < item.Width;
        var level = step.Width > 0 && step.Height <= 0 && Furthest(zone.Height, item.Height, 0) < item.Height;
        return new(still ? Snap(x, zone.Width, item.Width, 0) : Nearest(x, step.Width),
            level ? Snap(y, zone.Height, item.Height, 0) : Nearest(y, step.Height));
    }

    /// <summary>
    /// Where a key moves an item along one axis of its zone: from the step its start <paramref name="at"/> stands
    /// nearest, one <paramref name="step"/> back (<paramref name="direction"/> -1) or on (1). Null when the axis has no
    /// step or the move would leave the zone, the realizer's cue to take the item to the neighbouring zone that way.
    /// </summary>
    public static float? KeyStep(float at, int direction, float extent, float size, float step)
    {
        if (step <= 0) return null;
        var next = MathF.Round(at / step) * step + direction * step;
        // Half a step of slack: a start that stood between two steps still moves to the next one inside.
        if (next < -step / 2 || next > Furthest(extent, size, step) + step / 2) return null;
        return Math.Max(0f, Math.Min(next, Furthest(extent, size, step)));
    }

    /// <summary>
    /// The zone a key takes a carried item to, from the zone at <paramref name="from"/> among <paramref name="zones"/>
    /// (the zones of its group, each box measured from the reading start, so that across is toward the reading end):
    /// the nearest whose centre lies that way, <paramref name="across"/> 1 toward the reading end or -1 toward its
    /// start, or <paramref name="down"/> 1 down or -1 up, preferring one in line with the zone it leaves. -1 when none
    /// lies that way.
    /// </summary>
    public static int Neighbour(IReadOnlyList<Rect> zones, int from, int across, int down)
    {
        if (from < 0 || from >= zones.Count) return -1;
        var leaving = zones[from];
        var fromX = leaving.X + leaving.Width / 2;
        var fromY = leaving.Y + leaving.Height / 2;
        var best = -1;
        var bestScore = 0f;
        for (var i = 0; i < zones.Count; i++)
        {
            if (i == from) continue;
            var zone = zones[i];
            var x = zone.X + zone.Width / 2;
            var y = zone.Y + zone.Height / 2;
            var along = across != 0 ? (x - fromX) * across : (y - fromY) * down;
            if (along <= 0.5f) continue;
            var aside = across != 0 ? Math.Abs(y - fromY) : Math.Abs(x - fromX);
            // A zone out of line counts twice its distance aside: the next day of the same week before the same day of
            // the next.
            var score = along + aside * 2;
            if (best < 0 || score < bestScore)
            {
                best = i;
                bestScore = score;
            }
        }
        return best;
    }
}
