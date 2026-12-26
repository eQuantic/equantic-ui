using eQuantic.UI.Generators;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The generator that writes the hydration manifest: what each component carries from its server
/// render to the browser, named by the member as C# declares it. The server and eqc both read these
/// entries, so they are pinned here as the source they are.
/// </summary>
public class HydrationManifestGeneratorTests
{
    private const string Attribute = "global::eQuantic.UI.Primitives.HydratedMember";
    private const string Kind = "global::eQuantic.UI.Primitives.HydratedMemberKind";

    private static (string Source, IReadOnlyList<Diagnostic> Errors) Run(string appCode)
    {
        var tree = CSharpSyntaxTree.ParseText(appCode, path: "App.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("App", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new HydrationManifestGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _);
        var result = driver.GetRunResult().Results.Single();

        var generated = result.GeneratedSources.Length > 0
            ? result.GeneratedSources[0].SourceText.ToString()
            : "";
        // The manifest is code the app compiles: a typeof the assembly cannot name, or a kind that
        // does not exist, would fail every build that has a prefetching component.
        var errors = updated.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        return (generated, errors);
    }

    private static string Entry(string component, string declaringType, string member, string kind) =>
        $"[assembly: {Attribute}(\"App.{component}\", \"App.{declaringType}\", \"{member}\", {Kind}.{kind})]";

    private static string HandedEntry(string component, string declaringType, string member) =>
        $"[assembly: global::eQuantic.UI.Primitives.HandedMember(\"App.{component}\", \"App.{declaringType}\", \"{member}\")]";

    private const string Prices = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace App;

        public abstract class LoadingPage : StatelessComponent
        {
            protected string _status = "";
        }

        public sealed class Prices(string symbol, string currency, IClock clock) : LoadingPage, IServerPrefetch
        {
            private decimal _price;
            public long Downloads { get; private set; }
            private readonly string _label = currency.ToUpperInvariant();
            public Action? OnRefresh { get; set; }
            private readonly IClock _clock = clock;

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                _price = 1;
                Downloads = 42;
                symbol = symbol.Trim();
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context) => null!;
        }

