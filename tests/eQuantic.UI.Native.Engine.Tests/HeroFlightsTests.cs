using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Which Heroes of a commit fly, and where one is at a frame's time (#1561): the rules both targets follow, asked of
/// <see cref="HeroFlights"/> alone. <c>HeroFlightConformanceTests</c> holds the browser's twin to the same commits.
/// </summary>
public class HeroFlightsTests
{
    private static readonly Rect Item = new(16, 100, 48, 48);
    private static readonly Rect Header = new(0, 0, 400, 240);

    private static HeroSide Side(string tag, string position, Rect box, int ms = 200, FlightPath? path = null, params object[] within) =>
        new(new Hero(tag, new Text(tag), path: path), position, box, new MotionSpec(ms, Curve.Standard), within);

    private static List<string> Heard(Action act)
    {
        var heard = new List<string>();
        var before = DevelopmentNotices.Sink;
        DevelopmentNotices.Sink = heard.Add;
        try { act(); }
        finally { DevelopmentNotices.Sink = before; }
        return heard;
    }

    [Fact]
    public void ATagThatLeavesAndArrives_FliesBetweenItsTwoBoxes()
    {
        var flights = new HeroFlights();
        var commit = flights.Commit([Side("photo-7", "item", Item)], [Side("photo-7", "header", Header)], reduced: false, 1000);

        var flight = commit.Started.Should().ContainSingle().Subject;
        flights.Live.Should().Equal(flight);
        flight.BoxAt(Header, 1000).Should().Be(Item);
        flight.BoxAt(Header, 1100).Should().Be(Rect.Lerp(Item, Header, Curve.Standard.Ease(0.5f)));
        flight.OpacityAt(1199).Should().Be(0, "the arriving Hero is drawn by its flight alone");

        flights.Advance(reduced: false, 1199).Should().BeEmpty();
        flights.Advance(reduced: false, 1200).Should().Equal(flight);
        flights.Live.Should().BeEmpty();
        flight.OpacityAt(1200).Should().Be(1);
    }

