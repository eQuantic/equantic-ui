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
    [InlineData("string x = \"a\"; Fill(ref x);", "x", false)]
    [InlineData("var x = \"a\"; ref string y = ref x; y = null!;", "x", false)]
    [InlineData("var x = \"a\"; var z = \"b\"; ref string y = ref z; y = ref x; y = null!;", "x", false)]
    [InlineData("var x = \"a\"; ref string y = ref x;", "y", false)]
    [InlineData("var x = \"a\"; for (var i = 0; i < 2; i++) x = x + i;", "x", true)]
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
    public void AVariable_IsAskedForEachOfItsValues(string statements, string read, bool isProved) =>
        TestHelper.ConvertClass($"#nullable enable\nvoid Of() {{ {statements} Take(\"-\" + {read}); }}\n"
                + "void Take(string text) { } void Fill(ref string text) { } string? One() => null; string Two() => null!;")
            .Contains("?? ''").Should().Be(!isProved);
}