        public sealed class Badge(string text) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => text.Length > 0 ? null! : null!;
        }
        """;

    [Fact]
    public void AField_AnAutoProperty_AndACapturedParameter_AreEachDescribedAsCSharpDeclaresThem()
    {
        var (source, errors) = Run(Prices);

        errors.Should().BeEmpty();
        source.Should().Contain(Entry("Prices", "Prices", "_price", "Field"))
            .And.Contain(Entry("Prices", "Prices", "Downloads", "Property"))
            .And.Contain(Entry("Prices", "Prices", "symbol", "CapturedParameter"));
    }

    [Fact]
    public void AParameterReadOnlyInAnInitializer_IsNotCaptured_AndItsFieldIsWhatCrosses()
    {
        // `currency` runs during construction, into `_label`; the C# compiler gives it no field of its
        // own, so there is nothing to describe for it but the field it fills.
        var (source, _) = Run(Prices);

        source.Should().Contain(Entry("Prices", "Prices", "_label", "Field"))
            .And.NotContain("\"currency\"");
    }

    [Fact]
    public void ADelegate_AndADependencyTheBrowserResolves_DoNotCross()
    {
        var (source, _) = Run(Prices);

        source.Should().NotContain("\"OnRefresh\"")
            .And.NotContain("\"_clock\"")
            .And.NotContain("\"clock\"");
    }

    [Fact]
    public void AnAppBase_IsDescribedAsTheTypeThatDeclaresTheMember()
    {
        var (source, _) = Run(Prices);

        source.Should().Contain(Entry("Prices", "LoadingPage", "_status", "Field"));
    }

    [Fact]
    public void WhatAParentHands_IsNamed_AndWhatTheComponentHoldsForItselfIsNot()
    {
        // `symbol` is captured and `_label` is made from an argument. A parent may hand a clock, which the browser
        // resolves, and a delegate, which it makes anew on every build: neither says whose the data is.
        var (source, errors) = Run(Prices);

        errors.Should().BeEmpty();
        source.Split('\n').Where(line => line.Contains("HandedMember(", StringComparison.Ordinal)).Select(line => line.TrimEnd())
            .Should().Equal(HandedEntry("Prices", "Prices", "_label"), HandedEntry("Prices", "Prices", "symbol"));
    }

    [Fact]
    public void WhatAParentHands_IsNamed_ThoughItNeverCrosses_AndThroughAPropertysOwnField()
    {
        var (source, errors) = Run("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public interface IClock { }

            public abstract class Titled : StatelessComponent
            {
                private string _title = "";
                public string Title { get => _title; set => _title = value.Trim(); }
            }

            public sealed class Marked : Titled, IServerPrefetch
            {
                public IClock? Clock { get; set; }
                public string Seen { get; private set; } = "";

                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                { Seen = "x"; return Task.CompletedTask; }

                public override VisualNode Build(ComponentContext context) => null!;
            }

            public sealed class Warmed : StatelessComponent, IServerPrefetch
            {
                public IClock? Clock { get; set; }

                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;

                public override VisualNode Build(ComponentContext context) => null!;
            }
            """);

        errors.Should().BeEmpty();
        source.Should().Contain(HandedEntry("Marked", "Marked", "Clock"))
            .And.Contain(HandedEntry("Marked", "Titled", "_title"))
            .And.NotContain(HandedEntry("Marked", "Marked", "Seen"))
            // Nothing of it crosses, so there is nothing to say whose it is.
            .And.NotContain("App.Warmed");
    }

    /// <summary>A server value the browser never reads is in no twin, so no page is told by it, a generic base's as any
    /// other's: the page's chain holds the base's parameter as the page closes it.</summary>
    [Theory]
    [InlineData("Base<T>(Db db, T start)", "Base<int>(db, 3)")]
    [InlineData("Base(Db db, int start)", "Base(db, 3)")]
    public void AServerValueTheBrowserNeverReads_IsNotNamedAsHanded(string @base, string over)
    {
        var (source, errors) = Run($$"""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Db { public int Count() => 1; }

            public abstract class {{@base}} : StatelessComponent, IServerPrefetch
            {
                private int _count;
                protected string Shown => _count + " " + start;

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                { _count = db.Count(); return Task.CompletedTask; }
            }

            [Page("/me")]
            public sealed class Me(Db db) : {{over}}
            {
                public override VisualNode Build(ComponentContext context) => new Text(Shown, TypeRole.BodyM);
            }
            """);

        errors.Should().BeEmpty();
        source.Split('\n').Where(line => line.Contains("HandedMember(", StringComparison.Ordinal))
            .Should().ContainSingle().Which.Should().Contain("\"start\"");
    }

    [Fact]
    public void AnAssemblyWithALoader_SaysItsManifestWasWritten_EvenWhereItNamesNothing()
    {
        const string mark = "AssemblyMetadataAttribute(\"eQuantic.HydrationManifest\", \"written\")";

        var (named, _) = Run(Prices);
        var (empty, errors) = Run("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Warmed : StatelessComponent, IServerPrefetch
            {
                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;

                public override VisualNode Build(ComponentContext context) => null!;
            }
            """);
        var (none, _) = Run("""
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Badge(string text) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(text);
            }
            """);

        errors.Should().BeEmpty();
        named.Should().Contain(mark);
        empty.Should().Contain(mark).And.NotContain("App.Warmed");
        none.Should().BeEmpty("nothing of an app with no loader crosses this way");
    }

    [Fact]
    public void AComponentThatDoesNotPrefetch_CarriesNothing()
    {
        var (source, _) = Run(Prices);

        source.Should().NotContain("\"App.Badge\"");
    }

    [Fact]
    public void APrivateNestedComponent_IsNamedAsTheRuntimeNamesIt()
    {
        // An assembly attribute cannot reach a private nested type with typeof, and a component may be
        // one, so a type is named by the name Type.FullName gives it.
        var (source, errors) = Run("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Shell : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => null!;

                private sealed class Summary : StatelessComponent, IServerPrefetch
                {
                    private int _count;
                    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                    { _count = 3; return Task.CompletedTask; }
                    public override VisualNode Build(ComponentContext context) => null!;
                }
            }
            """);

        errors.Should().BeEmpty();
        source.Should().Contain(Entry("Shell+Summary", "Shell+Summary", "_count", "Field"));
    }

    [Fact]
    public void APropertyThatKeepsItsStoreThroughField_IsDescribedAsTheStore()
    {
        // Its setter halves what it is given, so hydrating through the setter would halve the value the
        // getter answered again: the store crosses, and a pure auto-property stays a property.
        var (source, errors) = Run("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Halves : StatelessComponent, IServerPrefetch
            {
                public int Half { get; set => field = value / 2; }
                public int Whole { get; set; }

                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                { Half = 84; Whole = 84; return Task.CompletedTask; }

                public override VisualNode Build(ComponentContext context) => null!;
            }
            """);

        errors.Should().BeEmpty();
        source.Should().Contain(Entry("Halves", "Halves", "Half", "BackingField"))
            .And.Contain(Entry("Halves", "Halves", "Whole", "Property"));
    }

    [Fact]
    public void AnAutoPropertyADerivedTypeCanOverride_IsDescribedAsTheStore()
    {
        // Its accessors are the most derived type's: read through them, the base's value crossed as the override's.
        var (source, errors) = Run("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public abstract class Heading : StatelessComponent
            {
                public virtual int Level { get; set; }
                public abstract int Rank { get; set; }
                public virtual int Computed => 1;
            }

            public sealed class Title : Heading, IServerPrefetch
            {
                public override int Level { get; set; }
                public override int Rank { get; set; }

                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                { Level = 2; base.Level = 1; Rank = 3; return Task.CompletedTask; }

                public override VisualNode Build(ComponentContext context) => null!;
            }
            """);

        errors.Should().BeEmpty();
        source.Should().Contain(Entry("Title", "Heading", "Level", "BackingField"))
            .And.Contain(Entry("Title", "Title", "Level", "BackingField"))
            .And.Contain(Entry("Title", "Title", "Rank", "BackingField"));
        source.Should().NotContain(Entry("Title", "Heading", "Rank", "BackingField")).And.NotContain("Computed");
    }

    [Fact]
    public void AnythingThatPrefetches_IsDescribed_WhateverItDerivesFrom()
    {
        // An escape-hatch page prefetches without being a write-once component; its state crosses all
        // the same, so what decides is the prefetch, not the base.
        var (source, _) = Run("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace App;

            public class Loader : IServerPrefetch
            {
                private string _loaded = "";
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                { _loaded = "x"; return Task.CompletedTask; }
            }
            """);

        source.Should().Contain(Entry("Loader", "Loader", "_loaded", "Field"));
    }
}
