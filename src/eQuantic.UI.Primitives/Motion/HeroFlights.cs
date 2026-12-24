namespace eQuantic.UI.Primitives;

/// <summary>
/// Which <see cref="Hero"/>es fly (#1561), decided once for every target. A realizer hands it, for each commit, the
/// Heroes that left the tree and those that arrived in it, and asks it on each frame which flights are over.
/// <list type="bullet">
/// <item>A tag that left and arrived in one commit flies from the box it left to the Hero that arrived. A tag on one side
/// alone does not: that Hero is drawn in place, or is gone.</item>
/// <item>A tag two Heroes show on one side does not fly, and the developer is told so. A Hero with an empty box, one the
/// page holds and does not show, is not counted.</item>
/// <item>A Hero inside one that is flying does not fly on its own: it is part of the outer one's picture.</item>
/// <item>A Hero that keeps its position is on neither side, so it does not fly, wherever its box goes.</item>
/// <item>A flight whose destination leaves ends with that commit. Another Hero of its tag that arrives in it flies on
/// from the box the flight had reached.</item>
/// </list>
/// </summary>
/// <param name="pathFailed">Told what a Hero's path threw, once for its flight, which goes on straight.</param>
[TwinIsTranspiled]
public sealed class HeroFlights(Action<Exception>? pathFailed = null)
{
    private readonly List<HeroFlight> _live = [];

    /// <summary>The flights in progress, in the order they started.</summary>
    public IReadOnlyList<HeroFlight> Live => _live;

    /// <summary>Decides the flights of a commit.</summary>
    /// <param name="departures">The Heroes that left the tree, each with the box it was last drawn at.</param>
    /// <param name="arrivals">The Heroes that arrived in it, each with the box it was laid out at.</param>
    /// <param name="reduced">Whether Reduce Motion is on.</param>
    /// <param name="nowMs">The commit's time on the host's clock, in milliseconds.</param>
    public HeroCommit Commit(IReadOnlyList<HeroSide> departures, IReadOnlyList<HeroSide> arrivals, bool reduced,
        double nowMs)
    {
        ArgumentNullException.ThrowIfNull(departures);
        ArgumentNullException.ThrowIfNull(arrivals);
        var ended = _live.Where(flight => departures.Any(side => ReferenceEquals(side.Position, flight.To.Position))).ToList();
        foreach (var flight in ended) _live.Remove(flight);

        var started = new List<HeroFlight>();
        // The outer Heroes first, so the ones inside them meet the flight they are part of.
        foreach (var to in arrivals.OrderBy(side => side.Within.Count))
        {
            var left = Shown(departures, to.Node.Tag);
            var arrived = Shown(arrivals, to.Node.Tag);
            if (to.Box.IsEmpty || left.Count == 0) continue;
            if (left.Count > 1 || arrived.Count > 1)
            {
                // Once for the tag, whichever of its Heroes the loop meets.
                if (ReferenceEquals(arrived[0], to)) Tell(to.Node.Tag, left.Count > 1, arrived.Count > 1);
                continue;
            }
            if (to.Within.Any(IsDestination)) continue;

            var from = left[0];
            var turned = ended.FirstOrDefault(flight => ReferenceEquals(flight.To.Position, from.Position) && !flight.Fades);
            var start = turned is null ? from.Box : turned.BoxAt(from.Box, nowMs);
            var next = new HeroFlight(from, to, start, reduced, nowMs, pathFailed);
            // A motion of no duration arrives at once: there is no frame to draw it in.
            if (next.IsDone(nowMs)) continue;
            _live.Add(next);
            started.Add(next);
        }
        return new HeroCommit(started, ended);
    }

    /// <summary>What a frame does before it draws: with Reduce Motion on, a flight becomes a fade, and the flights that
    /// are over at <paramref name="nowMs"/> are answered and forgotten.</summary>
    public IReadOnlyList<HeroFlight> Advance(bool reduced, double nowMs)
    {
        if (reduced)
            foreach (var flight in _live) flight.Reduce(nowMs);
        var landed = _live.Where(flight => flight.IsDone(nowMs)).ToList();
        foreach (var flight in landed) _live.Remove(flight);
        return landed;
    }

    /// <summary>The Heroes of one side that show <paramref name="tag"/> in a box.</summary>
    private static List<HeroSide> Shown(IReadOnlyList<HeroSide> sides, string tag) =>
        sides.Where(side => side.Node.Tag == tag && !side.Box.IsEmpty).ToList();

    private bool IsDestination(object position) => _live.Any(flight => ReferenceEquals(flight.To.Position, position));

    private static void Tell(string tag, bool twiceLeaving, bool twiceArriving)
    {
        var where = twiceLeaving && twiceArriving ? "the screen that left and on the one that arrived"
            : twiceLeaving ? "the screen that left" : "the screen that arrived";
        DevelopmentNotices.Say($"The Hero tag \"{tag}\" is on more than one Hero of {where}, so none of them flew. "
            + "A tag names one Hero on a screen.");
    }
}
