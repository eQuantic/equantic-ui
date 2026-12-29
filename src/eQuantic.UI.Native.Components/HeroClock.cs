using System.Runtime.ExceptionServices;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The flights of a host's Heroes (#1561), over its frames. A frame builds and draws its tree, and the Heroes that left it
/// and those that arrived in it are its commit: <see cref="HeroFlights"/>, the one the browser runs too, says which fly.
/// Each one's place is then drawn over again as its flight has it, and what flies is drawn over everything else.
/// <para>
/// The decision waits for the end of the frame because a Hero may leave as late as that: one in a layer the frame did not
/// show is taken out when the frame's tree ends.
/// </para>
/// </summary>
public sealed class HeroClock
{
    private readonly ComponentBoundary _boundary;
    private HeroFlights _flights;
    private readonly Dictionary<HeroFlight, HeroShow> _shows = [];
    private readonly List<HeroState> _left = [];
    private readonly List<HeroState> _arrived = [];
    private ComponentContext? _components;
    private int _frame;

    /// <param name="boundary">The window's error boundary, which the components a Hero's builder answers build through,
    /// and which hears of a path that throws as it does of them.</param>
    public HeroClock(ComponentBoundary boundary)
    {
        _boundary = boundary;
        _flights = new HeroFlights(PathFailed);
    }

    /// <summary>Whether a flight is in progress: the host keeps the frames coming while one is.</summary>
    public bool AnyActive => _flights.Live.Count > 0;

    /// <summary>Starts a frame: the flights that are over at <paramref name="nowMs"/> are forgotten, so their Heroes are
    /// drawn in place.</summary>
    internal void BeginFrame(bool reduced, double nowMs)
    {
        _frame++;
        if (AnyActive) End(_flights.Advance(reduced, nowMs));
    }

    /// <summary>The paint walk drew a Hero, from <paramref name="place"/> on.</summary>
    internal void Drew(HeroState hero, Hero node, in EmitState s, DrawingPlace place)
    {
        if (hero.Clock is null)
        {
            hero.Clock = this;
            hero.Position = s.Node.Element!;
            _arrived.Add(hero);
        }
        hero.Node = node;
        hero.Drawn = s;
        hero.Look = s.Press.Look;
        hero.Box = s.Input.Locate(s.Node.Bounds).Bounds;
        hero.Place = place;
        hero.End = s.Builder.CommandCount;
        hero.Frame = _frame;
    }

    /// <summary>A Hero's position left the tree.</summary>
    internal void Left(HeroState hero) => _left.Add(hero);

    /// <summary>The frame's tree is drawn and has ended: decides the flights of its commit, and draws the place of every
    /// Hero a flight goes to as the flight has it.</summary>
    internal void Commit(DisplayListBuilder frame, LayoutContext layout, MotionScope motion, double nowMs)
    {
        _components = layout.Components;
        if (_left.Count > 0 || _arrived.Count > 0) Decide(motion, nowMs);
        if (!AnyActive) return;
        // From the last place to the first: drawing one over again moves what was drawn after it, and nothing before it.
        foreach (var show in Drawn().OrderByDescending(show => show.To.Place.Index))
            show.DrawPlace(frame, layout.Apart(), nowMs);
    }

    /// <summary>Draws what flies, in the order the flights started, over all the frame drew.</summary>
    internal void DrawFlights(DisplayListBuilder frame, LayoutContext layout, double nowMs)
    {
        if (!AnyActive) return;
        foreach (var show in Drawn()) show.DrawShuttle(frame, layout.Apart(), nowMs);
    }

    /// <summary>The host's tree is taken down, and every flight with it.</summary>
    internal void Clear()
    {
        foreach (var show in _shows.Values) show.Dispose();
        _shows.Clear();
        _flights = new HeroFlights(PathFailed);
        _left.Clear();
        _arrived.Clear();
    }

    /// <summary>What draws each flight whose Hero this frame drew.</summary>
    private IEnumerable<HeroShow> Drawn() =>
        _flights.Live.Select(flight => _shows[flight]).Where(show => show.To.Frame == _frame);

    private void Decide(MotionScope motion, double nowMs)
    {
        var commit = _flights.Commit([.. _left.Select(LeavingSide)], [.. _arrived.Select(ArrivingSide)], motion.Reduced, nowMs);
        End(commit.Ended);
        var flown = new List<(int From, int End)>();
        foreach (var flight in commit.Started)
        {
            var from = _left.First(hero => ReferenceEquals(hero.Position, flight.From.Position));
            var to = _arrived.First(hero => ReferenceEquals(hero.Position, flight.To.Position));
            _shows.Add(flight, new HeroShow(flight, from, to, _boundary));
            if (!flight.Fades) flown.Add((from.Place.Index, from.End));
        }
        // A layer that plays its exit draws again what it held, and the Hero that flies out of it is in flight.
        if (flown.Count > 0) motion.Presences?.LeaveOut(flown);
        _left.Clear();
        _arrived.Clear();
    }

    private void PathFailed(Exception error) =>
        _boundary.BuildContained(new HeroBuilt(() =>
        {
            ExceptionDispatchInfo.Throw(error);
            return null!;
        }), _components!);

    private void End(IReadOnlyList<HeroFlight> flights)
    {
        foreach (var flight in flights)
            if (_shows.Remove(flight, out var show)) show.Dispose();
    }

    /// <summary>One that left, with the box the last frame drew it at, or none when that frame did not draw it.</summary>
    private HeroSide LeavingSide(HeroState hero) =>
        new(hero.Node, hero.Position, hero.Frame >= _frame - 1 ? hero.Box : default, MotionOf(hero));

    private static HeroSide ArrivingSide(HeroState hero) =>
        new(hero.Node, hero.Position, hero.Box, MotionOf(hero), Around(hero.Position));

    private static MotionSpec MotionOf(HeroState hero) => hero.Node.Motion ?? hero.Drawn.Section.MotionRoles.Flight;

    /// <summary>The positions of the Heroes a position is inside.</summary>
    private static List<object> Around(Element position)
    {
        var heroes = new List<object>();
        for (var above = position.Parent; above is not null; above = above.Parent)
            if (above.Configuration is Hero) heroes.Add(above);
        return heroes;
    }
}
