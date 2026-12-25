using System.Numerics;
using System.Text.Json;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// `Math.Pow` crosses as the double nearest the power (#2671). It crossed as the engine's own `Math.pow`, and
/// JavaScriptCore multiplies a whole power out, rounding at every step: `Math.Pow(Math.PI, 12)` ended in another digit
/// in Safari than on the server that rendered the page first.
/// </summary>
public class PowerConformanceTests
{
    /// <summary>
    /// The powers the issue measured, those of ten a double holds, and a rate compounded over the months of a loan, each
    /// against the exact power. .NET asks the platform's C library, which is a digit off for a few in a thousand and not
    /// for the same few everywhere, so its answer is held to the page's own or the next double.
    /// </summary>
    [SkippableFact]
    public void AWholePower_IsTheDoubleNearestIt()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        List<(double X, int From, int To)> runs =
        [
            .. Enumerable.Range(2, 39).Select(x => ((double)x, 2, 60)),
            (10, 0, 308), (-Math.PI, 3, 60), (1.0043, 3, 1000), (0.51, 3, 1000),
            // Down through the doubles that hold fewer digits, to the last one and to zero.
            (0.432, 840, 892), (0.119, 330, 352), (-0.48, 950, 1000), (1E-5, 60, 66),
        ];
        var (browser, dotNet) = ConformanceRunner.AnswersOf("var powers = new List<double>();\n"
            + string.Concat(runs.Select(run => FormattableString.Invariant(
                $"for (var y = {run.From}; y <= {run.To}; y++) powers.Add(Math.Pow({run.X:R}, y));\n")))
            + "return powers;");
        var powers = runs.SelectMany(run => Enumerable.Range(run.From, run.To - run.From + 1).Select(y => (run.X, Y: y))).ToList();

        var pages = JsonSerializer.Deserialize<double[]>(browser)!;
        var servers = JsonSerializer.Deserialize<double[]>(dotNet)!;
        Assert.Equal(powers.Count, pages.Length);
        Assert.Equal(powers.Count, servers.Length);

