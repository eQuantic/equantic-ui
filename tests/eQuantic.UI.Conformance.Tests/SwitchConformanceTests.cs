using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// Conformance for what the sections of a <c>switch</c> share. C# gives the whole block one scope, so a local declared in one
/// section is assigned and read in another, and a local function of one is called from any (#2687). Written with a
/// <c>let</c> in its own section, such a local was in its temporal dead zone for the others.
/// </summary>
public class SwitchConformanceTests
{
    private const string Types = "public struct Cell { public int Value; public int Other; }\npublic record Point(int X, int Y);\n";

    [SkippableTheory]
    [InlineData("string Of(int k) { switch (k) { case 1: int a = 1; return $\"{a}\"; default: a = 2; return $\"{a}\"; } } return Of(1) + \"|\" + Of(2);")] // "1|2"
    [InlineData("string Of(int k) { switch (k) { case 1: var a = \"x\"; return a; case 2: a = \"y\"; return a + a; default: return \"z\"; } } return Of(1) + Of(2) + Of(3);")] // "xyyz"
    // Two of one declaration, one of them its section's alone, and one declared with no value.
    [InlineData("string Of(int k) { switch (k) { case 1: int a = 1, b = 5; return $\"{a}{b}\"; default: a = 2; return $\"{a}\"; } } return Of(1) + \"|\" + Of(2);")] // "15|2"
    [InlineData("string Of(int k) { switch (k) { case 1: int a; a = 7; return $\"{a}\"; default: a = 2; return $\"{a}\"; } } return Of(1) + \"|\" + Of(2);")] // "7|2"
    // A constant is read in a section whether or not its own ran.
    [InlineData("int Of(int k) { switch (k) { case 1: const int Step = 4; return Step; default: return Step + 1; } } return Of(1) + \"|\" + Of(2);")] // "4|5"
    // A struct is filled one member at a time, from its zero, in each run.
    [InlineData("string Of(int k) { switch (k) { case 1: Cell c; c.Value = 1; c.Other = 2; return $\"{c.Value}{c.Other}\"; default: c.Value = 5; c.Other = 6; return $\"{c.Value}{c.Other}\"; } } return Of(1) + \"|\" + Of(2) + \"|\" + Of(1);")] // "12|56|12"
    // A lambda keeps the one of its own turn.
    [InlineData("var all = new List<Func<int>>(); for (var i = 0; i < 3; i++) { switch (i) { case 0: int n = 10; all.Add(() => n); break; default: n = i; all.Add(() => n); break; } } return all[0]() + \"|\" + all[1]() + \"|\" + all[2]();")] // "10|1|2"
    // A local function of one section is called from another, and names a local of its own.
    [InlineData("int Of(int k) { switch (k) { case 1: int Twice(int x) => x * 2; return Twice(4); default: return Twice(5); } } return Of(1) + \"|\" + Of(2);")] // "8|10"
    [InlineData("int Of(int k) { switch (k) { case 1: int n = 3; int Add(int x) => x + n; return Add(1); default: n = 8; return Add(1); } } return Of(1) + \"|\" + Of(2);")] // "4|9"
    // One that nothing but its section's local function names, which stands in front of the sections.
    [InlineData("int Of(int k) { switch (k) { case 1: int n = 3; int Add(int x) => x + n; return Add(1); default: return 0; } } return Of(1) + \"|\" + Of(2);")] // "4|0"
    [InlineData("int Of(int k) { switch (k) { case 1: const int N = 3; int Add(int x) => x + N; return Add(1); default: return Add(2); } } return Of(1) + \"|\" + Of(2);")] // "4|5"
    // The same names in a switch inside a section, which is a block of its own.
    [InlineData("string Of(int k) { switch (k) { case 1: switch (k + 1) { case 2: int a = 1; return $\"i{a}\"; default: a = 2; return $\"j{a}\"; } default: { int a = 3; return $\"k{a}\"; } } } return Of(1) + Of(2);")] // "i1k3"
    // A deconstruction that declares them, of a tuple, of a record and of one inside the other.
    [InlineData("string Of(int k) { switch (k) { case 1: var (a, b) = (1, 2); return $\"{a}{b}\"; default: a = 5; return $\"{a}\"; } } return Of(1) + \"|\" + Of(2);")] // "12|5"
    [InlineData("string Of(int k) { switch (k) { case 1: var (a, b) = new Point(1, 2); return $\"{a}{b}\"; default: a = 5; b = 6; return $\"{a}{b}\"; } } return Of(1) + \"|\" + Of(2);")] // "12|56"
    [InlineData("string Of(int k) { switch (k) { case 1: var (a, (b, _)) = (1, new Point(3, 4)); return $\"{a}{b}\"; default: b = 6; return $\"{b}\"; } } return Of(1) + \"|\" + Of(2);")] // "13|6"
    // One its own section alone names.
    [InlineData("string Of(int k) { switch (k) { case 1: int a = 1; return $\"{a}\"; default: int b = 2; return $\"{b}\"; } } return Of(1) + \"|\" + Of(2);")] // "1|2"
    // The sections of a switch over patterns, which is a chain of ifs.
    [InlineData("string Of(object o) { switch (o) { case int i when i > 5: int a = i; return $\"{a}\"; case string s: a = s.Length; return $\"s{a}\"; default: a = -1; return $\"{a}\"; } } return Of(9) + \"|\" + Of(\"abc\") + \"|\" + Of(1);")] // "9|s3|-1"
    [InlineData("int Of(object o) { switch (o) { case int i when i > 5: int Twice(int x) => x * 2; return Twice(i); case string s: return Twice(s.Length); default: return -1; } } return Of(9) + \"|\" + Of(\"abc\") + \"|\" + Of(1);")] // "18|6|-1"
    public void ALocalOfASwitchBlock_IsEverySections(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }

    /// <summary>
    /// The value a switch reads is outside its block, so a name the block declares, which hides one of a method around, is not
    /// the one it reads. Read inside the block it was the block's, in its temporal dead zone.
    /// </summary>
    [SkippableTheory]
    [InlineData("int a = 1; string F() { switch (a) { case 1: int a = 0; return \"one\" + a; default: a = 2; return \"d\" + a; } } return F();")] // "one0"
    [InlineData("int a = 3; Func<string> f = () => { switch (a + 0) { case 1: int a = 5; return \"one\" + a; default: a = 2; return \"d\" + a; } }; return f();")] // "d2"
    [InlineData("int a = 1; string F() { switch (a) { case 1: var (a, b) = (3, 4); return $\"one{a}{b}\"; default: a = 2; return $\"d{a}\"; } } return F();")] // "one34"
    [InlineData("int a = 1; string F() { switch (a) { case 1: return \"one\" + a(); default: string a() => \"in\"; return \"d\" + a(); } } return F();")] // "onein": a local function
    [InlineData("string a = \"4\"; string F() { switch (a) { case \"4\": int.TryParse(\"7\", out var a); return \"n\" + a; default: a = 2; return \"d\" + a; } } return F();")] // "n7": an out
    [InlineData("object o = \"x\"; string F() { switch (o) { case int n: return \"n\" + n; case string o: return \"s\" + o; default: return \"d\"; } } return F();")] // "sx": a pattern's
    [InlineData("int a = 1; string F() { switch (a) { case 1: switch (a) { default: int a = 0; return \"in\" + a; } default: return \"d\"; } } return F();")] // "in0"
    [InlineData("int a = 1; string F() { switch (a) { case 1: const int a = 4; return \"c\" + a; default: return \"d\" + a; } } return F();")] // "c4": a constant
    [InlineData("int a = 1; string F() { switch (a) { case 1: int a = 4; return \"c\" + a; default: return \"d\"; } } return F();")] // "c4": its section's alone
    public void WhatASwitchReads_IsNotWhatItsBlockDeclares(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }

    /// <summary>What a loop goes over is outside its scope too, where an outer variable has the name of its item.</summary>
    [SkippableTheory]
    [InlineData("var a = new[] { 1, 2 }; int F() { var sum = 0; foreach (var a in a) sum += a; return sum; } return F();")] // 3
    [InlineData("var a = new List<int> { 1, 2 }; int F() { var sum = 0; foreach (var a in a) { if (a == 1) continue; sum += a; } return sum; } return F();")] // 2
    [InlineData("var a = new[] { 1, 2 }; long F() { var sum = 0L; foreach (long a in a) sum += a; return sum; } return F();")] // 3: one that converts
    [InlineData("var a = new[] { (1, 2) }; int F() { var sum = 0; foreach (var (a, b) in a) sum += a + b; return sum; } return F();")] // 3
    [InlineData("var a = new[] { new Point(1, 2) }; int F() { var sum = 0; foreach (var (a, _) in a) sum += a; return sum; } return F();")] // 1
    [InlineData("var a = new[] { (1, (2, 3)) }; int F() { var sum = 0; foreach (var (x, (a, b)) in a) sum += x + a + b; return sum; } return F();")] // 6
    public void WhatALoopGoesOver_IsNotTheItemItDeclares(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }
}