    [Fact]
    public void AFlight_FollowsItsDestination()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: false, 0);

        var moved = new Rect(0, 300, 400, 240);
        flights.Live[0].BoxAt(moved, 150).Should().Be(Rect.Lerp(Item, moved, Curve.Standard.Ease(0.75f)));
        flights.Live[0].BoxAt(moved, 200).Should().Be(moved);
    }

    [Fact]
    public void ThePath_IsReadAtTheEasedProgress()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header, path: FlightPath.Arc)], reduced: false, 0);

        flights.Live[0].BoxAt(Header, 60).Should().Be(FlightPath.Arc.At(Item, Header, Curve.Standard.Ease(0.3f)));
    }

    [Fact]
    public void APathThatThrows_IsSaidOnce_AndTheFlightGoesOnStraight()
    {
        var asked = 0;
        var failures = new List<string>();
        var lost = new FlightPath((begin, _, t) => ++asked > 1 ? throw new InvalidOperationException("no way") : begin);
        var flights = new HeroFlights(error => failures.Add(error.Message));
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header, path: lost)], reduced: false, 0);

        flights.Live[0].BoxAt(Header, 0).Should().Be(Item, "the path still answers");
        foreach (var ms in (int[])[60, 100, 200])
            flights.Live[0].BoxAt(Header, ms).Should().Be(FlightPath.Straight.At(Item, Header, flights.Live[0].ProgressAt(ms)));
        failures.Should().Equal("no way");
        asked.Should().Be(2, "one that failed is asked no more");
    }

    [Fact]
    public void ATagOnOneSideOnly_DoesNotFly()
    {
        var commit = new HeroFlights().Commit([Side("photo-7", "item", Item)], [Side("photo-8", "header", Header)], reduced: false, 0);
        commit.Started.Should().BeEmpty();
    }

    [Theory]
    [InlineData(1, 2, "the screen that arrived")]
    [InlineData(2, 1, "the screen that left")]
    [InlineData(2, 2, "the screen that left and on the one that arrived")]
    public void ATagTwoHeroesShowOnOneSide_DoesNotFly_AndIsSaidOnce(int leaving, int arriving, string where)
    {
        HeroCommit? commit = null;
        var heard = Heard(() => commit = new HeroFlights().Commit(
            [.. Enumerable.Range(0, leaving).Select(i => Side("photo-7", "left " + i, Item))],
            [.. Enumerable.Range(0, arriving).Select(i => Side("photo-7", "arrived " + i, Header))], reduced: false, 0));

        commit!.Started.Should().BeEmpty();
        heard.Should().ContainSingle().Which.Should().Contain("\"photo-7\"").And.Contain("Hero of " + where + ",");
    }

    [Fact]
    public void AHeroThePageDoesNotShow_IsNotCounted()
    {
        HeroCommit? commit = null;
        var heard = Heard(() => commit = new HeroFlights().Commit([Side("a", "item", Item)],
            [Side("a", "the hidden arm", new Rect(0, 0, 0, 0)), Side("a", "the shown arm", Header)], reduced: false, 0));

        commit!.Started.Should().ContainSingle().Which.To.Position.Should().Be("the shown arm");
        heard.Should().BeEmpty();
    }

    [Fact]
    public void AHeroInsideOneThatFlies_IsPartOfItsPicture()
    {
        // The inner one is handed first, as a walk that meets the children before their parent would.
        var commit = new HeroFlights().Commit(
            [Side("photo", "old photo", Item, within: "old card"), Side("card", "old card", Item)],
            [Side("photo", "new photo", Header, within: "new card"), Side("card", "new card", Header)], reduced: false, 0);

        commit.Started.Should().ContainSingle().Which.To.Position.Should().Be("new card");
    }

    [Fact]
    public void AHeroWhoseOuterOneDoesNotFly_FliesOnItsOwn()
    {
        var commit = new HeroFlights().Commit(
            [Side("photo", "old photo", Item, within: "old card"), Side("card", "old card", Item)],
            [Side("photo", "new photo", Header, within: "another card"), Side("another", "another card", Header)], reduced: false, 0);

        commit.Started.Should().ContainSingle().Which.To.Position.Should().Be("new photo");
    }

    [Fact]
    public void AFlightTurnedBack_GoesOnFromWhereItWas()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: false, 0);
        var there = flights.Live[0];

        var back = flights.Commit([Side("a", "header", Header)], [Side("a", "item again", Item)], reduced: false, 100);

        back.Ended.Should().Equal(there);
        flights.Live.Should().Equal(back.Started);
        back.Started[0].BoxAt(Item, 100).Should().Be(there.BoxAt(Header, 100)).And.NotBe(Header);
        back.Started[0].BoxAt(Item, 300).Should().Be(Item);
    }

    [Fact]
    public void AFadeTurnedBack_FliesFromWhereItsHeroStands()
    {
        // A Hero that fades in is drawn at its own place and nowhere on the way to it, whatever the path says.
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: true, 0);

        flights.Commit([Side("a", "header", Header)], [Side("a", "item again", Item)], reduced: false, 50);

        flights.Live.Should().ContainSingle().Which.BoxAt(Item, 50).Should().Be(Header);
    }

    [Fact]
    public void AMotionOfNoDuration_ArrivesAtOnce()
    {
        var flights = new HeroFlights();

        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header, ms: 0)], reduced: false, 0)
            .Started.Should().BeEmpty();
        flights.Live.Should().BeEmpty();
    }

    [Fact]
    public void AFlightWhoseDestinationLeaves_EndsWithTheCommit()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: false, 0);

        flights.Commit([Side("a", "header", Header)], [], reduced: false, 100).Ended.Should().ContainSingle();
        flights.Live.Should().BeEmpty();
    }

    [Fact]
    public void AFlight_GoesOnThroughACommitThatLeavesItsDestination()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: false, 0);

        var other = flights.Commit([Side("b", "one", Item)], [Side("b", "two", Header)], reduced: false, 100);

        other.Ended.Should().BeEmpty();
        flights.Live.Select(flight => flight.To.Node.Tag).Should().Equal("a", "b");
    }

    /// <summary>Both sides may draw the flight, and the one that arrives has the last word, as Flutter's does.</summary>
    [Fact]
    public void TheArrivingHerosShuttle_DrawsTheFlight_ElseTheOneThatLefts()
    {
        Func<HeroShuttle, VisualNode> departed = shuttle => shuttle.From, arriving = shuttle => shuttle.To;
        Func<HeroShuttle, VisualNode>? Drawn(Func<HeroShuttle, VisualNode>? from, Func<HeroShuttle, VisualNode>? to) =>
            new HeroFlights().Commit([Shuttled(from, "item", Item)], [Shuttled(to, "header", Header)], reduced: false, 0).Started[0].Shuttle;
        HeroSide Shuttled(Func<HeroShuttle, VisualNode>? shuttle, string position, Rect box) =>
            new(new Hero("a", new Text("a"), shuttle: shuttle), position, box, Motion.Flight);

        Drawn(departed, arriving).Should().BeSameAs(arriving);
        Drawn(departed, null).Should().BeSameAs(departed);
        Drawn(null, arriving).Should().BeSameAs(arriving);
        Drawn(null, null).Should().BeNull("the default is the arriving Hero's picture");
    }

    [Fact]
    public void ReduceMotion_FadesTheArrivingHeroInItsPlace()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: true, 0);
        var flight = flights.Live[0];

        flight.Fades.Should().BeTrue();
        flight.OpacityAt(0).Should().Be(0);
        flight.OpacityAt(60).Should().BeInRange(0.1, 0.95);
        flights.Advance(reduced: true, Motion.ReducedCrossfadeMs - 1).Should().BeEmpty();
        flights.Advance(reduced: true, Motion.ReducedCrossfadeMs).Should().Equal(flight);
    }

    [Fact]
    public void ReduceMotionTurnedOnInFlight_FadesFromThatFrame()
    {
        var flights = new HeroFlights();
        flights.Commit([Side("a", "item", Item)], [Side("a", "header", Header)], reduced: false, 0);
        var flight = flights.Live[0];

        flights.Advance(reduced: true, 150).Should().BeEmpty();
        flight.Fades.Should().BeTrue();
        flights.Advance(reduced: true, 200).Should().BeEmpty("the fade began at 150, not when the flight did");
        flight.OpacityAt(200).Should().BeInRange(0.01, 0.99);
        flights.Advance(reduced: true, 270).Should().Equal(flight);
    }
}