        var off = powers.Select((power, at) => (power.X, power.Y, Page: pages[at], Server: servers[at], Exact: Nearest(power.X, power.Y)))
            .Where(power => power.Page != power.Exact || ConformanceRunner.UlpsBetween(power.Server, power.Page) > 1)
            .Select(power => $"{power.X:R} to the {power.Y}: the page {power.Page:R}, .NET {power.Server:R}, the nearest double {power.Exact:R}")
            .ToList();
        Assert.True(off.Count == 0, $"{off.Count} of {powers.Count} powers are off:\n" + string.Join("\n", off.Take(10)));
    }

    /// <summary>Every case far enough from the middle of two doubles that each platform's library answers the same one.</summary>
    [SkippableTheory]
    [InlineData("return Math.Pow(Math.PI, 12);")]                             // 924269.1815233737, ending in 39 where it was multiplied out
    [InlineData("return Math.Pow(1.01, 365);")]
    [InlineData("var rate = 0.01; return Math.Pow(1 + rate, 48);")]
    [InlineData("return Math.Pow(10, 308) + \"|\" + Math.Pow(10, 309) + \"|\" + Math.Pow(-10, 309);")]
    [InlineData("return Math.Pow(1.7976931348623157E+308, 3) + \"|\" + Math.Pow(5E-324, 3);")]
    [InlineData("return Math.Pow(0.01, 150) + \"|\" + Math.Pow(1E-200, 3);")]
    [InlineData("return double.Pow(1.1, 30) + \"|\" + double.Exp10(24.0) + \"|\" + double.Exp10M1(27.0);")]
    [InlineData("return MathF.Pow(1.1f, 30f) + \"|\" + float.Pow(3.3f, 7f) + \"|\" + float.Exp10(5f);")]
    // A power that is no whole number of steps is the engine's, and so is one by a negative.
    [InlineData("return Math.Pow(2, 0.5) + \"|\" + Math.Pow(-8, 1.0 / 3) + \"|\" + Math.Pow(1.1, -30) + \"|\" + Math.Pow(1.0001, 2500);")]
    // One over a root, which the engines of Safari and Firefox round twice (#2826).
    [InlineData("return Math.Pow(2, -0.5) + \"|\" + double.Pow(3, -0.5) + \"|\" + Math.Pow(1E300, -0.5) + \"|\" + MathF.Pow(2f, -0.5f);")]
    [InlineData("return Math.Pow(0, -0.5) + \"|\" + Math.Pow(-0.0, -0.5) + \"|\" + Math.Pow(double.PositiveInfinity, -0.5) + \"|\" + Math.Pow(-2, -0.5);")]
    // What JavaScript answers NaN to, and the zeros and infinities.
    [InlineData("return Math.Pow(1, double.NaN) + \"|\" + Math.Pow(-1, double.PositiveInfinity) + \"|\" + Math.Pow(-1, double.NegativeInfinity);")]
    [InlineData("return MathF.Pow(1f, float.NaN) + \"|\" + float.Pow(-1f, float.PositiveInfinity);")]
    [InlineData("return Math.Pow(double.NaN, 0) + \"|\" + Math.Pow(double.NaN, 3) + \"|\" + Math.Pow(2, double.NaN) + \"|\" + Math.Pow(0, 0);")]
    [InlineData("return 1 / Math.Pow(-0.0, 3) + \"|\" + 1 / Math.Pow(-0.0, 4) + \"|\" + Math.Pow(0, -1);")]
    [InlineData("return Math.Pow(double.NegativeInfinity, 3) + \"|\" + Math.Pow(double.PositiveInfinity, 5) + \"|\" + Math.Pow(2, double.PositiveInfinity);")]
    [InlineData("Func<double, double, double> power = Math.Pow; return power(Math.PI, 12) + \"|\" + new[] { 1.0, 2, 3 }.Sum(x => Math.Pow(x + 0.1, 5));")]
    [InlineData("var reads = 0; double Next() { reads++; return 1.5 + reads; } return Math.Pow(Next(), 9) + \"|\" + reads;")]
    public void APower_MatchesDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    /// <summary>`Math.ScaleB` crossed as `x * Math.pow(2, n)`, and 2^n alone leaves what a double holds past 1023 or below
    /// -1074, where the answer may not (#2712).</summary>
    [SkippableTheory]
    [InlineData("return Math.ScaleB(5E-324, 1074) + \"|\" + Math.ScaleB(1E-300, 1100) + \"|\" + Math.ScaleB(1.5, 1024);")]
    [InlineData("return Math.ScaleB(1.7976931348623157E+308, -2098) + \"|\" + Math.ScaleB(3, -1075) + \"|\" + Math.ScaleB(1, -1075);")]
    [InlineData("return Math.ScaleB(0, 2000) + \"|\" + 1 / Math.ScaleB(-0.0, 2000) + \"|\" + Math.ScaleB(double.PositiveInfinity, -2000) + \"|\" + Math.ScaleB(double.NaN, 3);")]
    [InlineData("return Math.ScaleB(1, int.MaxValue) + \"|\" + Math.ScaleB(-1, int.MaxValue) + \"|\" + Math.ScaleB(1, int.MinValue);")]
    // Below the smallest normal double it rounds once: a first step that stopped among the subnormals would round twice.
    [InlineData("return Math.ScaleB(1.0000000000000002 / 4503599627370496, -1023) + \"|\" + Math.ScaleB(1.0000000000000002, -1075);")]
    [InlineData("var answers = new List<double>(); for (var n = -1080; n <= -960; n++) answers.Add(Math.ScaleB(1.3333333333333333, n) + Math.ScaleB(1.7976931348623157E+308, n - 1023)); return answers;")]
    [InlineData("return MathF.ScaleB(0f, 2000) + \"|\" + MathF.ScaleB(1.1f, 127) + \"|\" + MathF.ScaleB(1.1f, -149) + \"|\" + float.ScaleB(float.PositiveInfinity, -2000);")]
    [InlineData("return Math.ScaleB(n: 1074, x: 5E-324) + \"|\" + double.ScaleB(3.0, 4);")]
    public void AScale_MatchesDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    /// <summary>`Math.FusedMultiplyAdd` and `double.Lerp`, written over it, are rounded once (#2822): NaN past an operand of
    /// 1.3E300, and a digit off on a middle.</summary>
    [SkippableTheory]
    [InlineData("return Math.FusedMultiplyAdd(1E301, 1, 0) + \"|\" + double.Lerp(1E301, 2E301, 0.5) + \"|\" + Math.FusedMultiplyAdd(1.7E308, 1, 1.7E308);")]
    [InlineData("return Math.FusedMultiplyAdd(1.5E308, 1.5, -1E308) + \"|\" + Math.FusedMultiplyAdd(-1E308, 10, 1E308);")]
    [InlineData("var bit = 1.0 / (1 << 30); return Math.FusedMultiplyAdd(1 + bit, 1 - bit, 9007199254740994) + \"|\" + Math.FusedMultiplyAdd(1 + bit, bit - 1, -9007199254740994);")]
    [InlineData("return Math.FusedMultiplyAdd(1E-160, 1E-160, 1E-320) + \"|\" + 1 / Math.FusedMultiplyAdd(-1E-200, 1E-200, 0) + \"|\" + 1 / Math.FusedMultiplyAdd(-0.0, 1, 0);")]
    [InlineData("return Math.FusedMultiplyAdd(0.1, 10, -1) + \"|\" + double.MultiplyAddEstimate(2, 3, 4) + \"|\" + double.Lerp(0, 10, 0.3);")]
    [InlineData("return Math.FusedMultiplyAdd(double.NaN, 1, 1) + \"|\" + Math.FusedMultiplyAdd(double.PositiveInfinity, 0, 1) + \"|\" + Math.FusedMultiplyAdd(1, 1, double.NegativeInfinity);")]
    public void AMultiplyAdd_MatchesDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    /// <summary>The double nearest a whole power, a middle going to the even one: the base's digits multiplied out as an
    /// integer, and cut to the 53 a double holds, or to those it has left below the smallest normal double.</summary>
    private static double Nearest(double x, int y)
    {
        var exponent = Math.ILogB(x) - 52;
        var digits = BigInteger.Pow(new BigInteger(Math.ScaleB(x, -exponent)), y);
        var cut = Math.Max((int)BigInteger.Abs(digits).GetBitLength() - 53, -1074 - exponent * y);
        if (cut <= 0) return Math.ScaleB((double)digits, exponent * y);
        var kept = BigInteger.Abs(digits) >> cut;
        var left = BigInteger.Abs(digits) - (kept << cut);
        var half = BigInteger.One << (cut - 1);
        if (left > half || (left == half && !kept.IsEven)) kept += 1;
        return digits.Sign * Math.ScaleB((double)kept, cut + exponent * y);
    }
}
