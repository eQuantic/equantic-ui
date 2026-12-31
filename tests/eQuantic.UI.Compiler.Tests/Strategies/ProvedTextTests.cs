using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// Which <c>string</c> is added to a text as it is, and which is read as itself or as the empty text (#2894): one proof to a row, and beside
/// it what looks like that proof and is none. What each answers is <c>ATextThatHoldsNoneConformanceTests</c>' to say.
/// </summary>
public class ProvedTextTests
{
    [Theory]
    [InlineData("string Name = \"\";", "Name", false)]
    [InlineData("const string Name = \"x\";", "Name", true)]
    [InlineData("static readonly string Name = \"x\";", "Name", false)]
    [InlineData("static string Name { get; } = \"x\";", "Name", false)]
    [InlineData("readonly string Name = \"x\";", "Name", false)]
    [InlineData("string Name => \"x\" + 1;", "Name", true)]
    [InlineData("string Name { get { if (Flag) return \"y\"; return $\"{1}\"; } } bool Flag;", "Name", true)]
    [InlineData("string Name { get { if (Flag) return Other; return \"x\"; } } bool Flag; string Other = null!;", "Name", false)]
    [InlineData("public virtual string Name => \"x\";", "Name", false)]
    [InlineData("string Name(int n) => n > 0 ? \"x\" + Name(n - 1) : \"\";", "Name(1)", true)]
    [InlineData("string Name(int n) => n > 0 ? Name(n - 1) : Last; string Last = null!;", "Name(1)", false)]
    [InlineData("string Name() { System.Func<string> other = () => null!; return \"x\"; }", "Name()", true)]
    [InlineData("string Name(string? given) => given ?? \"x\";", "Name(null)", true)]
    [InlineData("string Name(string? given) => given ?? throw new System.Exception();", "Name(null)", true)]
    [InlineData("string Name(string given) => given;", "Name(\"x\")", false)]
    [InlineData("string Name<T>(T given) => given is string s ? s : \"x\";", "Name(1)", true)]
    [InlineData("string Name = null!;", "Name[1..]", true)]
    [InlineData("public class Base { public virtual string Name => \"x\"; } public class Heir : Base { public override string Name => \"x\"; } Heir Held = new();", "Held.Name", false)]
    [InlineData("public class Base { public virtual string Name => \"x\"; } public sealed class Heir : Base { public override string Name => \"x\"; } Heir Held = new();", "Held.Name", true)]
    [InlineData("public class Base { public virtual string Name => \"x\"; } public class Heir : Base { public sealed override string Name => \"x\"; } Heir Held = new();", "Held.Name", true)]
    [InlineData("public class Base { public virtual string Name() => \"x\"; } Base Held = new();", "Held.Name()", false)]
    [InlineData("public struct Token { public override string ToString() => \"x\"; } Token Held = default;", "Held.ToString()", true)]
    [InlineData("string Name(string? given) { if (given is null) return \"\"; return given; }", "Name(null)", true)]
    [InlineData("string Name() { string? Other() => null; Other(); return \"x\"; }", "Name()", true)]
    [InlineData("public struct Token { public static implicit operator string(Token t) => \"x\"; } Token? Held = null;", "(string?)Held", false)]
    [InlineData("public struct Token { public static implicit operator string(Token t) => \"x\"; } Token Held = default;", "(string)Held", true)]
    [InlineData("public sealed class Cut { public int Length => 2; public string Slice(int start, int length) => null!; } Cut Name = new();", "Name[..1]", false)]
    public void AMemberOfTheApps_IsAskedWhatItAnswers(string member, string read, bool isProved) =>
        TestHelper.ConvertClass($"#nullable enable\n{member}\nstring Of() => \"-\" + {read};").Contains("?? ''").Should().Be(!isProved);

