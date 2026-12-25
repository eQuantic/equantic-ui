using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A Hero flies the same way in .NET and in the browser (#1561): which Heroes of a commit fly (<c>HeroFlights</c>), where
/// one is at a frame's time (<c>HeroFlight</c>) and the path its box follows (<c>FlightPath</c>, <c>Rect.Lerp</c>) are
/// written once in the vocabulary, and the runtime carries their transpiled twins. Photon draws the .NET box and the page
/// the twin's, so each case compares them to the last digit. What the answers ARE is <c>HeroFlightsTests</c>' and
/// <c>FlightPathTests</c>' to say, on the same commits.
/// <para>A position is a string literal here, one object on both sides, since the rules compare it by reference and a boxed
/// number is another object each time .NET boxes it.</para>
/// </summary>
[Collection(DevelopmentNoticesCollection.Name)]
public class HeroFlightConformanceTests
{
    private const string App = """
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        public static class Flights
        {
            public static readonly Rect Item = new(16, 100, 48, 48);
            public static readonly Rect Header = new(0, 0, 400, 240);

            public static string Of(Rect box) => box.X + "," + box.Y + "," + box.Width + "," + box.Height;

            public static HeroSide Side(string tag, object position, Rect box, double ms = 200, FlightPath? path = null,
                IReadOnlyList<object>? within = null) =>
                new(new Hero(tag, new Text(tag), path: path), position, box, new MotionSpec((int)ms, Curve.Standard), within);

            public static string Say(HeroCommit commit) =>
                "started " + string.Join(" ", commit.Started.Select(flight => flight.From.Position + ">" + flight.To.Position + "@" + Of(flight.Start)))
                + " ended " + string.Join(" ", commit.Ended.Select(flight => flight.To.Position));

            public static List<string> Heard(System.Action act)
            {
                var heard = new List<string>();
                DevelopmentNotices.Sink = notice => heard.Add(notice);
                act();
                DevelopmentNotices.Sink = null;
                return heard.Where(notice => notice.Contains("Hero tag")).ToList();
            }
        }
        """;

    private static readonly (string Name, string Statements)[] Paths =
    [
        ("a lerp rounds each operation to a single",
            "return Rect.Lerp(new Rect(656.125f, 0, 0, 0), new Rect(1487.5f, 0, 0, 0), 0.638233662f).X;"),
        ("a lerp at its ends and past them",
            "var a = Flights.Item; var b = Flights.Header;"
            + " return Flights.Of(Rect.Lerp(a, b, 0)) + \"|\" + Flights.Of(Rect.Lerp(a, b, 1)) + \"|\" + Flights.Of(Rect.Lerp(a, b, 1.25f));"),
        ("a straight path",
            "return Flights.Of(FlightPath.Straight.At(new Rect(16, 400, 48, 48), new Rect(200, 40, 160, 120), 0.5));"),
        ("an arc, up to the right",
            "return Flights.Of(FlightPath.Arc.At(new Rect(16, 400, 48, 48), new Rect(200, 40, 160, 120), 0.5));"),
        ("an arc, down to the left",
            "return Flights.Of(FlightPath.Arc.At(new Rect(300, 40, 60, 90), new Rect(10, 500, 120, 80), 0.25))"
            + " + \"|\" + Flights.Of(FlightPath.Arc.At(new Rect(300, 40, 60, 90), new Rect(10, 500, 120, 80), 0.9));"),
        ("an arc, down to the right",
            "return Flights.Of(FlightPath.Arc.At(new Rect(16, 100, 48, 48), new Rect(120, 300, 400, 240), 0.5));"),
        ("an arc whose corner stays on an axis",
            "return Flights.Of(FlightPath.Arc.At(new Rect(16, 100, 48, 48), new Rect(16, 300, 200, 120), 0.5));"),
        ("an arc that grows around its centre",
            "return Flights.Of(FlightPath.Arc.At(new Rect(100, 100, 40, 40), new Rect(80, 80, 80, 80), 0.5));"),
        ("an arc at its ends, and past them for a curve that overshoots",
            "var a = Flights.Item; var b = Flights.Header; return Flights.Of(FlightPath.Arc.At(a, b, 0))"
            + " + \"|\" + Flights.Of(FlightPath.Arc.At(a, b, 1)) + \"|\" + Flights.Of(FlightPath.Arc.At(a, b, 1.1));"),
        ("a path an app writes",
            "var drop = new FlightPath((begin, end, t) => new Rect(end.X, begin.Y, end.Width, end.Height));"
            + " return Flights.Of(drop.At(Flights.Item, Flights.Header, 0.5));"),
        ("a path is the one it was",
            "return ReferenceEquals(FlightPath.Arc, FlightPath.Arc) + \"|\" + ReferenceEquals(FlightPath.Arc, FlightPath.Straight);"),
    ];

    private static readonly (string Name, string Statements)[] Commits =
    [
        ("a picture from a list to its detail",
            "var flights = new HeroFlights(); var commit = flights.Commit([Flights.Side(\"photo-7\", \"item\", Flights.Item)],"
            + " [Flights.Side(\"photo-7\", \"header\", Flights.Header)], false, 1000); var flight = flights.Live[0];"
            + " return Flights.Say(commit) + \"|\" + Flights.Of(flight.BoxAt(Flights.Header, 1000)) + \"|\" + Flights.Of(flight.BoxAt(Flights.Header, 1100))"
            + " + \"|\" + flight.ProgressAt(1100) + \"|\" + flight.OpacityAt(1100) + \"|\" + flights.Advance(false, 1100).Count"
            + " + \"|\" + flights.Advance(false, 1200).Count + \"|\" + flights.Live.Count + \"|\" + flight.OpacityAt(1200);"),
        ("the destination moves in flight",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header)], false, 0);"
            + " return Flights.Of(flights.Live[0].BoxAt(new Rect(0, 300, 400, 240), 150));"),
        ("on the arriving Hero's own path",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)],"
            + " [Flights.Side(\"a\", \"2\", Flights.Header, path: FlightPath.Arc)], false, 0); return Flights.Of(flights.Live[0].BoxAt(Flights.Header, 60));"),
        ("a tag on one side only",
            "return Flights.Say(new HeroFlights().Commit([Flights.Side(\"photo-7\", \"1\", Flights.Item)], [Flights.Side(\"photo-8\", \"2\", Flights.Header)], false, 0));"),
        ("a tag shown twice on the side that arrives",
            "var said = \"\"; var heard = Flights.Heard(() => said = Flights.Say(new HeroFlights().Commit([Flights.Side(\"a\", \"1\", Flights.Item)],"
            + " [Flights.Side(\"a\", \"2\", Flights.Header), Flights.Side(\"a\", \"3\", Flights.Item)], false, 0))); return said + \"|\" + string.Join(\"/\", heard);"),
        ("a tag shown twice on the side that leaves, and on both",
            "var heard = Flights.Heard(() => { new HeroFlights().Commit([Flights.Side(\"a\", \"1\", Flights.Item), Flights.Side(\"a\", \"2\", Flights.Item)],"
            + " [Flights.Side(\"a\", \"3\", Flights.Header)], false, 0); new HeroFlights().Commit([Flights.Side(\"b\", \"1\", Flights.Item), Flights.Side(\"b\", \"2\", Flights.Item)],"
            + " [Flights.Side(\"b\", \"3\", Flights.Header), Flights.Side(\"b\", \"4\", Flights.Header)], false, 0); }); return string.Join(\"/\", heard);"),
        ("a Hero with an empty box is not counted",
            "var said = \"\"; var heard = Flights.Heard(() => said = Flights.Say(new HeroFlights().Commit([Flights.Side(\"a\", \"1\", Flights.Item)],"
            + " [Flights.Side(\"a\", \"2\", new Rect(0, 0, 0, 0)), Flights.Side(\"a\", \"3\", Flights.Header)], false, 0))); return said + \"|\" + heard.Count;"),
        ("a photo inside a card that flies",
            "return Flights.Say(new HeroFlights().Commit([Flights.Side(\"card\", \"1\", Flights.Item), Flights.Side(\"photo\", \"2\", Flights.Item, within: [\"1\"])],"
            + " [Flights.Side(\"photo\", \"4\", Flights.Header, within: [\"3\"]), Flights.Side(\"card\", \"3\", Flights.Header)], false, 0));"),
        ("a photo whose card does not fly",
            "return Flights.Say(new HeroFlights().Commit([Flights.Side(\"card\", \"1\", Flights.Item), Flights.Side(\"photo\", \"2\", Flights.Item, within: [\"1\"])],"
            + " [Flights.Side(\"photo\", \"4\", Flights.Header)], false, 0));"),
        ("a photo that arrives inside a card already flying",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"card\", \"1\", Flights.Item)], [Flights.Side(\"card\", \"3\", Flights.Header)], false, 0);"
            + " return Flights.Say(flights.Commit([Flights.Side(\"photo\", \"2\", Flights.Item)], [Flights.Side(\"photo\", \"4\", Flights.Header, within: [\"3\"])], false, 50));"),
        ("a flight turned back half way",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"item\", Flights.Item)], [Flights.Side(\"a\", \"header\", Flights.Header)], false, 0);"
            + " var back = flights.Commit([Flights.Side(\"a\", \"header\", Flights.Header)], [Flights.Side(\"a\", \"item again\", Flights.Item)], false, 100);"
            + " return Flights.Say(back) + \"|\" + flights.Live.Count + \"|\" + Flights.Of(flights.Live[0].BoxAt(Flights.Item, 100))"
            + " + \"|\" + Flights.Of(flights.Live[0].BoxAt(Flights.Item, 200));"),
        ("a flight whose destination leaves for good",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header)], false, 0);"
            + " return Flights.Say(flights.Commit([Flights.Side(\"a\", \"2\", Flights.Header)], [], false, 100)) + \"|\" + flights.Live.Count;"),
        ("Reduce Motion from the start",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header)], true, 0);"
            + " var flight = flights.Live[0]; return flight.Fades + \"|\" + flight.OpacityAt(0) + \"|\" + flight.OpacityAt(60) + \"|\" + flight.IsDone(119)"
            + " + \"|\" + flight.IsDone(120) + \"|\" + flight.OpacityAt(120);"),
        ("Reduce Motion turned on in flight, then a turn back",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header)], false, 0);"
            + " var landed = flights.Advance(true, 100).Count; var flight = flights.Live[0]; flights.Advance(true, 150);"
            + " var faded = flight.Fades + \"|\" + flight.OpacityAt(160) + \"|\" + flight.IsDone(219) + \"|\" + flight.IsDone(220);"
            + " return landed + \"|\" + faded + \"|\" + Flights.Say(flights.Commit([Flights.Side(\"a\", \"2\", Flights.Header)], [Flights.Side(\"a\", \"3\", Flights.Item)], false, 160));"),
        ("a fade turned back flies from where its Hero stands",
            "var flights = new HeroFlights(); flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header)], true, 0);"
            + " return Flights.Say(flights.Commit([Flights.Side(\"a\", \"2\", Flights.Header)], [Flights.Side(\"a\", \"3\", Flights.Item)], false, 50));"),
        ("a path that throws, and the flight that goes on straight",
            "var said = \"\"; var flights = new HeroFlights(error => said += error.Message);"
            + " var lost = new FlightPath((begin, end, t) => throw new System.InvalidOperationException(\"no way\"));"
            + " flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header, path: lost)], false, 0);"
            + " return Flights.Of(flights.Live[0].BoxAt(Flights.Header, 60)) + \"|\" + Flights.Of(flights.Live[0].BoxAt(Flights.Header, 120)) + \"|\" + said;"),
        ("a motion of no duration arrives at once",
            "var flights = new HeroFlights(); return Flights.Say(flights.Commit([Flights.Side(\"a\", \"1\", Flights.Item)], [Flights.Side(\"a\", \"2\", Flights.Header, ms: 0)], false, 0))"
            + " + \"|\" + flights.Live.Count;"),
        ("the arriving Hero's shuttle, else the one that left's",
            "Text drawn = new(\"from\"); var from = new Hero(\"a\", new Text(\"a\"), shuttle: _ => drawn); var plain = new Hero(\"a\", new Text(\"a\"));"
            + " var own = new Hero(\"a\", new Text(\"a\"), shuttle: shuttle => shuttle.To); var motion = Motion.Flight;"
            + " HeroSide At(Hero hero, object position) => new(hero, position, Flights.Item, motion);"
            + " var handed = new HeroShuttle(0.5, new Size(10, 20), plain, own);"
            + " return ReferenceEquals(new HeroFlight(At(from, \"1\"), At(plain, \"2\"), Flights.Item, false, 0).Shuttle!(handed), drawn)"
            + " + \"|\" + ReferenceEquals(new HeroFlight(At(from, \"1\"), At(own, \"2\"), Flights.Item, false, 0).Shuttle!(handed), own)"
            + " + \"|\" + (new HeroFlight(At(plain, \"1\"), At(plain, \"2\"), Flights.Item, false, 0).Shuttle is null);"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APath_AnswersAsDotNetDoes(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(App, typeAnnotations, Paths);
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACommit_StartsTheFlightsDotNetStarts(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(App, typeAnnotations, Commits);
    }
}
