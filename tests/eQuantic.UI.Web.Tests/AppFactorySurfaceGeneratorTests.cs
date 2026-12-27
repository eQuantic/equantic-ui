using eQuantic.UI.Generators;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The generator that gives an APP's own components the same declarative surface the SDK's have.
/// It is what turns a convention a developer must learn — write a factory class, keep it in step —
/// into a build that already knows.
/// </summary>
public class AppFactorySurfaceGeneratorTests
{
    private static (string Source, IReadOnlyList<Diagnostic> Diagnostics) Run(string appCode) =>
        RunCompiled(appCode) is var (source, diagnostics, _) ? (source, diagnostics) : default;

    /// <summary>The surface for <paramref name="appCode"/>, and the errors of the app compiled with it.</summary>
    private static (string Source, IReadOnlyList<Diagnostic> Diagnostics, IReadOnlyList<Diagnostic> Errors) RunCompiled(
        string appCode, string? secondFile = null, string assemblyName = "App", string? factories = null, bool warningsAsErrors = false)
    {
        var trees = new List<SyntaxTree> { CSharpSyntaxTree.ParseText(appCode, path: "App.cs") };
        if (secondFile is not null) trees.Add(CSharpSyntaxTree.ParseText(secondFile, path: "Second.cs"));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.PageAttribute).Assembly.Location));
        var compilation = CSharpCompilation.Create(assemblyName, trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true,
                generalDiagnosticOption: warningsAsErrors ? ReportDiagnostic.Error : ReportDiagnostic.Default));

        var driver = CSharpGeneratorDriver.Create([new AppFactorySurfaceGenerator().AsSourceGenerator()], optionsProvider: new Properties(factories))
            .RunGeneratorsAndUpdateCompilation(compilation, out var withSurface, out _);
        var result = driver.GetRunResult().Results.Single();

        var generated = result.GeneratedSources.Length > 0
            ? result.GeneratedSources[0].SourceText.ToString()
            : "";
        var errors = withSurface.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        return (generated, result.Diagnostics, errors);
    }

    /// <summary>The project's compiler-visible property as the compiler hands it: the value it was given, or nothing at all.</summary>
    private sealed class Properties(string? factories) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(factories);
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Values(string? factories) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value) =>
                (value = key == "build_property.EqGenerateFactorySurface" ? factories : null) is not null;
        }
    }

    /// <summary>
    /// The app's surface reaches every file through a <c>global using static</c>, so its namespace is nobody's to type,
    /// and components that share none still have one (#2744): a screen linked from another app's folder keeps that
    /// app's namespace, and with it in the project no component had a factory, with no word said. The surface then lives
    /// under the assembly's name, written the way .NET names a root namespace.
    /// </summary>
    [Theory]
    [InlineData("Shop.Desk", "Shop.Desk")]
    [InlineData("my-shop", "my_shop")]
    [InlineData("3d.new", "_3d._new")]
    public void ComponentsThatShareNoNamespace_HaveTheirFactories_UnderTheAssemblysName(string assembly, string surface)
    {
        var (source, _, errors) = RunCompiled("""
            using eQuantic.UI.Primitives;

            namespace Till.Screens
            {
                public sealed class Desk : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => Seal(24);
                }
            }
            """, """
            using eQuantic.UI.Primitives;

            namespace Brand
            {
                public sealed class Seal(float size) : StatelessComponent
                {
                    public float Size { get; } = size;
                    public override VisualNode Build(ComponentContext context) => new Text("seal " + Size);
                }
            }
            """, assembly);

        errors.Should().BeEmpty();
        source.Should().Contain($"global using static {surface}.AppUI;").And.Contain($"namespace {surface};");
    }

    /// <summary>
    /// <c>EqGenerateFactorySurface</c> is read here, by the generator it names, and an unwritten one, which the compiler
    /// hands over as an empty value, asks for the factories as no value does.
    /// </summary>
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    public void AnAppThatTurnsTheSurfaceOff_GetsNone(string? written, bool expected)
    {
        var (source, _, _) = RunCompiled("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Seal : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text("seal");
            }
            """, factories: written);

        (source.Length > 0).Should().Be(expected);
    }

    /// <summary>
    /// A nullable parameter stays nullable in the factory. It did not: FullyQualifiedFormat drops
    /// the <c>?</c>, so `string? eyebrow = null` was emitted as `string eyebrow = null` — CS8625
    /// in every consumer with nullable enabled, raised against generated code they cannot edit,
    /// and a build failure outright for anyone treating warnings as errors. The consumer site
    /// carried eight of these.
    /// </summary>
    [Fact]
    public void NullableParameter_KeepsItsAnnotation_AndTheOutputCompilesClean()
    {
        var (source, _) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Faq : StatelessComponent
            {
                public Faq(string? eyebrow = null, string? headline = null,
                    (string Question, string Answer)[]? items = null, bool withContactRow = true)
                {
                    Eyebrow = eyebrow; Headline = headline; Items = items; WithContactRow = withContactRow;
                }
                public string? Eyebrow { get; init; }
                public string? Headline { get; init; }
                public (string Question, string Answer)[]? Items { get; init; }
                public bool WithContactRow { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text(Eyebrow ?? "");
            }
            """);

        source.Should().Contain("string? eyebrow = null");
        source.Should().Contain("string? headline = null");
        source.Should().NotContain("string eyebrow = null");
    }

    /// <summary>
    /// A component whose caller sets a <c>required</c> member has no factory (#2744): a factory takes the constructor's
    /// parameters, so the one written for it built <c>new Tile()</c> with the title missing, and the app stopped at
    /// CS9035 in a file nobody wrote. It is composed as C# composes any such type. A constructor that says it sets the
    /// members leaves nothing to the caller, and its component keeps the factory.
    /// </summary>
    [Fact]
    public void AComponentWithAMemberItsCallerMustSet_IsComposedWithNew_AndTheAppCompiles()
    {
        var (source, diagnostics, errors) = RunCompiled("""
            using System.Diagnostics.CodeAnalysis;
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Tile : StatelessComponent
            {
                public required string Title { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text(Title);
            }

            public abstract class Named : StatelessComponent
            {
                public required string Name;
            }

            public sealed class Badge(int count) : Named
            {
                public override VisualNode Build(ComponentContext context) => new Text(Name + count);
            }

            public sealed class Seal : StatelessComponent
            {
                [SetsRequiredMembers]
                public Seal(string maker) => Maker = maker;
                public required string Maker { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text(Maker);
            }

            public sealed class Stamp : StatelessComponent
            {
                [UiFactory, SetsRequiredMembers]
                public Stamp(string maker) => Maker = maker;
                public Stamp(string maker, int year) { }
                public required string Maker { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text(Maker);
            }

            public sealed class Mark : StatelessComponent
            {
                [SetsRequiredMembers]
                public Mark(string maker) => Maker = maker;
                public Mark(string maker, int year) { }
                public required string Maker { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text(Maker);
            }

            public static class Screen
            {
                public static VisualNode[] All() =>
                    [new Tile { Title = "a" }, new Badge(2) { Name = "b" }, Seal("c"), Stamp("d"), new Mark("e")];
            }
            """);

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
        source.Should().Contain("Seal(string maker, string? key = null)").And.Contain("Stamp(string maker, string? key = null)")
            .And.NotContain("Tile(").And.NotContain("Badge(")
            .And.NotContain("Mark(", "the constructor mirrored is the widest, and it leaves the member to the caller");
    }

    /// <summary>
    /// A constructor that takes a variable of its caller's, or a pointer, is one no factory can call, and the one written for
    /// it stopped the app (CS1620, CS0214, #2744). Its component is composed with <c>new</c>. An <c>in</c> parameter takes a
    /// value, so its component keeps the factory.
    /// </summary>
    [Fact]
    public void AComponentThatTakesItsCallersVariable_IsComposedWithNew_AndTheAppCompiles()
    {
        var (source, _, errors) = RunCompiled("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Counted : StatelessComponent
            {
                public Counted(ref int seen) => seen++;
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }

            public sealed class Said : StatelessComponent
            {
                public Said(out string said) => said = "x";
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }

            public sealed class Watched : StatelessComponent
            {
                public Watched(ref readonly int seen) { }
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }

            public sealed unsafe class Raw : StatelessComponent
            {
                public Raw(int* at) { }
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }

            public sealed class Given(in int seen) : StatelessComponent
            {
                private readonly int _seen = seen;
                public override VisualNode Build(ComponentContext context) => new Text("x" + _seen);
            }

            public static class Screen
            {
                public static VisualNode[] All()
                {
                    var seen = 1;
                    return [new Counted(ref seen), new Said(out var said), Watched(seen), Given(seen)];
                }
            }
            """, warningsAsErrors: true);

        errors.Should().BeEmpty(source);
        source.Should().Contain("Given(int seen, string? key = null)").And.Contain("Watched(int seen, string? key = null)")
            .And.NotContain("Counted(").And.NotContain("Said(").And.NotContain("Raw(");
    }

    /// <summary>
    /// An app that treats warnings as errors builds with its surface (#2744). The generated file names every component and
    /// every parameter's type whether the app uses them or not, so what C# has to say of them stopped the app in a file
    /// nobody wrote. What the component's author says to whoever builds one, <c>[Obsolete]</c> or <c>[Experimental]</c>, is
    /// said by the factory to the screen that calls it, as <c>new</c> says it.
    /// </summary>
    [Fact]
    public void AnAppWhoseWarningsAreErrors_BuildsWithItsSurface_AndItsCallsAreTold()
    {
        const string Components = """
            using System.Diagnostics.CodeAnalysis;
            using eQuantic.UI.Primitives;

            namespace Demo
            {
                [System.Obsolete("Use \"Tile\".", DiagnosticId = "SHOP1")]
                public sealed class Old(string text) : StatelessComponent
                {
                    public const int Wide = 2;
                    public override VisualNode Build(ComponentContext context) => new Text(text);
                }

                [System.Obsolete("Gone.", true)]
                public sealed class Gone : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text("x");
                }

                public sealed class Tile : StatelessComponent
                {
                    [System.Obsolete]
                    public Tile(string text, int span) { }
                    public Tile(string text) { }
                    public override VisualNode Build(ComponentContext context) => new Text("x");
                }

                [System.Obsolete("The shelf is gone.", DiagnosticId = "SHOP4")]
                public static class Shelf
                {
                    public sealed class Tag(string text) : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => new Text(text);
                    }
                }

                [Experimental("SHOP2")]
                public sealed class Early(string text) : StatelessComponent
                {
                    public static string Named => "early";
                    public override VisualNode Build(ComponentContext context) => new Text(text);
                }

                [Experimental("SHOP3")]
                public sealed class Trial { }

            #pragma warning disable SHOP3
                public sealed class Tried(Trial? trial = null, string text = null!) : StatelessComponent
                {
                    private readonly Trial? _trial = trial;
                    public override VisualNode Build(ComponentContext context) => new Text(text + _trial);
                }
            #pragma warning restore SHOP3
            }

            #nullable disable
            namespace Demo
            {
                public sealed class Plain(string text = null) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text(text);
                }
            }
            """;

        var (source, diagnostics, errors) = RunCompiled(Components, warningsAsErrors: true);
        errors.Should().BeEmpty(source);
        diagnostics.Should().BeEmpty();

        // A second file calls each of them, and is told what a `new` there would be.
        foreach (var (call, constructed, told) in new[]
                 {
                     ("Old(\"a\")", "Old(\"a\")", "SHOP1"), ("Gone()", "Gone()", "CS0619"), ("Tile(\"a\", 2)", "Tile(\"a\", 2)", "CS0612"),
                     ("Early(\"a\")", "Early(\"a\")", "SHOP2"), ("Tag(\"a\")", "Shelf.Tag(\"a\")", "SHOP4"),
                 })
            foreach (var written in new[] { call, "new " + constructed })
                RunCompiled(Components, $"namespace Demo; public static class Screen {{ public static object First() => {written}; }}", warningsAsErrors: true)
                    .Errors.Select(error => error.Id).Distinct().Should().Equal([told], written);
        RunCompiled(Components, "namespace Demo; public static class Screen { public static object[] All() => [Tried(), Plain()]; }", warningsAsErrors: true)
            .Errors.Should().BeEmpty();
    }

    /// <summary>A parameter named by a word of C#'s own is written as the constructor writes it.</summary>
    [Fact]
    public void AParameterNamedByAKeyword_IsWrittenWithItsSign()
    {
        var (source, _, errors) = RunCompiled("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Entry(string @event, bool @checked = false) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(@event + @checked);
            }

            public static class Screen
            {
                public static VisualNode First() => Entry("opened", @checked: true);
            }
            """);

        errors.Should().BeEmpty();
        source.Should().Contain("Entry(string @event, bool @checked = false, string? key = null) => new global::Demo.Entry(@event, @checked)");
    }

    /// <summary>
    /// A default is written so that a call which leaves it out builds what the constructor alone builds (#2744): a text
    /// or a character with one that has to be escaped, a number no literal writes, and an enum's value where the
    /// parameter is nullable or the value is flags with no member of their own. Each of the first ones stopped the app
    /// in the generated file, and the last one built with another value and said nothing.
    /// </summary>
    [Theory]
    [InlineData("string text = \"a\\n\\\"b\\\\\"", "string text = \"a\\n\\\"b\\\\\"")]
    [InlineData("char mark = '\\''", "char mark = '\\''")]
    [InlineData("char mark = '\\\\'", "char mark = '\\\\'")]
    [InlineData("char mark = '\\n'", "char mark = '\\n'")]
    [InlineData("float most = float.PositiveInfinity", "float most = float.PositiveInfinity")]
    [InlineData("float? least = float.NegativeInfinity", "float? least = float.NegativeInfinity")]
    [InlineData("double none = double.NaN", "double none = double.NaN")]
    [InlineData("double share = 0.1", "double share = 0.1d")]
    [InlineData("double zero = -0.0", "double zero = -0d")]
    [InlineData("long far = long.MinValue", "long far = -9223372036854775808")]
    [InlineData("byte? few = 5", "byte? few = 5")]
    [InlineData("System.DayOfWeek? day = System.DayOfWeek.Friday", "global::System.DayOfWeek? day = global::System.DayOfWeek.Friday")]
    [InlineData("SafeEdges edges = SafeEdges.Top | SafeEdges.Start", "global::eQuantic.UI.Primitives.SafeEdges edges = (global::eQuantic.UI.Primitives.SafeEdges)(5)")]
    [InlineData("SafeEdges? edges = SafeEdges.Top | SafeEdges.Start", "global::eQuantic.UI.Primitives.SafeEdges? edges = (global::eQuantic.UI.Primitives.SafeEdges)(5)")]
    [InlineData("Turn turn = Turn.@default", "global::Demo.Turn turn = global::Demo.Turn.@default")]
    public void ADefault_IsWrittenAsTheValueItIs(string parameter, string written)
    {
        var (source, _, errors) = RunCompiled($$"""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public enum Turn { left = 1, @default = 2 }

            public sealed class Tile({{parameter}}) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text("x");
                private readonly object? _kept = {{parameter.Split(' ')[1]}};
            }

            public static class Screen
            {
                public static VisualNode First() => Tile();
            }
            """);

        errors.Should().BeEmpty(source);
        source.Should().Contain($"Tile({written}");
    }

    private const string Card = """
        using eQuantic.UI.Primitives;

        namespace Demo;

        public sealed class Card : StatelessComponent
        {
            public Card(string title) : this(title, null) { }
            public Card(string title, VisualNode? child, int weight = 3)
            {
                Title = title; Child = child; Weight = weight;
            }
            public string Title { get; init; }
            public VisualNode? Child { get; init; }
            public int Weight { get; init; }
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }
        """;

    /// <summary>
    /// A component's static helpers are reachable from another namespace (#1781). The factory comes in
    /// through a <c>global using static</c>, the type through a file's <c>using</c>, both at one level, and
    /// C# took the method: <c>ProductEditor.Toggled(true)</c> was CS0119, so the app moved every helper to a
    /// class of its own. The generator aliases the name, which outranks both, and the factory still answers
    /// a call of it.
    /// </summary>
    [Fact]
    public void AComponentsStaticHelper_IsCalledFromAnotherNamespace_AndItsFactoryStillAnswersACall()
    {
        var (source, diagnostics, errors) = RunCompiled("""
            namespace Shop.Components
            {
                using eQuantic.UI.Primitives;

                public sealed class ProductEditor(string name) : StatelessComponent
                {
                    public const int MaxName = 40;
                    public static bool Toggled(bool on) => !on;
                    public override VisualNode Build(ComponentContext context) => new Text(name, TypeRole.BodyM);
                }

                public sealed class Plain(string name) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text(name, TypeRole.BodyM);
                }
            }
            """, """
            using eQuantic.UI.Primitives;
            using Shop.Components;

            namespace Shop.Pages;

            public static class Orders
            {
                public static VisualNode Row(bool on) =>
                    ProductEditor.Toggled(on) && ProductEditor.MaxName > 0 ? ProductEditor("a") : Plain("b");
            }
            """);

        diagnostics.Should().BeEmpty();
        errors.Should().BeEmpty("the helper, the constant and both factories bind");
        source.Should().Contain("global using ProductEditor = global::Shop.Components.ProductEditor;")
            .And.NotContain("global using Plain =", "a component with no static member keeps what it had");
    }

    /// <summary>
    /// An alias outranks every type of its name a file imports at the same level, so a component named like
    /// one gets none: <c>Timer</c> is in <c>System.Threading</c>, which a file imports, and the file's
    /// <c>Timer</c> stays the platform's.
    /// </summary>
    [Fact]
    public void AComponentNamedLikeATypeAFileImports_GetsNoAlias()
    {
        var (source, _, errors) = RunCompiled("""
            namespace Shop.Components
            {
                using eQuantic.UI.Primitives;

                public sealed class Timer(string label) : StatelessComponent
                {
                    public static string Format(int seconds) => seconds + "s";
                    public override VisualNode Build(ComponentContext context) => new Text(label, TypeRole.BodyM);
                }
            }
            """, """
            using System.Threading;

            namespace Shop.Server;

            public static class Ticks
            {
                public static Timer Start(TimerCallback callback) => new Timer(callback, null, 0, 1000);
            }
            """);

        errors.Should().BeEmpty("the server's Timer is the platform's, as it was");
        source.Should().NotContain("global using Timer =");
    }

    /// <summary>A file's own alias of the component's name, and a class a file imports with <c>using static</c>
    /// that nests a type of it, keep the component unaliased: a global alias would collide with the first and
    /// capture the second.</summary>
    [Theory]
    [InlineData("using Timer = System.Threading.Timer;\n\nnamespace Shop.Server;\n\npublic static class Ticks { public static Timer? Held; }")]
    [InlineData("using static Shop.Legacy.Clocks;\n\nnamespace Shop.Server;\n\npublic static class Ticks { public static Timer? Held; }")]
    public void AComponentNamedLikeAnAliasOrANestedTypeAFileImports_GetsNoAlias(string server)
    {
        var (source, _, errors) = RunCompiled("""
            namespace Shop.Components
            {
                using eQuantic.UI.Primitives;

                public sealed class Timer(string label) : StatelessComponent
                {
                    public static string Format(int seconds) => seconds + "s";
                    public override VisualNode Build(ComponentContext context) => new Text(label, TypeRole.BodyM);
                }
            }

            namespace Shop.Legacy
            {
                public static class Clocks { public sealed class Timer { } }
            }
            """, server);

        errors.Should().BeEmpty("the server file's Timer is what it imported, as it was");
        source.Should().NotContain("global using Timer =");
    }

    /// <summary>
    /// The values a constructor parameter allows reach its factory's parameter (#1776): the build reads
    /// a constant against the parameter the CALL binds (EQ3106), and a screen calls the factory, so a mark
    /// on the constructor alone let <c>Tile(span: 3)</c> through. Written as literals, since the mark may
    /// name a constant the generated file cannot see.
    /// </summary>
    [Fact]
    public async Task TheValuesAParameterAllows_ReachItsFactory_AndTheBuildReadsThem()
    {
        const string app = """
            using System.ComponentModel.DataAnnotations;
            using eQuantic.UI.Primitives;

            namespace Demo;

            public static class Spans { public const int Wide = 2; }

            public sealed class Tile([AllowedValues(1, Spans.Wide, ErrorMessage = "A tile spans one column or two.")] int span) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(span.ToString(), TypeRole.BodyM);
            }

            public static class Screen
            {
                public static VisualNode Narrow() => Tile(span: 1);
                public static VisualNode TooWide() => Tile(span: 3);
            }
            """;
        var (source, diagnostics, errors) = RunCompiled(app);

        diagnostics.Should().BeEmpty();
        errors.Should().BeEmpty();
        source.Should().Contain(
            "Tile([global::System.ComponentModel.DataAnnotations.AllowedValues(1, 2, ErrorMessage = \"A tile spans one column or two.\")] int span, string? key = null)");

        var tree = CSharpSyntaxTree.ParseText(app, path: "App.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        CSharpGeneratorDriver.Create(new AppFactorySurfaceGenerator())
            .RunGeneratorsAndUpdateCompilation(CSharpCompilation.Create("App", [tree], references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)), out var withSurface, out _);
        var reported = await withSurface.WithAnalyzers([new AllowedValueAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        reported.Select(diagnostic => diagnostic.GetMessage()).Should().Equal(
            "3 is not a value 'span' of Tile(…) allows: it takes 1 or 2. A tile spans one column or two.");
    }

    [Fact]
    public void AnAllowedEnumValue_IsWrittenAsItsGloballyQualifiedType()
    {
        // The factory sits in the components' namespace, where a namespace of the app's can capture an
        // unqualified `Shop.Model.Mode`: the value is cast to the type as `global::` names it.
        var (source, _, errors) = RunCompiled("""
            using System.ComponentModel.DataAnnotations;
            using eQuantic.UI.Primitives;

            namespace Shop.Model { public enum Mode { Grid, List, Table } }

            namespace Shop.UI
            {
                public sealed class Grid([AllowedValues(global::Shop.Model.Mode.Grid, global::Shop.Model.Mode.List)] global::Shop.Model.Mode mode) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text(mode.ToString(), TypeRole.BodyM);
                }
            }

            namespace Shop.UI.Shop { public static class Model { } }
            """);

        errors.Should().BeEmpty(source);
        source.Should().Contain("AllowedValues((global::Shop.Model.Mode)(0), (global::Shop.Model.Mode)(1))");
    }

    /// <summary>
    /// An app's component takes its key from its factory, as the SDK's own nodes do (#2500): the node's identity among
    /// its siblings, which a tree could set only with <c>new</c> before. The key is the last tail, before a trailing
    /// <c>children</c>, and a constructor that takes a <c>key</c> of its own keeps it as the one the factory mirrors.
    /// </summary>
    [Fact]
    public void AComponentsFactory_TakesAKey_BeforeATrailingChildren()
    {
        var (source, diagnostics) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Tile(string title) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(title);
            }

            public sealed class Shelf(string title, VisualNode[]? children = null) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(title);
            }

            public sealed class Labelled(string key) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(key);
            }
            """);

        diagnostics.Should().BeEmpty();
        source.Should().Contain("Tile(string title, string? key = null) => new global::Demo.Tile(title) { Key = key };");
        source.Should().MatchRegex(@"Shelf\(string title, string\? key = null, [^)]*VisualNode\[\]\? children = null\) => new global::Demo\.Shelf\(title, children\) \{ Key = key \};",
            "the key comes before a trailing children, which stays last");
        source.Should().Contain("Labelled(string key) => new global::Demo.Labelled(key);",
            "a constructor's own key is the one the factory mirrors");
    }

    /// <summary>
    /// A component whose constructor ends in a <c>params</c> array keeps a factory that compiles (#2500, found by the
    /// review), and one that may be called without the array, as the constructor may: it took a plain array, which a
    /// caller had to pass, and which after a parameter with a default was an optional parameter before a required one,
    /// CS1737 (#2744).
    /// </summary>
    [Fact]
    public void AComponentWithAParamsArray_KeepsAFactoryThatCompiles_TheKeyAfterIt()
    {
        var (source, diagnostics, errors) = RunCompiled("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Tags(string title, params string[] items) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(title + items.Length);
            }

            public sealed class Tally(string tag, int size = 2, params int[]? items) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(tag + size + items!.Length);
            }

            public sealed class Marks(string tag, params System.ReadOnlySpan<int> items) : StatelessComponent
            {
                private readonly int _count = items.Length;
                public override VisualNode Build(ComponentContext context) => new Text(tag + _count);
            }

            public sealed class Screen : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Tags("t", ["a", "b"], key: "tags");
                public VisualNode[] Without() => [Tags("t"), Tally("t"), Tally("t", 3, [1]), Marks("t"), Marks("t", [1, 2])];
            }
            """);

        diagnostics.Should().BeEmpty();
        errors.Should().BeEmpty(source);
        source.Should().Contain("Tags(string title, string[]? items = null, string? key = null) => new global::Demo.Tags(title, items ?? []) { Key = key };")
            .And.Contain("Tally(string tag, int size = 2, int[]? items = null, string? key = null) => new global::Demo.Tally(tag, size, items ?? []) { Key = key };")
            .And.Contain("Marks(string tag, global::System.ReadOnlySpan<int> items = default, string? key = null) => new global::Demo.Marks(tag, items) { Key = key };");
    }

    [Fact]
    public void AComponent_GetsAFactoryNamedAfterIt_MirroringTheWidestConstructor()
    {
        var (source, diagnostics) = Run(Card);

        diagnostics.Should().BeEmpty();
        // The WIDEST — the same rule the emitter applies collapsing overloads, so the generated
        // factory and the transpiled constructor never disagree about what a Card is.
        source.Should().Contain("static global::Demo.Card Card(string title,");
        source.Should().Contain("int weight = 3", "a mirrored default keeps an omitted argument meaning the same");
        source.Should().NotContain("Card(string title)\n", "the narrow overload is not the one mirrored");
    }

    /// <summary>
    /// A capability never reaches the factory's signature: whoever composes a component in the
    /// middle of a tree has no container to reach into, and the framework already knows where to
    /// find one. What the factory passes says whether the component can cope without it — a
    /// nullable parameter gets whatever the scope has, a non-nullable one gets a sentence naming
    /// what is missing instead of a null travelling into the component.
    /// </summary>
    [Fact]
    public void ACapability_LeavesTheSignature_AndComesFromTheScope()
    {
        var (source, diagnostics) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Ticker(IClock clock, string label) : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(label);
            }

            public sealed class Relaxed(IClock? clock, string label) : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(label);
            }
            """);

        diagnostics.Should().BeEmpty();
        source.Should().Contain("Ticker(string label, string? key = null)", "the caller composes it, and has no clock to give");
        source.Should().Contain("CapabilityScope.Require<global::eQuantic.UI.Primitives.IClock>(\"Ticker\")");
        source.Should().Contain("CapabilityScope.Resolve<global::eQuantic.UI.Primitives.IClock>()",
            "a component that declared it copes is left to cope");
    }

    /// <summary>An interface that says it is a value stays in the signature, and is handed over as any other (#2070).</summary>
    [Fact]
    public void AnInterfaceTheAuthorPasses_StaysInTheSignature()
    {
        var (source, diagnostics) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            [NotAService]
            public interface IMark { string Of(string text); }

            public sealed class Ruled(IClock? clock, IMark mark, ITextInputFormatter? rule = null) : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(mark.Of("a"));
            }
            """);

        diagnostics.Should().BeEmpty();
        source.Should().Contain("Ruled(global::Demo.IMark mark, global::eQuantic.UI.Primitives.ITextInputFormatter? rule = null, string? key = null)");
        source.Should().Contain("new global::Demo.Ruled(global::eQuantic.UI.Primitives.CapabilityScope.Resolve<global::eQuantic.UI.Primitives.IClock>(), mark, rule)");
    }

    [Fact]
    public void TheSurface_IsInScopeWithoutAnImport()
    {
        var (source, _) = Run(Card);

        source.Should().Contain("global using static Demo.AppUI;",
            "the factories reach every file the way the SDK's own surface does");
    }

    [Fact]
    public void APage_GetsNoFactory()
    {
        var (source, _) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            [Page("/home")]
            public sealed class HomePage : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }
            """);

        // A page is reached by its route, never composed by hand — offering a factory would be an
        // offer to do the wrong thing.
        source.Should().NotContain("HomePage(");
    }

    [Fact]
    public void AnElectedConstructor_WinsOverTheWidest()
    {
        var (source, diagnostics) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Badge : StatelessComponent
            {
                [UiFactory]
                public Badge(string label) { Label = label; }
                public Badge(string label, int count, bool dot) { Label = label; }
                public string Label { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text(Label);
            }
            """);

        diagnostics.Should().BeEmpty();
        source.Should().Contain("Badge(string label, string? key = null)");
        source.Should().NotContain("bool dot", "the election beats the arity rule");
    }

    [Fact]
    public void TwoElectedConstructors_AreReportedRatherThanGuessed()
    {
        var (_, diagnostics) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Badge : StatelessComponent
            {
                [UiFactory] public Badge(string label) { }
                [UiFactory] public Badge(int count) { }
                public required string Name { get; init; }
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }
            """);

        // An election with two winners has no answer, and picking one silently is how a component
        // ends up built the wrong way in a build nobody suspected.
        diagnostics.Should().ContainSingle(d => d.Id == "EQ3101" && d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void TwoComponentsSharingAName_AreReported_AndTheSurfaceStillExists()
    {
        var (source, diagnostics) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo.One
            {
                public sealed class Tile : StatelessComponent
                {
                    public Tile(string a) { }
                    public override VisualNode Build(ComponentContext context) => new Text("1");
                }
            }

            namespace Demo.Two
            {
                public sealed class Tile : StatelessComponent
                {
                    public Tile(string b) { }
                    public override VisualNode Build(ComponentContext context) => new Text("2");
                }

                public sealed class Panel : StatelessComponent
                {
                    public Panel(string c) { }
                    public override VisualNode Build(ComponentContext context) => new Text("3");
                }
            }
            """);

        diagnostics.Should().ContainSingle(d => d.Id == "EQ3102" && d.Severity == DiagnosticSeverity.Warning);
        // The collision costs the loser its factory, never the rest of the surface.
        source.Should().Contain("Panel(");
        source.Should().Contain("Tile(");
        // One surface for the whole app, at the namespace the components share.
        source.Should().Contain("namespace Demo;");
    }

    [Fact]
    public void AnAbstractBase_IsNotAFactory()
    {
        var (source, _) = Run("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public abstract class CardBase : StatelessComponent
            {
                protected CardBase(string t) { }
            }

            public sealed class RealCard : CardBase
            {
                public RealCard(string t) : base(t) { }
                public override VisualNode Build(ComponentContext context) => new Text("x");
            }
            """);

        source.Should().NotContain("CardBase(");
        source.Should().Contain("RealCard(");
    }

    /// <summary>
    /// A component the generated file cannot reach gets no factory. Its own accessibility said public,
    /// and the surface named a type inside a private or an internal owner, which failed in a file the
    /// developer never wrote: CS0122 behind a private owner, CS0050 behind an internal one, a public
    /// factory returning a type that is not (#703). Nor does a component inside an owner marked
    /// server-only, which never reaches the browser, nor a nested one marked so itself: the attribute is
    /// inherited, so a class deriving from one marked so is marked too (found in Copilot's review of #931).
    /// Nor one inside an attribute or a type the runtime provides, which eqc writes no module for either
    /// (found in its third review).
    /// </summary>
    [Theory]
    [InlineData("internal sealed class Vault { DOOR }")]
    [InlineData("public sealed class Outer { private sealed class Vault { DOOR } }")]
    [InlineData("public sealed class Outer { protected internal sealed class Vault { DOOR } }")]
    [InlineData("public sealed class Outer { internal sealed class Vault { public sealed class Inner { DOOR } } }")]
    [InlineData("[ServerOnly] public sealed class Vault { DOOR }")]
    [InlineData("public sealed class Vault { [ServerOnly] DOOR }")]
    [InlineData("[ServerOnly] public class Keep { } public sealed class Vault : Keep { DOOR }")]
    [InlineData("[ServerOnly] public abstract class Guarded : StatelessComponent { } public sealed class Vault { DOOR }")]
    [InlineData("public sealed class MarkerAttribute : System.Attribute { DOOR }")]
    [InlineData("public class MarkerAttribute : System.Attribute { } public sealed class TagAttribute : MarkerAttribute { DOOR }")]
    [InlineData("[RuntimeProvided] public sealed class Vault { DOOR }")]
    public void AComponentTheSurfaceCannotReach_GetsNoFactory(string owner)
    {
        const string Door = """
            public sealed class Door : StatelessComponent
            {
                public Door(string label) { }
                public override VisualNode Build(ComponentContext context) => new Text("door");
            }
            """;
        // Beside a server-only base component, the door derives from it.
        var door = owner.Contains("class Guarded") ? Door.Replace(": StatelessComponent", ": Guarded") : Door;
        var (source, _, errors) = RunCompiled($$"""
            using eQuantic.UI.Primitives;

            namespace Demo;

            {{owner.Replace("DOOR", door)}}

            public sealed class Card : StatelessComponent
            {
                public Card(string title) { }
                public override VisualNode Build(ComponentContext context) => new Text("card");
            }
            """);

        source.Should().Contain("Card(", "the surface still holds every component it reaches");
        source.Should().NotContain("Door(");
        errors.Should().BeEmpty("the generated surface compiles");
    }

    [Fact]
    public void APublicComponentInsideAPublicOwner_KeepsItsFactory()
    {
        // The control of the test above: every type around it public, and none server-only.
        var (source, _, errors) = RunCompiled("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public sealed class Vault
            {
                public sealed class Door : StatelessComponent
                {
                    public Door(string label) { }
                    public override VisualNode Build(ComponentContext context) => new Text("door");
                }
            }
            """);

        source.Should().Contain("public static global::Demo.Vault.Door Door(string label, string? key = null)");
        errors.Should().BeEmpty();
    }

    /// <summary>
    /// A TOP-LEVEL component always ships: the component path ignores <c>[ServerOnly]</c> on it, so eqc
    /// writes its module whatever it derives from, and the surface writes its factory (found in
    /// Copilot's second review of #931).
    /// </summary>
    [Theory]
    [InlineData("[ServerOnly] public abstract class Guarded : StatelessComponent { }", "Guarded")]
    [InlineData("", "StatelessComponent")]
    public void ATopLevelComponent_KeepsItsFactory_WhateverItDerivesFrom(string bases, string baseName)
    {
        var (source, _, errors) = RunCompiled($$"""
            using eQuantic.UI.Primitives;

            namespace Demo;

            {{bases}}

            [ServerOnly]
            public sealed class Door : {{baseName}}
            {
                public Door(string label) { }
                public override VisualNode Build(ComponentContext context) => new Text("door");
            }
            """);

        source.Should().Contain("public static global::Demo.Door Door(string label, string? key = null)");
        errors.Should().BeEmpty();
    }
}