    /// <summary>A library does not see the class of an app that answers none, so an abstract one is believed where it says it may.</summary>
    [Theory]
    [InlineData("string?", true)]
    [InlineData("string", false)]
    public void AnAbstractToString_IsWhatItsTypeSays(string answered, bool isGuarded) =>
        TestHelper.ConvertClass($"#nullable enable\npublic abstract class Shape {{ public abstract override {answered} ToString(); }}\n"
                + "string Of(Shape shape) => shape + \"-\";")
            .Contains("$eq.text.plain(shape)").Should().Be(isGuarded);

    /// <summary>.NET's own is believed where it says it answers a text, and a <c>Lazy</c> says what its value does.</summary>
    [Theory]
    [InlineData("System.Lazy<string>", true)]
    [InlineData("System.Version", false)]
    public void AToStringOfDotNets_IsWhatItsTypeSays(string type, bool isGuarded) =>
        TestHelper.ConvertClass($"#nullable enable\nstring Of({type} held) => held + \"-\";").Contains("$eq.text.plain(held)").Should().Be(isGuarded);

    /// <summary>An object is asked as a text is: one the code makes, tests or stands in is there, and one it is handed is not said to be.</summary>
    [Theory]
    [InlineData("string Of() => \"-\" + new Shape();", false)]
    [InlineData("string Of() { var made = new Shape(); return \"-\" + made; }", false)]
    [InlineData("string Of(object o) => o is Shape shape ? \"-\" + shape : \"\";", false)]
    [InlineData("string Of(Shape shape) => \"-\" + shape;", true)]
    [InlineData("string Of(Shape[] shapes) => $\"{shapes[0]}\";", true)]
    [InlineData("Shape Held = new(); string Of() => \"-\" + Held;", true)]
    [InlineData("string Of() { try { return \"\"; } catch (System.InvalidOperationException e) { return \"-\" + e; } }", false)]
    public void AnObject_IsAskedWhetherItIsThere(string member, bool isGuarded) =>
        TestHelper.ConvertClass($"#nullable enable\npublic class Shape {{ public override string ToString() => \"s\"; }}\n{member}")
            .Contains("?? ''").Should().Be(isGuarded);

    /// <summary>A record's text is C#'s own to write, unless the app wrote one that may answer none.</summary>
    [Theory]
    [InlineData("public record Shape(int N);", false)]
    [InlineData("public record Shape(int N) { public override string ToString() => null!; }", true)]
    public void ARecordsText_IsWhatCSharpWrites(string declared, bool isGuarded) =>
        TestHelper.ConvertClass($"#nullable enable\n{declared}\nstring Of(Shape shape) => shape + \"-\";").Contains("$eq.text.plain(shape)").Should().Be(isGuarded);

    /// <summary>An object or nothing is no text on its own: what asks for one, and adds it to nothing, makes it.</summary>
    [Fact]
    public void AnObjectThatMayNotBeThere_IsMadeAText_WhereNothingIsAddedToIt() =>
        TestHelper.ConvertClass("#nullable enable\npublic class Shape { public override string ToString() => \"s\"; }\nint Of(Shape shape) => System.Convert.ToString(shape)!.Length;")
            .Should().Contain("String(shape ?? '')");

    [Fact]
    public void AnObjectsOwnText_AsksNothingOfItself() =>
        TestHelper.ConvertClass("public override string ToString() => \"s\"; string Of() => \"-\" + this;").Should().Contain("'-' + this").And.NotContain("??");

