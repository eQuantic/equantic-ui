using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web.Tests.Fixtures;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What two fingers did, written once (#1663): every case of <c>scale-gesture.fixture.json</c> runs here against the C#
/// <see cref="ScaleGestureRecognizer"/>, which Photon runs, and in <c>scale-gesture.spec.ts</c> against its transpiled twin,
/// so a map is carried, scaled and turned by the same amount on both.
/// </summary>
public class ScaleGestureFixtureTests
{
    public static TheoryData<string> Cases()
    {
        var data = new TheoryData<string>();
        foreach (var testCase in Fixture().GetProperty("cases").EnumerateArray())
            data.Add(testCase.GetProperty("name").GetString()!);
        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryCaseOfTheFixture_IsHeardAsTheBrowserHearsIt(string name)
    {
        var testCase = Fixture().GetProperty("cases").EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == name);
        var run = new Run(testCase.TryGetProperty("rivals", out var rivals) ? Strings(rivals) : []);

        var index = 0;
        foreach (var step in testCase.GetProperty("steps").EnumerateArray())
        {
            run.Heard.Clear();
            run.Step(step);
            run.Heard.Should().Equal(Strings(step.GetProperty("heard")), $"step {index} of \"{name}\": {step}");
            index++;
        }
    }

    public static TheoryData<string> CarriedCases()
    {
        var data = new TheoryData<string>();
        foreach (var testCase in Fixture().GetProperty("carried").EnumerateArray())
            data.Add(testCase.GetProperty("name").GetString()!);
        return data;
    }

    [Theory]
    [MemberData(nameof(CarriedCases))]
    public void ABoxUnderTheFingers_IsCarriedAsTheBrowserCarriesIt(string name)
    {
        var testCase = Fixture().GetProperty("carried").EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == name);
        var reading = new ScaleReading(At(testCase.GetProperty("focal")), At(testCase.GetProperty("pan")),
            testCase.GetProperty("scale").GetSingle(), testCase.GetProperty("turn").GetSingle());
        var box = Numbers(testCase.GetProperty("box"));

        var after = reading.ApplyTo(Transform(testCase.GetProperty("before")), new Rect(box[0], box[1], box[2], box[3]));

        float[] carried = [after.TranslateX, after.TranslateY, after.RotationDegrees, after.ScaleX, after.ScaleY,
            after.TranslateFractionX, after.TranslateFractionY];
        carried.Should().Equal(Numbers(testCase.GetProperty("after")), (got, said) => MathF.Abs(got - said) < 0.001f, name);
    }

    private static Transform2D Transform(JsonElement parts)
    {
        var said = Numbers(parts);
        return new Transform2D(said[0], said[1], said[2], said[3], said[4], said[5], said[6]);
    }

    private static float[] Numbers(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetSingle())];

    /// <summary>One case: the recognizer, its rivals and the router.</summary>
    private sealed class Run
    {
        private readonly GestureRouter _router = new();
        private readonly ScaleGestureRecognizer _scale;
        private readonly List<IGestureArenaMember> _members;
        private readonly Dictionary<(string Rival, int Pointer), GestureArenaEntry> _entries = [];
        private readonly string[] _rivals;

        public Run(IEnumerable<string> rivals)
        {
            _rivals = [.. rivals];
            _scale = (ScaleGestureRecognizer)_router.Recognizers("box",
            [
                new GestureRecognizerFactoryWithHandlers<ScaleGestureRecognizer>(() => new ScaleGestureRecognizer(), scale =>
                {
                    scale.OnStart = reading => Say("start", reading);
                    scale.OnUpdate = reading => Say("update", reading);
                    scale.OnEnd = reading => Say("end", reading);
                }),
            ]).Single();
            _members = [_scale, .. _rivals.Select(rival => new ArenaMember(rival, Heard))];
        }

        public List<string> Heard { get; } = [];

        public void Step(JsonElement step)
        {
            var kind = step.TryGetProperty("kind", out var mouse) && mouse.GetString() == "mouse" ? PointerKind.Mouse : PointerKind.Touch;
            var finger = step.TryGetProperty("finger", out var id) ? id.GetInt32() : GestureRouter.Trackpad;
            if (step.TryGetProperty("down", out var down)) Join(Event(PointerPhase.Down, down, finger, kind));
            else if (step.TryGetProperty("move", out var move)) _router.Route(Event(PointerPhase.Move, move, finger, kind));
            else if (step.TryGetProperty("up", out var up)) _router.Route(Event(PointerPhase.Up, up, finger, kind));
            else if (step.TryGetProperty("cancel", out var cancel)) _router.Route(Event(PointerPhase.Cancel, cancel, finger, kind));
            else if (step.TryGetProperty("padStart", out var start)) Join(Event(PointerPhase.PanZoomStart, start, finger, PointerKind.Trackpad));
            else if (step.TryGetProperty("pad", out var pad)) _router.Route(Pad(PointerPhase.PanZoomUpdate, pad, step));
            else if (step.TryGetProperty("padEnd", out var end)) _router.Route(Pad(PointerPhase.PanZoomEnd, end, step));
            else if (step.TryGetProperty("take", out var rival)) _entries[(rival.GetString()!, finger)].Resolve(GestureDisposition.Accepted);
            else if (step.TryGetProperty("zoom", out var zoom)) _scale.Zoom(zoom.GetInt32(), Box(step.GetProperty("box")));
            else throw new InvalidOperationException($"A step the runner does not know: {step}");
        }

        private void Join(PointerEvent down)
        {
            var entries = _router.Down(down, _members);
            for (var i = 0; i < _rivals.Length; i++)
                if (entries[i + 1] is { } entry) _entries[(_rivals[i], down.Pointer)] = entry;
        }

        private static PointerEvent Pad(PointerPhase phase, JsonElement at, JsonElement step) =>
            Event(phase, at, GestureRouter.Trackpad, PointerKind.Trackpad) with
            {
                PanZoom = new PanZoomReading(At(step.GetProperty("pan")), Point.Zero, step.GetProperty("scale").GetSingle(),
                    step.GetProperty("turn").GetSingle()),
            };

        private static PointerEvent Event(PointerPhase phase, JsonElement at, int pointer, PointerKind kind) =>
            new(phase, At(at), Point.Zero, kind, PointerButtons.Primary, KeyModifiers.None, pointer, Point.Zero, 0, default,
                PanZoomReading.None);

        private void Say(string what, ScaleReading reading) => Heard.Add(
            $"{what} at {Round(reading.Focal.X)},{Round(reading.Focal.Y)} moved {Round(reading.Pan.X)},{Round(reading.Pan.Y)} "
            + $"scale {Round(reading.Scale)} turn {Round(reading.Rotation)}");

        /// <summary>To three decimals, and no zero with a sign.</summary>
        private static string Round(float value) =>
            (Math.Round(value, 3, MidpointRounding.AwayFromZero) + 0.0).ToString(CultureInfo.InvariantCulture);
    }

    private static Point At(JsonElement pair) => new(pair[0].GetSingle(), pair[1].GetSingle());

    private static Size Box(JsonElement pair) => new(pair[0].GetSingle(), pair[1].GetSingle());

    private static IEnumerable<string> Strings(JsonElement array) => array.EnumerateArray().Select(item => item.GetString()!);

    private static JsonElement Fixture()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FixturePath()));
        return document.RootElement.Clone();
    }

    private static string FixturePath([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "eQuantic.UI.Runtime", "src",
            "shared", "scale-gesture.fixture.json"));
}
