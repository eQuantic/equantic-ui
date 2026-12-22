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
        var runs = Enumerable.Range(2, 39).Select(x => (X: (double)x, From: 2, To: 60))
            .Append((10, 0, 308)).Append((-Math.PI, 3, 60)).Append((1.0043, 3, 1000)).Append((0.51, 3, 1000))
            .ToList();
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

    /// <summary>The double nearest a whole power, a middle going to the even one: the base's digits multiplied out as an
    /// integer, and cut to the 53 a double holds.</summary>
    private static double Nearest(double x, int y)
    {
        var exponent = Math.ILogB(x) - 52;
        var digits = BigInteger.Pow(new BigInteger(Math.ScaleB(x, -exponent)), y);
        var cut = (int)BigInteger.Abs(digits).GetBitLength() - 53;
        if (cut <= 0) return Math.ScaleB((double)digits, exponent * y);
        var kept = BigInteger.Abs(digits) >> cut;
        var left = BigInteger.Abs(digits) - (kept << cut);
        var half = BigInteger.One << (cut - 1);
        if (left > half || (left == half && !kept.IsEven)) kept += 1;
        return digits.Sign * Math.ScaleB((double)kept, cut + exponent * y);
    }
}
