using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>Random.Shared</c> executed on both sides (#989): .NET's source and the browser's answer different numbers, so
/// what is compared is what .NET documents of them, the range of each draw, that they vary, and what a draw refuses,
/// with the exception, its <c>ParamName</c> and its words.
/// </summary>
public class SharedRandomConformanceTests
{
    private static void SameAsDotNet(string program)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(program);
    }

    private static void SameAsDotNetButTheNewline(string program)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNetExceptTheHostsNewline(program,
            "an ArgumentOutOfRangeException writes its actual value after Environment.NewLine");
    }

    [SkippableTheory]
    // A number from zero up to, and without, one, a thousand times, and not the same one each time.
    [InlineData("var inside = true; var seen = new HashSet<double>(); "
        + "for (var i = 0; i < 1000; i++) { var v = Random.Shared.NextDouble(); inside = inside && v >= 0 && v < 1; seen.Add(v); } "
        + "return $\"{inside}|{seen.Count > 1}\";")]
    [InlineData("var inside = true; var seen = new HashSet<int>(); "
        + "for (var i = 0; i < 1000; i++) { var v = Random.Shared.Next(); inside = inside && v >= 0 && v < int.MaxValue; seen.Add(v); } "
        + "return $\"{inside}|{seen.Count > 1}\";")]
    // Every number of the range, and none past it.
    [InlineData("var seen = new HashSet<int>(); for (var i = 0; i < 1000; i++) seen.Add(Random.Shared.Next(4)); "
        + "return string.Join(\",\", seen.Order());")]
    [InlineData("var seen = new HashSet<int>(); for (var i = 0; i < 1000; i++) seen.Add(Random.Shared.Next(-3, 2)); "
        + "return string.Join(\",\", seen.Order());")]
    [InlineData("return $\"{Random.Shared.Next(0)}|{Random.Shared.Next(1)}|{Random.Shared.Next(5, 5)}|{Random.Shared.Next(-10, -9)}\";")]
    // The whole int range is one range.
    [InlineData("var inside = true; for (var i = 0; i < 100; i++) { var v = Random.Shared.Next(int.MinValue, int.MaxValue); "
        + "inside = inside && v < int.MaxValue; } return inside;")]
    // The arguments are read where C# reads them, named ones in the order they are written.
    [InlineData("var log = \"\"; int Low() { log += \"l\"; return 3; } int High() { log += \"h\"; return 4; } "
        + "var v = Random.Shared.Next(maxValue: High(), minValue: Low()); return $\"{log}|{v}\";")]
    [InlineData("var n = 0; var v = Random.Shared.Next(++n); return $\"{n}|{v}\";")]
    // A method group is the delegate its call is.
    [InlineData("Func<double> dice = Random.Shared.NextDouble; Func<int, int> die = Random.Shared.Next; "
        + "Func<int, int, int> between = Random.Shared.Next; var v = dice(); "
        + "return $\"{v >= 0 && v < 1}|{die(1)}|{between(7, 8)}\";")]
    public void ADrawFromTheSharedSource_AnswersInDotNetsRange(string program) => SameAsDotNet(program);

    [SkippableTheory]
    [InlineData("try { Random.Shared.Next(-1); return \"drawn\"; } "
        + "catch (ArgumentOutOfRangeException e) { return e.ParamName + \"|\" + e.Message.Replace(\"\\r\", \"\"); }")]
    [InlineData("try { Random.Shared.Next(5, 1); return \"drawn\"; } "
        + "catch (ArgumentOutOfRangeException e) { return e.ParamName + \"|\" + e.Message.Replace(\"\\r\", \"\"); }")]
    [InlineData("try { Random.Shared.Next(5, 1); return \"drawn\"; } catch (ArgumentException e) { return e.ParamName; }")]
    public void ADrawDotNetRefuses_IsRefusedAsDotNetRefusesIt(string program) => SameAsDotNetButTheNewline(program);
}
