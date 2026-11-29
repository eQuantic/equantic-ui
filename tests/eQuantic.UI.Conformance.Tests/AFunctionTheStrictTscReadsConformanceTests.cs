using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The functions whose twin changed so that the runtime's strict <c>tsc</c> reads them (#1991, #1992), executed on both
/// sides: a parameter the body never reads takes an underscore and keeps its place, so every argument still lands
/// where C# puts it, and a function that reaches itself, now declaring its return, answers what it did.
/// </summary>
public class AFunctionTheStrictTscReadsConformanceTests
{
    [SkippableTheory]
    // A lambda that ignores its argument still runs, once a call.
    [InlineData("int heard = 0; Action<bool> hear = hasFocus => heard++; hear(true); hear(false); return heard;")] // 2
    // An ignored parameter keeps its place: the one after it still receives the second argument.
    [InlineData("Func<int, int, int> second = (first, other) => other; return second(1, 2);")] // 2
    [InlineData("Func<int, int, int> zero = (_, _) => 7; return zero(1, 2);")] // 7
    [InlineData("int heard = 0; Action<int, string> hear = delegate (int count, string label) { heard += 10; }; hear(1, \"a\"); return heard;")] // 10
    [InlineData("int Step(int total, int value) => total + 1; var t = 0; foreach (var v in new[] { 4, 5, 6 }) t = Step(t, v); return t;")] // 3
    // The underscore meets no name the lambda holds: its own `_y` stays its own.
    [InlineData("Func<int, int> pick = y => { var _y = 5; return _y; }; return pick(1);")] // 5
    // A ref parameter the body never reads still carries its value back.
    [InlineData("int Peek(ref int state) => 1; int s = 3; var r = Peek(ref s); return r + s;")] // 4
    // A function that reaches itself answers as it did.
    [InlineData("int Add(int k) => k <= 0 ? 0 : k + Add(k - 1); return Add(4);")] // 10
    [InlineData("bool Even(int n) => n == 0 || Odd(n - 1); bool Odd(int n) => n != 0 && Even(n - 1); return (Even(4) ? \"e\" : \"o\") + (Even(3) ? \"e\" : \"o\");")] // "eo"
    public void AFunctionTheStrictTscReads_RunsAsDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine (embedded Bun or Node) available on this machine.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }
}
