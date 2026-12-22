using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A loop runs on the same curve on both targets (#713, the motion spec's "The web runs a loop on the same curve"). The
/// web hands the browser the curve's control points as <c>cubic-bezier()</c>, which is exact only for a curve that IS a
/// cubic Bézier, and Photon evaluates the curve through <see cref="CurveSimulation"/>. Two instruments hold the two
/// targets together:
/// <list type="bullet">
/// <item>a pin on <see cref="Curve"/>'s shape, so a change that makes a curve anything but four control points meets
/// this decision before a loop on it runs as something else on the web;</item>
/// <item>every curve the vocabulary exposes, found by reflection, lowered on a loop, its written
/// <c>cubic-bezier()</c> evaluated with the CSS timing-function definition written here (solving x(s) = t in double
/// precision, independent of <see cref="CurveEvaluator"/>), and compared with <see cref="CurveSimulation"/> at sampled
/// times, restarting and reversing.</item>
/// </list>
/// The curves that may differ are a baseline that may ONLY SHRINK, and it starts empty.
/// </summary>
public class LoopCurveParityTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>How far the web's value may be from Photon's: the CSS numbers are written to four decimals, and the
    /// evaluator solves in single precision.</summary>
    private const double Tolerance = 5e-4;

    private const string Decision =
        "a loop's curve is a cubic Bézier by its type, so the web's cubic-bezier() is the curve itself (#713, the motion " +
        "spec's 'The web runs a loop on the same curve'). A Curve of any other shape needs a change that decides how the " +
        "web draws it, the sampled keyframes of CSS linear() being the way left open";

    private static string BaselinePath([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "Coverage", "loop-curves-that-differ.baseline.txt");

    [Fact]
    public void ACurve_IsFourControlPointsAndNothingElse()
    {
        var type = typeof(Curve);

        type.IsValueType.Should().BeTrue(Decision);
        type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(field => field.FieldType).Should().Equal(new[] { typeof(float), typeof(float), typeof(float), typeof(float) },
                Decision);
        type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Select(property => $"{property.PropertyType.Name} {property.Name}")
            .Should().BeEquivalentTo(new[] { "Single X1", "Single Y1", "Single X2", "Single Y2" }, Decision);
    }

    [Fact]
    public void EveryCurveTheVocabularyExposes_RunsTheSameOnTheWebAndOnPhoton()
    {
        var curves = VocabularyCurves();
        curves.Keys.Should().Contain(new[] { "linear", "Curve.Standard", "Motion.Enter" },
            "the enumeration reaches the presets and every motion role's curve");

        var differing = new List<string>();
        foreach (var (name, curve) in curves)
        {
            var written = WrittenTiming(curve);
            var worst = new[] { AnimationRepeat.Restart, AnimationRepeat.Reverse }
                .Max(repeat => WorstGap(written, curve, repeat));
            if (worst > Tolerance) differing.Add($"{name} (written {written.Text}, off by {worst:0.######})");
        }

        var listed = File.ReadAllLines(BaselinePath())
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split(' ')[0])
            .ToHashSet(StringComparer.Ordinal);
        var named = differing.Select(entry => entry.Split(' ')[0]).ToList();

        named.Where(name => !listed.Contains(name)).Should().BeEmpty(
            $"each of {string.Join("; ", differing)} would run on the web as a curve other than Photon's. {Decision}");
        listed.Where(name => !named.Contains(name)).Should().BeEmpty(
            "a listed curve agrees on both targets now: remove its line, since the list may only shrink");
    }

    /// <summary>A loop with no curve (linear), and every public static <see cref="Curve"/> and
    /// <see cref="MotionSpec"/> of the vocabulary and the component library, by its declaring type's name.</summary>
    private static SortedDictionary<string, Curve?> VocabularyCurves()
    {
        var found = new SortedDictionary<string, Curve?>(StringComparer.Ordinal) { ["linear"] = null };
        foreach (var type in new[] { typeof(VisualNode).Assembly, typeof(eQuantic.UI.Components.UI).Assembly }.SelectMany(a => a.GetExportedTypes()))
        {
            const BindingFlags statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var members = type.GetFields(statics).Select(f => (f.Name, f.FieldType, Value: (Func<object?>)(() => f.GetValue(null))))
                .Concat(type.GetProperties(statics).Where(p => p.GetIndexParameters().Length == 0)
                    .Select(p => (p.Name, p.PropertyType, Value: (Func<object?>)(() => p.GetValue(null)))));
            foreach (var (name, memberType, value) in members)
            {
                if (memberType == typeof(Curve)) found[$"{type.Name}.{name}"] = (Curve)value()!;
                else if (memberType == typeof(MotionSpec)) found[$"{type.Name}.{name}"] = ((MotionSpec)value()!).Curve;
            }
        }
        return found;
    }

    private sealed record Timing(string Text, double X1, double Y1, double X2, double Y2);

    /// <summary>The timing function a loop on <paramref name="curve"/> lowers to, read back from its style.</summary>
    private static Timing WrittenTiming(Curve? curve)
    {
        var style = WebRealizer.Lower(new LoopMotion(new Box(new BoxStyle { Width = 8, Height = 8 }), LoopEffect.Fade, 0, 1,
            1000, curve), Theme).Render().Attributes["style"] ?? "";
        var match = Regex.Match(style, @"animation: eq-fade 1000ms (linear|cubic-bezier\(([^)]*)\)) infinite");
        match.Success.Should().BeTrue($"the loop's shorthand carries its timing function, and its style was '{style}'");
        if (match.Groups[1].Value == "linear") return new Timing("linear", 0, 0, 1, 1);
        var points = match.Groups[2].Value.Split(',')
            .Select(part => double.Parse(part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
        return new Timing(match.Groups[1].Value, points[0], points[1], points[2], points[3]);
    }

    /// <summary>The largest gap, over two periods sampled 40 times each, between what the browser draws for the written
    /// timing and what <see cref="CurveSimulation"/> answers on Photon.</summary>
    private static double WorstGap(Timing written, Curve? curve, AnimationRepeat repeat)
    {
        var simulation = new CurveSimulation(0, 1, 1000, curve ?? new Curve(0, 0, 1, 1), repeat);
        var worst = 0.0;
        for (var step = 0; step <= 80; step++)
        {
            var time = step / 40.0;
            var iteration = Math.Floor(time);
            var progress = time - iteration;
            // CSS Animations: an alternate iteration plays backwards, and its timing function reads the directed
            // progress, so the way back is the curve read from the end.
            var directed = repeat == AnimationRepeat.Reverse && iteration % 2 == 1 ? 1 - progress : progress;
            var browser = CssCubicBezier(written, directed);
            worst = Math.Max(worst, Math.Abs(browser - simulation.X(time)));
        }
        return worst;
    }

    /// <summary>The CSS <c>cubic-bezier()</c> timing function as the specification defines it: the curve from (0, 0) to
    /// (1, 1) with the two control points, read at the parameter s whose x is <paramref name="t"/>, found by bisection
    /// in double precision.</summary>
    private static double CssCubicBezier(Timing c, double t)
    {
        static double Axis(double p1, double p2, double s) =>
            (3 * (1 - s) * (1 - s) * s * p1) + (3 * (1 - s) * s * s * p2) + (s * s * s);

        if (t <= 0) return 0;
        if (t >= 1) return 1;
        double low = 0, high = 1;
        for (var i = 0; i < 80; i++)
        {
            var middle = (low + high) / 2;
            if (Axis(c.X1, c.X2, middle) < t) low = middle;
            else high = middle;
        }
        return Axis(c.Y1, c.Y2, (low + high) / 2);
    }
}
