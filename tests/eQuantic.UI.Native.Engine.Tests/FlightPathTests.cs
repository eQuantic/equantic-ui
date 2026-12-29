using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The path a Hero's box follows (#1561). <see cref="FlightPath.Arc"/> is Flutter's <c>MaterialRectArcTween</c> written
/// again, so its numbers are held to Flutter's own: each expected box below was printed by that class itself, run under
/// <c>flutter test</c> (Flutter 3.41.5, <c>material/arc.dart</c>), and rounded to a single here. A path that took the first diagonal
/// instead of the one that points where the box goes answers another box for the two that go against the first.
/// </summary>
public class FlightPathTests
{
    private static Rect R(double x, double y, double width, double height) =>
        new((float)x, (float)y, (float)width, (float)height);

    public static TheoryData<string, double, Rect> Flutter => new()
    {
        { "up to the right", 0.25, R(91.41627736925889, 354.9773133255537, 89.8635952882936, 44.05539132608436) },
        { "up to the right", 0.5, R(150.07316072298357, 273.03218661807216, 126.42544462332035, 57.847888288278455) },
        { "up to the right", 0.9, R(197.95046422693537, 90.33941010637096, 158.57997625758554, 105.67182519257398) },
        { "down to the left", 0.25, R(181.25343552285966, 131.57022243368368, 82.28931965898732, 74.37376913276114) },
        { "down to the left", 0.5, R(88.77989886580144, 242.85218258752417, 101.92446630924701, 69.47264112599248) },
        { "down to the left", 0.9, R(13.235144899536465, 446.75690571747384, 119.2352288703251, 76.79179268560631) },
        { "down to the right", 0.25, R(59.4803405445725, 139.0397331606185, 164.85182722204087, 37.72478627184094) },
        { "down to the right", 0.5, R(92.44619697854418, 187.28797757115703, 272.219730588914, 72.18226995241204) },
        { "down to the right", 0.9, R(118.87734475450893, 276.6058496677935, 386.73426375046427, 199.55017195795534) },
        { "up to the left", 0.25, R(124.58372263074111, 85.02268667444633, 118.13640471170632, 123.94460867391558) },
        { "up to the left", 0.5, R(65.92683927701643, 166.9678133819279, 81.5745553766796, 110.15211171172149) },
        { "up to the left", 0.9, R(18.049535773064633, 349.6605898936291, 49.42002374241446, 62.328174807426024) },
        { "along an axis", 0.5, R(16.5, 250, 48, 48) },
        { "one corner along an axis", 0.5, R(16, 200, 159.42216050573268, 64.20526324679639) },
        { "around its centre", 0.5, R(85.85786437626905, 94.14213562373095, 68.2842712474619, 51.7157287525381) },
    };

    private static (Rect Begin, Rect End) Way(string name) => name switch
    {
        "up to the right" => (new Rect(16, 400, 48, 48), new Rect(200, 40, 160, 120)),
        "up to the left" => (new Rect(200, 40, 160, 120), new Rect(16, 400, 48, 48)),
        "down to the right" => (new Rect(16, 100, 48, 48), new Rect(120, 300, 400, 240)),
        "down to the left" => (new Rect(300, 40, 60, 90), new Rect(10, 500, 120, 80)),
        "along an axis" => (new Rect(16, 100, 48, 48), new Rect(17, 400, 48, 48)),
        "one corner along an axis" => (new Rect(16, 100, 48, 48), new Rect(16, 300, 200, 120)),
        _ => (new Rect(100, 100, 40, 40), new Rect(80, 80, 80, 80)),
    };

    [Theory]
    [MemberData(nameof(Flutter))]
    public void TheArc_IsFluttersOwn(string way, double t, Rect expected)
    {
        var (begin, end) = Way(way);
        FlightPath.Arc.At(begin, end, t).Should().Be(expected);
    }

    [Fact]
    public void APath_IsItsEndsExactly()
    {
        Rect begin = new(16.3f, 99.7f, 48.1f, 47.9f), end = new(0.2f, 1503.4f, 401.6f, 239.8f);
        FlightPath.Arc.At(begin, end, 0).Should().Be(begin);
        FlightPath.Arc.At(begin, end, 1).Should().Be(end);
        FlightPath.Straight.At(begin, end, 0).Should().Be(begin);
    }

    [Fact]
    public void AStraightPath_MovesEachNumberOnItsOwn()
    {
        FlightPath.Straight.At(new Rect(16, 400, 48, 48), new Rect(200, 40, 160, 120), 0.5).Should().Be(new Rect(108, 220, 104, 84));
        // Each operation is a single's, as RyuJIT computes them: the same in double, rounded once, is 1186.73645f.
        Rect.Lerp(new Rect(656.125f, 0, 0, 0), new Rect(1487.5f, 0, 0, 0), 0.638233662f).X.Should().Be(1186.7366f);
    }
}
