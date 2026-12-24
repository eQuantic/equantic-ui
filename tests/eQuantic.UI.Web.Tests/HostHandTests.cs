using System.Reflection;
using System.Text;
using eQuantic.UI.Generators;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a component holds that is no data: a hand of the host, which the browser has its own of. The navigator a page
/// kept in a field crossed to the browser as the one property the serializer could write, and the page did not start
/// (#2771). What the server's code fills one in with would be lost, so the build says so.
/// </summary>
public class HostHandTests
{
    private static (string Manifest, IReadOnlyList<Diagnostic> Reported) Run(string members)
    {
        var tree = CSharpSyntaxTree.ParseText($$"""
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Code;
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace App;

            {{members}}
            """, path: "App.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));
        var compilation = CSharpCompilation.Create("App", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new HydrationManifestGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var reported);
        updated.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty("the app the test describes has to compile");
        return (string.Concat(driver.GetRunResult().Results.Single().GeneratedSources.Select(source => source.SourceText)), reported);
    }

    private static string Page(string fields, string prefetch = "", string rest = "") => $$"""
        public sealed class Editor : StatefulComponent, IServerPrefetch
        {
            private int _pressed;
            {{fields}}

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                {{prefetch}}
                return Task.CompletedTask;
            }

            {{rest}}

            public override VisualNode Build(ComponentContext context) => null!;
        }
        """;

    /// <summary>What the app declares that brings a hand with it: in a member, through another type of the app's, and as
    /// a list of them.</summary>
    private const string Bringing = """
        public sealed record Entry(string Title, VisualNode Icon);
        public sealed class Chapter { public string Name { get; set; } = ""; public List<Entry> Entries { get; set; } = []; public Chapter? Next { get; set; } }
        public sealed class Marks : List<FocusNode>;

        """;

    [Theory]
    [InlineData("Navigator? _held;")]
    [InlineData("ComponentContext? _held;")]
    [InlineData("CodeEditorController _held = new();")]
    [InlineData("FormController _held = new();")]
    [InlineData("FocusNode _held = new();")]
    [InlineData("GlobalKey _held = new(\"form\");")]
    [InlineData("VisualNode? _held;")]
    [InlineData("List<FocusNode> _held = [];")]
    [InlineData("FocusNode[] _held = [];")]
    [InlineData("Dictionary<string, FocusNode> _held = new();")]
    [InlineData("(int, FocusNode?) _held;")]
    [InlineData("Entry? _held;")]
    [InlineData("List<Entry> _held = [];")]
    [InlineData("Chapter? _held;")]
    [InlineData("Marks _held = new();")]
    [InlineData("AccordionItem? _held;")]
    public void AHand_IsNotInThePagesData(string field)
    {
        var (manifest, reported) = Run(Bringing + Page("private " + field));

        manifest.Should().Contain("\"_pressed\"").And.NotContain("\"_held\"");
        reported.Should().BeEmpty();
    }

    /// <summary>An app's own class that derives from one: a component it keeps, a focus node of its own.</summary>
    [Fact]
    public void AClassOfTheAppsThatIsOne_IsNotInThePagesData()
    {
        var (manifest, _) = Run("""
            public sealed class Header : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => null!;
            }

            public sealed class Field : FocusNode;

            """ + Page("private readonly Header _held = new(); private readonly Field _field = new();"));

        manifest.Should().Contain("\"_pressed\"").And.NotContain("\"_held\"").And.NotContain("\"_field\"");
    }

    /// <summary>In whatever the C# keeps it: a field, a property and a constructor's parameter.</summary>
    [Fact]
    public void AHand_StaysWhereverTheComponentKeepsIt()
    {
        var (manifest, _) = Run("""
            public sealed class Held(Navigator navigator, string title) : StatelessComponent, IServerPrefetch
            {
                public FocusNode Focus { get; } = new();

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;

                public override VisualNode Build(ComponentContext context) => title == navigator.Location ? null! : null!;
            }
            """);

        manifest.Should().Contain("\"title\"").And.NotContain("\"navigator\"").And.NotContain("\"Focus\"");
    }

    /// <summary>What the app parsed or built from data is data, a class of the SDK's included.</summary>
    [Theory]
    [InlineData("List<MarkdownBlock> _held = [];")]
    [InlineData("Color _held;")]
    [InlineData("OpacityGradient? _held;")]
    [InlineData("Kept _held = new();")]
    [InlineData("Row? _held;")]
    [InlineData("Thread? _held;")]
    [InlineData("List<CodeCompletionItem> _held = [];")]
    public void Data_IsInThePagesData(string field) =>
        Run("""
            public sealed class Kept
            {
                private readonly FocusNode _own = new();
                [System.Text.Json.Serialization.JsonIgnore] public FocusNode Own => _own;
                public int Count { get; set; }
                public void Add() => Count++;
            }

            public sealed record Row(string Name, VisualNode? Mark = null);

            public sealed record Thread(string Text, List<Thread> Replies, IThemeController? Themes);

            """ + Page("private " + field)).Manifest.Should().Contain("\"_held\"");

    /// <summary>What the server's code fills in, the browser starts without, so the build says which and where.</summary>
    [Theory]
    [InlineData("CodeEditorController _held = new();", "_held = new CodeEditorController();", "_held = new CodeEditorController()")]
    [InlineData("CodeEditorController _held = new();", "_held.Insert(\"loaded\");", "_held.Insert(\"loaded\")")]
    [InlineData("CodeEditorController? _held;", "_held?.Insert(\"loaded\");", ".Insert(\"loaded\")")]
    [InlineData("CodeEditorController _held = new();", "_held.Document = null!;", "_held.Document = null!")]
    [InlineData("CodeEditorController _held = new();", "_held.TabMovesFocus = true;", "_held.TabMovesFocus = true")]
    [InlineData("CodeEditorController _held = new();", "Fill(_held);", "_held")]
    [InlineData("List<FocusNode> _held = [];", "_held.Add(new FocusNode());", "_held.Add(new FocusNode())")]
    [InlineData("VisualNode? _held;", "_held = new Text(\"loaded\");", "_held = new Text(\"loaded\")")]
    public void AHandTheServerFillsIn_FailsTheBuild(string field, string prefetch, string at)
    {
        var (_, reported) = Run(Page("private " + field, prefetch, "private static void Fill(CodeEditorController editor) { }"));

        var said = reported.Should().ContainSingle().Which;
        said.Id.Should().Be("EQ2117");
        said.Location.SourceTree!.GetText().ToString(said.Location.SourceSpan).Should().Be(at);
        said.GetMessage().Should().StartWith($"'Editor' fills in '_held' on the server, at '{at}'.");
    }

    [Fact]
    public void ARecordThatBringsOne_IsNamedWithWhatItHolds() =>
        Run(Bringing + Page("private List<Entry> _held = [];", "_held.Add(new Entry(\"loaded\", new Text(\"loaded\")));"))
            .Reported.Should().ContainSingle().Which.GetMessage()
            .Should().Contain("A List<Entry>, which holds a VisualNode, does not cross to the browser");

    /// <summary>A service the container hands a page is the server's to use, though it is a class of the SDK's with work
    /// to do: what the browser reads of it crosses as its projection, and the rest is not its business.</summary>
    [Fact]
    public void AServiceOfTheSdksThatThePageIsGiven_IsTheServersToUse()
    {
        var (manifest, reported) = Run("""
            [Page("/kept")]
            public sealed class Kept(CodeEditorController store) : StatefulComponent, IServerPrefetch
            {
                private readonly CodeEditorController _store = store;
                private string _loaded = "";

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    store.Insert("asked");
                    _store.Insert("asked");
                    _loaded = store.Document.Text;
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => _loaded.Length > 0 ? null! : null!;
            }
            """);

        reported.Should().BeEmpty();
        manifest.Should().Contain("\"_loaded\"").And.NotContain("store");
    }

    /// <summary>A prefetch is the server's with no attribute to say so, as eqc leaves it out of the twin.</summary>
    [Fact]
    public void APrefetchWithNoAttribute_IsTheServersToo() =>
        Run(Page("private VisualNode? _held;", "_held = null;").Replace("[ServerOnly]", ""))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    [Theory]
    [InlineData("Navigator? _held;", "if (_held is null) _pressed = 1;")]
    [InlineData("Navigator _held = null!;", "_pressed = _held.Location.Length;")]
    [InlineData("Navigator? _held;", "_pressed = _held?.Location.Length ?? 0;")]
    [InlineData("CodeEditorController _held = new();", "_pressed = _held.Document.Text.Length;")]
    public void AReadOfOne_IsNoMistake(string field, string prefetch) =>
        Run(Page("private " + field, prefetch)).Reported.Should().BeEmpty();

    /// <summary>What the browser's code does with one is what one is for.</summary>
    [Fact]
    public void AHandTheBrowserUses_IsNoMistake() =>
        Run(Page("private Navigator? _held;", rest: "private void Go(ComponentContext context) { _held = Navigator.Of(context); _held.Go(\"/\"); }"))
            .Reported.Should().BeEmpty();

    /// <summary>
    /// The rule reads what a type declares in public, since a compilation reads no more of a referenced assembly. What
    /// makes a class a hand is what it keeps in private, which the wire cannot say and the browser's copy would lack,
    /// so every class the SDK ships is read by reflection here: one that keeps something in private never crosses.
    /// </summary>
    [Fact]
    public void AClassOfTheSdksThatKeepsSomethingInPrivate_NeverCrosses()
    {
        var kept = Assemblies().SelectMany(assembly => assembly.GetExportedTypes())
            .Where(type => type is { IsClass: true, IsGenericTypeDefinition: false } && !(type.IsAbstract && type.IsSealed)
                && !typeof(Delegate).IsAssignableFrom(type) && type.GetMethod("<Clone>$") is null && KeepsInPrivate(type))
            .ToList();
        kept.Should().Contain(typeof(eQuantic.UI.Primitives.Navigator)).And.HaveCountGreaterThan(80);

        var fields = new StringBuilder();
        for (var i = 0; i < kept.Count; i++) fields.AppendLine($"private global::{kept[i].FullName!.Replace('+', '.')}? _of{i};");
        var (manifest, _) = Run(Page(fields.ToString()));

        manifest.Should().Contain("\"_pressed\"");
        kept.Where((_, i) => manifest.Contains($"\"_of{i}\"", StringComparison.Ordinal)).Select(type => type.FullName)
            .Should().BeEmpty();
    }

    private static IEnumerable<Assembly> Assemblies() =>
        Directory.GetFiles(AppContext.BaseDirectory, "eQuantic.UI*.dll")
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Where(name => !name.EndsWith(".Tests", StringComparison.Ordinal))
            .Select(name => Assembly.Load(name))
            .Where(assembly => assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Any(metadata => metadata is { Key: "eQuantic.Surface", Value: "contract" }));

    /// <summary>Whether a class, or one it derives from, keeps state no public property answers.</summary>
    private static bool KeepsInPrivate(Type type)
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (var at = type; at is not null && at.Assembly.GetName().Name!.StartsWith("eQuantic", StringComparison.Ordinal); at = at.BaseType)
            if (at.GetFields(Own).Any(field => !field.IsPublic && !(StoreOf(field) is { } name && at.GetProperty(name, Own)?.GetMethod?.IsPublic == true)))
                return true;
        return false;
    }

    /// <summary>The property an auto-property's own field belongs to, by the name the C# compiler gives the field.</summary>
    private static string? StoreOf(FieldInfo field) =>
        field.Name.StartsWith('<') && field.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)
            ? field.Name[1..field.Name.IndexOf('>')]
            : null;
}