    /// <summary>What a method claims of the value it takes is no test, by whatever part of the code it takes it: an <c>await</c>, a loop and a
    /// member of .NET's a type of the app's may answer among them. A value beside it is asked as before.</summary>
    [Theory]
    [InlineData("async System.Threading.Tasks.Task<string> Of() { string? x = One(); await x; return \"-\" + x; }", false)]
    [InlineData("async System.Threading.Tasks.Task<string> Of() { string? x = One(); if (x is null) return \"\"; await Later(x); return \"-\" + x; }", true)]
    [InlineData("string Of() { string? x = One(); foreach (var each in x) { } return \"-\" + x; }", true)]
    [InlineData("string Of() { Held? x = null; foreach (var each in x) { } return \"-\" + x; }", false)]
    [InlineData("async System.Threading.Tasks.Task<string> Of() { Shut? x = null; await x; return \"-\" + x; }", false)]
    [InlineData("string Of() { Shut? x = null; foreach (var each in x) { } return \"-\" + x; }", false)]
    [InlineData("string Of<T>() where T : System.IParsable<T> { string? x = One(); return T.TryParse(x, null, out var made) ? \"-\" + x : \"\"; }", false)]
    [InlineData("string Of() { string? x = One(); return int.TryParse(x, out var made) ? \"-\" + x : \"\"; }", true)]
    public void WhatAMethodClaimsOfAValue_IsNoTest(string member, bool isProved) =>
        TestHelper.ConvertClass($$"""
            #nullable enable
            {{member}}
            static string? One() => null; static System.Threading.Tasks.Task Later(string x) => System.Threading.Tasks.Task.CompletedTask;
            }
            public class Held { public override string ToString() => "h"; }
            public class Shut { public override string ToString() => "s"; }
            public static class Claims
            {
                extension([System.Diagnostics.CodeAnalysis.NotNull] Shut? s)
                {
                    public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() => default;
                    public List<int>.Enumerator GetEnumerator() => default;
                }
                public static System.Runtime.CompilerServices.TaskAwaiter GetAwaiter([System.Diagnostics.CodeAnalysis.NotNull] this string? s) => default;
                public static List<int>.Enumerator GetEnumerator([System.Diagnostics.CodeAnalysis.NotNull] this Held? s) => default;
            """).Contains("?? ''").Should().Be(!isProved);

