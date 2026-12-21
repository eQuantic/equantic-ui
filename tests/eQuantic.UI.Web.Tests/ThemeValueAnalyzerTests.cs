using System.Collections.Immutable;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A theme's value that cannot cross is a build error (EQ3108, #2464): the server writes every record a theme
/// carries into the page and the browser revives it, so a record holding a delegate, a node or a service failed
/// where the page was served. The analyzer reads the type handed to <c>ThemeValues.Of</c> and <c>With</c>, and the
/// type a read names, by their symbols.
/// </summary>
public class ThemeValueAnalyzerTests
{
    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: "Probe.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("App", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty("the probe is C# that compiles; only the analyzer may refuse it");
        return await compilation.WithAnalyzers([new ThemeValueAnalyzer()]).GetAnalyzerDiagnosticsAsync();
    }

    private static string Probe(string records, string body) => $$"""
        using System;
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;

        {{records}}

        public static class Probe
        {
            public static object Of(IAppTheme theme, object unknown) => {{body}};
        }
        """;

    private const string Delegate = "public sealed record Inks { public Func<int, ColorToken> Pick { get; init; } = _ => default; }";

    [Theory]
    [InlineData("ThemeValues.Of(new Inks())")]
    [InlineData("ThemeValues.None.With(new Inks())")]
    [InlineData("theme.With(values: [new Inks()])")]
    [InlineData("theme.Value<Inks>()")]
    [InlineData("theme.Values.Get<Inks>()")]
    [InlineData("AppThemeExtensions.Value<Inks>(theme)")]
    public async Task ARecordWithADelegate_IsABuildError_NamingTheMember(string body)
    {
        var diagnostics = await AnalyzeAsync(Probe(Delegate, body));

        var error = diagnostics.Should().ContainSingle().Which;
        error.Id.Should().Be("EQ3108");
        error.Severity.Should().Be(DiagnosticSeverity.Error);
        error.GetMessage().Should().StartWith("'Inks' cannot be a theme's value: its member 'Pick' is 'System.Func<int, eQuantic.UI.Primitives.ColorToken>', a delegate");
    }

    [Fact]
    public async Task AMemberOfARecordItHolds_IsNamedByItsPath()
    {
        var diagnostics = await AnalyzeAsync(Probe("""
            public sealed record Shade(float Alpha, VisualNode Swatch);
            public sealed record Inks { public IReadOnlyList<Shade> Shades { get; init; } = []; }
            """, "ThemeValues.Of(new Inks())"));

        diagnostics.Should().ContainSingle().Which.GetMessage().Should()
            .Contain("its member 'Shades.Swatch' is 'eQuantic.UI.Primitives.VisualNode', abstract");
    }

    [Theory]
    [InlineData("public object Tag { get; init; } = 1;", "'object', an object")]
    [InlineData("public IComparable Order { get; init; } = 1;", "an interface")]
    [InlineData("public DateTime Since { get; init; }", "a type of the platform")]
    [InlineData("public Service Owner { get; init; } = new();", "a class that is not a record")]
    [InlineData("public Dictionary<string, Action> Handlers { get; init; } = new();", "a delegate")]
    public async Task AMemberWithNoFormOnTheWire_IsRefused(string member, string why)
    {
        var diagnostics = await AnalyzeAsync(Probe($"public sealed class Service {{ }} public sealed record Inks {{ {member} }}",
            "ThemeValues.Of(new Inks())"));

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().Contain(why);
    }

    [Fact]
    public async Task ATypeThatIsNotARecordClass_IsRefusedItself()
    {
        var diagnostics = await AnalyzeAsync(Probe("""
            public sealed class Bag { public int Count { get; init; } }
            public readonly record struct Pair(int A, int B);
            """, "ThemeValues.Of(new Bag(), new Pair(1, 2))"));

        diagnostics.OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start).Select(diagnostic => diagnostic.GetMessage())
            .Should().SatisfyRespectively(
            bag => bag.Should().StartWith("'Bag' cannot be a theme's value: 'Bag' is a class that is not a record"),
            pair => pair.Should().StartWith("'Pair' cannot be a theme's value: 'Pair' is a value type"));
    }

    [Fact]
    public async Task ARecordOfTheVocabularysValues_IsData()
    {
        var diagnostics = await AnalyzeAsync(Probe("""
            public enum Tone { Calm, Loud }
            public sealed record Shade(float Alpha, ColorToken Ink);
            public sealed record Inks
            {
                public ColorToken Forest { get; init; }
                public VariantColors Accent { get; init; }
                public TypeStyle Display { get; init; }
                public FontFamily? Face { get; init; }
                public EdgeInsets Padding { get; init; }
                public ShadowSpec Lift { get; init; }
                public MotionSpec Enter { get; init; }
                public Curve Ease { get; init; }
                public float Gap { get; init; }
                public int Count { get; init; }
                public long Big { get; init; }
                public decimal Price { get; init; }
                public double? Ratio { get; init; }
                public bool Dense { get; init; }
                public string Label { get; init; } = "";
                public Tone Tone { get; init; }
                public IReadOnlyList<ColorToken> Ramp { get; init; } = [];
                public Shade[] Shades { get; init; } = [];
                public Dictionary<string, Shade> Named { get; init; } = new();
                public Inks? Next { get; init; }
                public static Func<int> Shared { get; } = () => 1;
                private Func<int> Hidden { get; } = () => 1;
            }
            """, "ThemeValues.Of(new Inks()).With(new Inks())"));

        diagnostics.Should().BeEmpty("every member is data the wire carries, a record that holds itself included, and a "
            + "static or private member is not written");
    }

    [Fact]
    public async Task ARecordOnlyTheRunKnows_OrATypeParameter_IsLeftAlone()
    {
        var diagnostics = await AnalyzeAsync(Probe(Delegate + "\npublic static class Reads { public static T Read<T>(IAppTheme theme) where T : class => theme.Value<T>(); }",
            "ThemeValues.Of(unknown)"));

        diagnostics.Should().BeEmpty("a record handed as an object is the run's, and a type parameter is the caller's, "
            + "which eqc refuses where the read crosses");
    }

    [Fact]
    public async Task AMethodOfAnotherTypeThatSharesTheName_IsNotARead()
    {
        var diagnostics = await AnalyzeAsync(Probe(Delegate + "\npublic static class Bag { public static T? Get<T>() where T : class => null; }",
            "Bag.Get<Inks>()"));

        diagnostics.Should().BeEmpty();
    }
}