    [Theory]
    [InlineData("var x = \"a\".Trim();", "x", true)]
    [InlineData("var x = string.Empty;", "x", true)]
    [InlineData("var x = new System.Exception(\"a\");", "x.Message", false)]
    [InlineData("var x = new System.Collections.Generic.List<string> { \"a\" };", "x[0]", false)]
    [InlineData("System.Func<string> x = () => null!;", "x()", false)]
    [InlineData("object o = \"a\"; if (o is not string x) return;", "x", true)]
    [InlineData("string? x = One(); if (x is null) return;", "x", true)]
    [InlineData("string? x = One(); if (x is null) return; x = Two();", "x", false)]
    [InlineData("string? x = One(); if (x is null) return; void Empty() => x = null; Empty();", "x", false)]
    [InlineData("string? x = One(); x ??= \"b\";", "x", true)]
    [InlineData("string? x = One();", "(x ??= \"b\")", true)]
    [InlineData("string x = \"a\"; Fill(ref x);", "x", false)]
    [InlineData("var x = \"a\"; ref string y = ref x; y = null!;", "x", false)]
    [InlineData("var x = \"a\"; var z = \"b\"; ref string y = ref z; y = ref x; y = null!;", "x", false)]
    [InlineData("var x = \"a\"; ref string y = ref x;", "y", false)]
    [InlineData("var x = \"a\"; ref string y = ref x; y = \"b\"; x = null!;", "y", false)]
    [InlineData("var x = \"a\"; for (var i = 0; i < 2; i++) x = x + i;", "x", true)]
    [InlineData("var x = \"a\"; for (var i = 0; i < 2; i++) x = i > 0 ? x : \"b\";", "x", true)]
    [InlineData("object o = 5; var x = o as string;", "x", false)]
    [InlineData("object o = 5; if (o as string is not { } x) return;", "x", true)]
    [InlineData("var x = \"a\" as string;", "x", true)]
    [InlineData("string? x = One(); if (x != Two()) return;", "x", false)]
    [InlineData("string? x = One(); if (x != \"b\") return;", "x", true)]
    [InlineData("string? x = One(); if (x?.Length != Two().Length) return;", "x", true)]
    [InlineData("string? x = One(); System.Diagnostics.Debug.Assert(x is not null);", "x", false)]
    [InlineData("string? x = One(); if (string.IsNullOrEmpty(x)) return;", "x", true)]
    [InlineData("string? x = One(); if (x is null) return; System.Func<string> later = () => \"b\" + x;", "x", true)]
    [InlineData("string? x; x = One(); if (x is null) return; System.Func<string> later = () => \"b\" + x;", "x", false)]
    [InlineData("foreach (var x in new[] { \"a\", One() }) if (x is not null)", "x", true)]
    [InlineData("foreach (var x in new string[] { \"a\", \"b\" })", "x", true)]
    [InlineData("foreach (var x in new string[] { \"a\", Two() })", "x", false)]
    [InlineData("foreach (var x in new string[] { \"a\", One() })", "x", false)]
    [InlineData("foreach (var x in new System.Collections.Generic.List<string> { Two() }.ToArray())", "x", false)]
    [InlineData("foreach (var x in \"a b\".Split(' '))", "x", true)]
    [InlineData("var x = 1 switch { 1 => \"a\", _ => \"b\" };", "x", true)]
    [InlineData("var x = 1 switch { 1 => \"a\", _ => Two() };", "x", false)]
    [InlineData("string y;", "(y = \"a\")", true)]
    [InlineData("string y;", "(y = Two())", false)]
    [InlineData("var x = System.Convert.ToString((object?)One());", "x", false)]
    [InlineData("if (!(\"a\".Trim() is var x)) return;", "x", true)]
    [InlineData("if (!(Two() is var x)) return;", "x", false)]
    [InlineData("if (!(\"a\".Trim() is { Length: > 0 } and var x)) return;", "x", true)]
    [InlineData("", "(\"a\".Trim() switch { var x => \"b\" + x })", true)]
    [InlineData("switch (\"a\".Trim()) { case var x: Take(\"b\" + x); break; }", "\"c\"", true)]
    [InlineData("if (!((Two(), \"a\".Trim()) is (var y, var x))) return;", "x", true)]
    [InlineData("if (!((\"a\".Trim(), Two()) is (var y, var x))) return;", "x", false)]
    [InlineData("var (y, x) = (\"a\", Two());", "x", false)]
    [InlineData("Give(out string x); if (x.Length > 1) x = \"b\";", "x", false)]
    [InlineData("var (x, n) = new Apart();", "x", false)]
    [InlineData("string? x = new Apart(); if (x is null) return;", "x", true)]
    [InlineData("Apart? a = Whole(); string x = a;", "x", false)]
    [InlineData("string? x = One(); var g = new Apart(); g += x;", "x", false)]
    [InlineData("string? x = One(); var g = new Apart(); g -= x;", "x", false)]
    [InlineData("string? x = One(); var g = new Apart(); var h = g + x;", "x", false)]
    public void AVariable_IsAskedForEachOfItsValues(string statements, string read, bool isProved) =>
        TestHelper.ConvertClass($"#nullable enable\nvoid Of() {{ {statements} Take(\"-\" + {read}); }}\n"
                + "void Take(string text) { } void Fill(ref string text) { } void Give(out string text) => text = null!; string? One() => null; string Two() => null!; Apart? Whole() => null;\n}\n"
                + "public class Apart { public void Deconstruct(out string text, out int number) { text = null!; number = 1; }\n"
                + "public static implicit operator string?(Apart? a) => null; public static Apart operator +(Apart a, [System.Diagnostics.CodeAnalysis.NotNull] string? text) => a;\n"
                + "public void operator -=([System.Diagnostics.CodeAnalysis.NotNull] string? text) { }")
            .Contains("?? ''").Should().Be(!isProved);
}
