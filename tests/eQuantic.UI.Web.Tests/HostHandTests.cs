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
    private static (string Manifest, IReadOnlyList<Diagnostic> Reported) Run(string members, IReadOnlyList<MetadataReference>? against = null,
        bool compiles = true, NullableContextOptions nullable = NullableContextOptions.Enable)
    {
        var tree = CSharpSyntaxTree.ParseText($$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Code;
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace App;

            {{members}}
            """, path: "App.cs");
        var compilation = CSharpCompilation.Create("App", [tree],
            against ?? [.. ContractAssemblies.Framework([])],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: nullable));

        var driver = CSharpGeneratorDriver.Create(new HydrationManifestGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var reported);
        if (compiles)
            updated.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .Should().BeEmpty("the app the test describes has to compile");
        return (string.Concat(driver.GetRunResult().Results.Single().GeneratedSources.Select(source => source.SourceText)), reported);
    }

    /// <summary>The members the page's data carries. The manifest names what a parent hands a component too, a hand of the
    /// host among it, for the test that draws the component again with what it was handed (#2726).</summary>
    private static string Crossed(string manifest) =>
        string.Join('\n', manifest.Split('\n').Where(line => line.Contains(".HydratedMember(")));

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
        public sealed record Cell<T>(T Value);
        public sealed record Wide(Cell<int> A, Cell<long> B, Cell<short> C, Cell<byte> D, Cell<char> E, Cell<bool> F, Cell<float> G, Cell<double> H, Cell<decimal> I, Cell<VisualNode> J);
        public sealed class Seen { private readonly VisualNode _mark; public Seen(VisualNode mark) => _mark = mark; public VisualNode Mark => _mark; }
        """ + "\n" + Growing;

    /// <summary>A type with no end of types in it, each of them with a longer argument than the last.</summary>
    private const string Growing = """
        public class Tree<T> { public T Value { get; set; } = default!; public Tree<List<T>> Rest { get; set; } = null!; }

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
    [InlineData("Dictionary<string, FocusNode>.ValueCollection? _held;")]
    [InlineData("(int, FocusNode) _held;")]
    [InlineData("Tree<FocusNode>? _held;")]
    [InlineData("Tree<Tree<FocusNode>>? _held;")]
    [InlineData("Entry? _held;")]
    [InlineData("List<Entry> _held = [];")]
    [InlineData("Chapter? _held;")]
    [InlineData("Marks _held = new();")]
    [InlineData("AccordionItem? _held;")]
    [InlineData("Seen? _held;")]
    [InlineData("Wide? _held;")]
    public void AHand_IsNotInThePagesData(string field)
    {
        var (manifest, reported) = Run(Bringing + Page("private " + field));

        manifest.Should().Contain("\"_pressed\"").And.NotContain("\"_held\"");
        reported.Should().BeEmpty();
    }

    /// <summary>A project that leaves annotations off does not say the hand may be missing, so what holds one stays with the server
    /// there too (#3321).</summary>
    [Fact]
    public void AHandAProjectWithAnnotationsOffHolds_IsNotInThePagesData()
    {
        var (manifest, reported) = Run("public sealed record Entry(string Title, VisualNode Icon);\n" + Page("private Entry _held;"),
            nullable: NullableContextOptions.Disable);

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

        Crossed(manifest).Should().Contain("\"title\"").And.NotContain("\"navigator\"").And.NotContain("\"Focus\"");
    }

    /// <summary>A type parameter held to one is one, whatever the app makes it.</summary>
    [Fact]
    public void ATypeParameterHeldToAHand_IsNotInThePagesData() =>
        Run(Page("private T? _held; private U? _data;").Replace("class Editor", "class Editor<T, U>")
                .Replace("IServerPrefetch\n", "IServerPrefetch where T : FocusNode where U : IComparable<U>\n"))
            .Manifest.Should().Contain("\"_data\"").And.NotContain("\"_held\"");

    /// <summary>A type whose base the compiler does not know, as it is while its name is typed, and as one another
    /// generator writes always is here: the page keeps its data, and the generator does not fall.</summary>
    [Fact]
    public void ATypeOfAnUnknownBase_IsReadAsItIs()
    {
        var (manifest, reported) = Run("public class Item : Missing { public int Count { get; set; } }\n" + Page("private Item? _held;"), compiles: false);

        manifest.Should().Contain("\"_held\"").And.Contain("\"_pressed\"");
        reported.Should().BeEmpty();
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
    [InlineData("List<UploadedFile> _held = [];")]
    [InlineData("Attachment? _held;")]
    [InlineData("Product? _held;")]
    [InlineData("List<(string Title, VisualNode? Icon)> _held = [];")]
    [InlineData("Dictionary<string, (int Count, FocusNode? Focus)> _held = new();")]
    [InlineData("Tree<int>? _held;")]
    public void Data_IsInThePagesData(string field) =>
        Run(Growing + """
            public sealed class Kept
            {
                private readonly FocusNode _own = new();
                [System.Text.Json.Serialization.JsonIgnore] public FocusNode Own => _own;
                [System.Text.Json.Serialization.JsonIgnore] public FocusNode Focus { get; set; } = new();
                public int Count { get; set; }
                public void Add() => Count++;
            }

            public sealed record Row(string Name, VisualNode? Mark = null);

            public sealed record Attachment(string Title, UploadedFile File);

            public sealed record Product(string Name) { public VisualNode Badge => new Text(Name); }

            public sealed record Thread(string Text, List<Thread> Replies, IThemeController? Themes);

            """ + Page("private " + field)).Manifest.Should().Contain("\"_held\"");

    /// <summary>A record of the app's that brings a node with it, and what the app asks it and a list of them.</summary>
    private const string AppsData = """
        public sealed record Entry(string Title, VisualNode Icon)
        {
            public int Count { get; set; }
            public bool Matches(string text) => Title == text;
            public string AddressLine(int number) => Title;
            public Entry Take(int count) => this with { Count = count };
            public bool SetTitle(string title) => false;
            public void Clear() => Count = 0;
        }

        /// <summary>One whose lists and objects are the app's own, beside the node.</summary>
        public sealed class Chapter(VisualNode cover)
        {
            public VisualNode Cover { get; } = cover;
            public Author By { get; set; } = new();
            public List<Author> Others { get; } = [];
            public List<string> Lines { get; } = [];
        }

        public sealed class Author { public string Name { get; set; } = ""; public void Forget() => Name = ""; public Author Copy() => new() { Name = Name }; }

        public sealed record Section(string Title, FocusNode Focus);

        public sealed record Desk(string Title, CodeEditorController Main) { public IReadOnlyList<CodeEditorController> All() => [Main]; }

        public sealed class Loader(CodeEditorController editor) { public void Load() => editor.Insert("loaded"); }

        public static class Entries
        {
            public static bool IsEmpty(this List<Entry> entries) => entries.Count == 0;
            public static bool TryAddTo(this List<Entry> entries, string title) => false;
            public static List<Entry> Sorted(this List<Entry> entries) => [.. entries];
        }

        """;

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
    [InlineData("CodeEditorController _held = new();", "_held.Undo();", "_held.Undo()")]
    // Through the members, the elements and the names that reach it.
    [InlineData("FocusNode[] _held = new FocusNode[1];", "_held[0] = new FocusNode();", "_held[0] = new FocusNode()")]
    [InlineData("List<FocusNode> _held = [];", "_held[0] = new FocusNode();", "_held[0] = new FocusNode()")]
    [InlineData("FocusNode[] _held = new FocusNode[1];", "var nodes = _held; nodes[0] = new FocusNode();", "nodes[0] = new FocusNode()")]
    [InlineData("CodeEditorController[] _held = [];", "_held[0].Insert(\"loaded\");", "_held[0].Insert(\"loaded\")")]
    [InlineData("CodeEditorController? _held;", "if (_held is { } editor) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("CodeEditorController _held = new();", "var editor = _held; editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("CodeEditorController _held = new();", "var first = _held; var editor = first; editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    // A name read before the line that makes it one, which a loop comes back to.
    [InlineData("CodeEditorController _held = new();", "CodeEditorController? last = null, kept = null; for (var i = 0; i < 2; i++) { last = kept; kept = _held; } last!.Insert(\"loaded\");", "last!.Insert(\"loaded\")")]
    [InlineData("CodeEditorController _held = new();", "CodeEditorController editor; editor = _held; editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "foreach (var editor in _held) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.First().Insert(\"loaded\");", "_held.First().Insert(\"loaded\")")]
    [InlineData("CodeEditorController? _held;", "switch (_held) { case { } editor: editor.Insert(\"loaded\"); break; }", "editor.Insert(\"loaded\")")]
    // A list a method of the app's answers holds what the record it is asked of does.
    [InlineData("Desk _held = new(\"\", new());", "_held.All()[0].Insert(\"loaded\");", "_held.All()[0].Insert(\"loaded\")")]
    [InlineData("CodeEditorController? _held;", "_pressed = _held switch { { } editor => Filled(editor), _ => 0 };", "editor")]
    [InlineData("CodeEditorController _held = new();", "(_held, _pressed) = (new CodeEditorController(), 1);", "(_held, _pressed) = (new CodeEditorController(), 1)")]
    [InlineData("CodeEditorController? _held;", "(_held ?? new CodeEditorController()).Insert(\"loaded\");", "(_held ?? new CodeEditorController()).Insert(\"loaded\")")]
    [InlineData("CodeEditorController _held = new();", "(_pressed > 0 ? _held : new CodeEditorController()).Insert(\"loaded\");", "(_pressed > 0 ? _held : new CodeEditorController()).Insert(\"loaded\")")]
    [InlineData("FocusNode[] _held = [];", "Array.Reverse(_held);", "_held")]
    [InlineData("HashSet<FocusNode> _held = [];", "if (_held.Remove(new FocusNode())) _pressed = 1;", "_held.Remove(new FocusNode())")]
    [InlineData("CodeEditorController _held = new();", "_held.Changed += _ => _pressed = 1;", "_held.Changed += _ => _pressed = 1")]
    [InlineData("CodeEditorController _held = new();", "if (_held.Insert(\"loaded\")) _pressed = 1;", "_held.Insert(\"loaded\")")]
    // Out of what holds them, which may be the code's own.
    [InlineData("Dictionary<string, CodeEditorController> _held = [];", "if (_held.TryGetValue(\"a\", out var editor)) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("Dictionary<string, CodeEditorController> _held = [];", "CodeEditorController? editor = null; if (_held.TryGetValue(\"a\", out editor)) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("Dictionary<string, CodeEditorController> _held = [];", "foreach (var editor in _held.Values) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("Dictionary<string, CodeEditorController> _held = [];", "foreach (var pair in _held) pair.Value.Insert(\"loaded\");", "pair.Value.Insert(\"loaded\")")]
    [InlineData("Dictionary<string, CodeEditorController> _held = [];", "foreach (var pair in _held) { var (_, editor) = pair; editor.Insert(\"loaded\"); }", "editor.Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "foreach (var editor in _held.Where(one => one.Document.LineCount > 1)) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "var some = _held.ToList(); some.Clear(); some = null; _held.ToArray()[0].Insert(\"loaded\");", "_held.ToArray()[0].Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.ForEach(editor => editor.Insert(\"loaded\"));", "editor.Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "_pressed = _held.Select(editor => { editor.Undo(); return 1; }).Sum();", "editor.Undo()")]
    [InlineData("FocusNode[] _held = new FocusNode[1];", "Array.Copy(new[] { new FocusNode() }, _held, 1);", "_held")]
    [InlineData("FocusNode[] _held = new FocusNode[1];", "new List<FocusNode> { new FocusNode() }.CopyTo(_held);", "_held")]
    // The app's own data with a hand in it.
    [InlineData("Entry _held = new(\"\", null!);", "_held.Count = 3;", "_held.Count = 3")]
    [InlineData("Entry _held = new(\"\", null!);", "_held.Clear();", "_held.Clear()")]
    [InlineData("List<Entry> _held = [];", "if (_held.TryAddTo(\"a\")) _pressed = 1;", "_held.TryAddTo(\"a\")")]
    [InlineData("List<Entry> _held = [];", "Forget(_held);", "_held")]
    [InlineData("(int Count, FocusNode Focus) _held;", "_held.Count = 3;", "_held.Count = 3")]
    [InlineData("System.Collections.Concurrent.ConcurrentDictionary<string, FocusNode> _held = new();", "_pressed = _held.GetOrAdd(\"a\", _ => new FocusNode()).GetHashCode();", "_held.GetOrAdd(\"a\", _ => new FocusNode())")]
    [InlineData("System.Collections.Immutable.ImmutableList<FocusNode> _held = [];", "_held = _held.Add(new FocusNode());", "_held = _held.Add(new FocusNode())")]
    [InlineData("System.Collections.Concurrent.ConcurrentDictionary<string, FocusNode> _held = new();", "if (_held.TryUpdate(\"a\", new FocusNode(), new FocusNode())) _pressed = 1;", "_held.TryUpdate(\"a\", new FocusNode(), new FocusNode())")]
    [InlineData("System.Collections.Concurrent.ConcurrentBag<FocusNode> _held = [];", "if (_held.TryTake(out _)) _pressed = 1;", "_held.TryTake(out _)")]
    [InlineData("WeakReference<FocusNode> _held = new(null!);", "_held.SetTarget(new FocusNode());", "_held.SetTarget(new FocusNode())")]
    [InlineData("Entry _held = new(\"\", null!);", "if (_held.SetTitle(\"loaded\")) _pressed = 1;", "_held.SetTitle(\"loaded\")")]
    [InlineData("CodeEditorController _held = new();", "_pressed = new Loader(_held).GetHashCode();", "_held")]
    [InlineData("FocusNode[] _held = new FocusNode[1];", "Array.Fill(_held, new FocusNode());", "_held")]
    [InlineData("FocusNode[] _held = new FocusNode[1];", "Array.Sort(new int[1], _held);", "_held")]
    // Out of a query, in the order it is asked or the other way round, through a lambda that answers what it is given.
    [InlineData("List<CodeEditorController> _held = [];", "foreach (var editor in _held.Where(one => one.Document.LineCount > 1).Reverse()) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("Dictionary<string, CodeEditorController> _held = [];", "_held.Select(pair => pair.Value).First().Insert(\"loaded\");", "_held.Select(pair => pair.Value).First().Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "foreach (var (editor, at) in _held.Select((one, i) => (one, i))) editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("CodeEditorController[] _held = [];", "Array.ForEach(_held, editor => editor.Insert(\"loaded\"));", "editor.Insert(\"loaded\")")]
    [InlineData("List<CodeEditorController> _held = [];", "_pressed = Parallel.ForEachAsync(_held, (editor, _) => { editor.Undo(); return default; }).Id;", "editor.Undo()")]
    // A name several lines write, each of them with a hand, and one that is the component's list in one of the two.
    [InlineData("CodeEditorController _held = new(), _other = new();", "CodeEditorController editor; if (_pressed > 0) editor = _held; else editor = _other; editor.Insert(\"loaded\");", "editor.Insert(\"loaded\")")]
    [InlineData("List<FocusNode> _held = [];", "var all = _pressed > 0 ? _held.ToList() : _held; all.Clear();", "all.Clear()")]
    [InlineData("List<FocusNode> _held = [];", "var all = _pressed > 0 ? _held : _held.ToList(); all.Clear();", "all.Clear()")]
    // What a hand keeps, which is as gone as the hand.
    [InlineData("Chapter _held = new(null!);", "_held.Lines.Add(\"loaded\");", "_held.Lines.Add(\"loaded\")")]
    [InlineData("Chapter _held = new(null!);", "_held.Lines[0] = \"loaded\";", "_held.Lines[0] = \"loaded\"")]
    [InlineData("Chapter _held = new(null!);", "_held.By.Name = \"loaded\";", "_held.By.Name = \"loaded\"")]
    [InlineData("Chapter _held = new(null!);", "_held.By.Forget();", "_held.By.Forget()")]
    [InlineData("Chapter _held = new(null!);", "var by = _held.By; by.Name = \"loaded\";", "by.Name = \"loaded\"")]
    [InlineData("List<Chapter> _held = [];", "foreach (var one in _held) one.Lines.AddRange([\"loaded\"]);", "one.Lines.AddRange([\"loaded\"])")]
    [InlineData("Chapter _held = new(null!);", "foreach (var one in _held.Others.Where(one => one.Name == \"\")) one.Name = \"loaded\";", "one.Name = \"loaded\"")]
    [InlineData("Chapter _held = new(null!);", "_held.Others.First().Name = \"loaded\";", "_held.Others.First().Name = \"loaded\"")]
    [InlineData("CodeEditorController _held = new();", "_held.KeyBindings.Clear();", "_held.KeyBindings.Clear()")]
    public void AHandTheServerFillsIn_FailsTheBuild(string field, string prefetch, string at)
    {
        var (_, reported) = Run(AppsData + Page("private " + field, prefetch, """
            private static void Fill(CodeEditorController editor) { }
            private static int Filled(CodeEditorController editor) => 1;
            private static void Forget(List<Entry> entries) { }
            """));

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
        Crossed(manifest).Should().Contain("\"_loaded\"").And.NotContain("store");
    }

    /// <summary>A prefetch is what the server calls, with no attribute to say so.</summary>
    [Fact]
    public void APrefetchWithNoAttribute_IsTheServersToo() =>
        Run(Page("private VisualNode? _held;", "_held = null;").Replace("[ServerOnly]", ""))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    /// <summary>And so is one that overrides a base's, which is what the base's contract is answered by.</summary>
    [Theory]
    [InlineData("public abstract Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken);")]
    [InlineData("public virtual Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;")]
    public void APrefetchThatOverridesTheBases_IsTheServersToo(string declared) =>
        Run($$"""
            public abstract class Loading : StatefulComponent, IServerPrefetch { {{declared}} }

            """ + Page("private CodeEditorController _held = new();", "_held.Insert(\"loaded\");").Replace("[ServerOnly]", "")
                .Replace("StatefulComponent, IServerPrefetch", "Loading").Replace("public Task Prefetch", "public override Task Prefetch"))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    /// <summary>What the component marks is the server's, whoever calls it.</summary>
    [Fact]
    public void WhatIsMarkedServerOnly_IsTheServersToo() =>
        Run(Page("private CodeEditorController _held = new();", rest: "[ServerOnly] public void Load() => _held.Insert(\"loaded\");"))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    /// <summary>And so is what answers a method an interface marks, which carries no mark of its own (#3277).</summary>
    [Fact]
    public void WhatAnswersAMarkedMethod_IsTheServersToo() =>
        Run("public interface ILoads { [ServerOnly] void Load(); }\n"
            + Page("private CodeEditorController _held = new();", rest: "public void Load() => _held.Insert(\"loaded\");").Replace("StatefulComponent, IServerPrefetch", "StatefulComponent, ILoads, IServerPrefetch"))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    /// <summary>A private member only the server's code calls is the server's: a method, a setter, one that calls
    /// another.</summary>
    [Theory]
    [InlineData("Fill();", "private void Fill() => _held.Insert(\"loaded\");")]
    [InlineData("Load();", "private void Load() => Fill(); private void Fill() => _held.Insert(\"loaded\");")]
    [InlineData("Loaded = \"loaded\";", "private string Loaded { set => _held.Insert(value); }")]
    [InlineData("Action fill = Fill; fill();", "private void Fill() => _held.Insert(\"loaded\");")]
    [InlineData("Fill();", "private partial void Fill(); private partial void Fill() => _held.Insert(\"loaded\");")]
    public void WhatOnlyTheServersCodeCalls_IsTheServersToo(string prefetch, string rest) =>
        Run(Page("private CodeEditorController _held = new();", prefetch, rest)
                .Replace("sealed class Editor", rest.Contains("partial") ? "sealed partial class Editor" : "sealed class Editor"))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    /// <summary>A server action's body does not cross, so one that a prefetch and an action call is the server's.</summary>
    [Fact]
    public void WhatAServerActionCallsToo_IsTheServersToo() =>
        Run(Page("private CodeEditorController _held = new();", "Fill();",
                "private void Fill() => _held.Insert(\"loaded\"); [ServerAction] public Task Save() { Fill(); return Task.CompletedTask; }"))
            .Reported.Should().ContainSingle().Which.Id.Should().Be("EQ2117");

    /// <summary>An override of a marked method is an action too, since the mark is inherited (#2817).</summary>
    [Theory]
    [InlineData("[ServerAction] ", 1)]
    [InlineData("", 0)]
    public void WhatAnOverrideOfAServerActionCalls_IsTheServersToo(string mark, int told) =>
        Run($"public abstract class Saving : StatefulComponent {{ {mark}public virtual Task Save() => Task.CompletedTask; }}\n"
                + Page("private CodeEditorController _held = new();", "Fill();",
                    "private void Fill() => _held.Insert(\"loaded\"); public override Task Save() { Fill(); return Task.CompletedTask; }")
                .Replace(": StatefulComponent, IServerPrefetch", ": Saving, IServerPrefetch"))
            .Reported.Select(said => said.Id).Should().Equal(Enumerable.Repeat("EQ2117", told));

    /// <summary>One the browser calls too fills its own in there. Whoever calls it: another method, an interface's member, the
    /// constructor, an initializer's lambda, a component inside the component.</summary>
    [Theory]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); void IDisposable.Dispose() => Fill();")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private Editor() => Fill(); public static Editor Make() => new();")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private static readonly Action<Editor> Reset = page => page.Fill();")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private sealed class Row(Editor page) : StatelessComponent { public override VisualNode Build(ComponentContext context) => new Button(\"x\", onPressed: page.Fill); }")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private class Named(string name) { public string Name => name; } private sealed class Row(Editor page) : Named(\"row\") { public void Press() => page.Fill(); }")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private record Named(string Name); private sealed record Row(Editor Page) : Named(\"row\") { public void Press() => Page.Fill(); }")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private partial void Again(); private partial void Again() => Fill(); public void Pressed() => Again();")]
    [InlineData("private void Fill() => _held.Insert(\"kept\"); private void Again() => Fill(); public void Pressed() => Again();")]
    [InlineData("public void Fill() => _held.Insert(\"kept\");")]
    public void WhatTheBrowserCallsToo_IsNoMistake(string rest) =>
        Run(Page("private CodeEditorController _held = new();", "Fill();", rest)
            .Replace("sealed class Editor", rest.Contains("partial") ? "sealed partial class Editor" : "sealed class Editor")
            .Replace("StatefulComponent, IServerPrefetch", rest.Contains("IDisposable") ? "StatefulComponent, IServerPrefetch, IDisposable" : "StatefulComponent, IServerPrefetch"))
            .Reported.Should().BeEmpty();

    [Theory]
    [InlineData("Navigator? _held;", "if (_held is null) _pressed = 1;")]
    [InlineData("Navigator _held = null!;", "_pressed = _held.Location.Length;")]
    [InlineData("Navigator? _held;", "_pressed = _held?.Location.Length ?? 0;")]
    [InlineData("CodeEditorController _held = new();", "_pressed = _held.Document.Text.Length;")]
    [InlineData("CodeEditorController _held = new();", "_pressed = _held.CopyText().Length;")]
    [InlineData("CodeEditorController _held = new();", "var editor = _held; editor = new CodeEditorController(); _pressed = 1;")]
    [InlineData("List<AccordionItem> _held = [];", "_pressed = _held.Count(item => item.Title is not null);")]
    [InlineData("List<AccordionItem> _held = [];", "if (_held.Any()) _pressed = 1;")]
    [InlineData("List<FocusNode> _held = [];", "if (_held.Contains(new FocusNode())) _pressed = _held.Count;")]
    [InlineData("List<FocusNode> _held = [];", "var all = _held.ToList(); all.Add(new FocusNode());")]
    [InlineData("List<FocusNode> _held = [];", "var all = new List<FocusNode>(_held); all.Add(new FocusNode());")]
    [InlineData("Dictionary<string, FocusNode> _held = [];", "if (_held.TryGetValue(\"a\", out var node)) _pressed = 1;")]
    [InlineData("Navigator _held = null!;", "ArgumentNullException.ThrowIfNull(_held);")]
    [InlineData("FocusNode _held = new();", "var all = new List<FocusNode> { _held }; all.Add(_held); _pressed = all.Count;")]
    // A name that is given an object of the code's own is that one's.
    [InlineData("CodeEditorController? _held;", "var editor = _held; if (editor is null) { editor = new CodeEditorController(); editor.Insert(\"x\"); }")]
    [InlineData("List<CodeEditorController> _held = [];", "foreach (var one in _held) { if (one is { } editor) { editor = new CodeEditorController(); editor.Insert(\"x\"); } }")]
    // A list a query answers is the code's own, and so is what it makes or is given beside.
    [InlineData("List<FocusNode> _held = [];", "var some = _held.Where(node => node is not null).ToList(); some.Clear(); some[0] = new FocusNode();")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.Select(_ => new CodeEditorController()).First().Insert(\"x\");")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.Append(new CodeEditorController()).Last().Insert(\"x\");")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.ConvertAll(_ => new CodeEditorController())[0].Insert(\"x\");")]
    [InlineData("List<(int Count, FocusNode Focus)> _held = [];", "foreach (var one in _held) { var row = one; row.Count = 3; _pressed += row.Count; }")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.CopyTo(new CodeEditorController[1]);")]
    [InlineData("System.Collections.Immutable.ImmutableList<FocusNode> _held = [];", "_pressed = _held.Add(new FocusNode()).Count;")]
    [InlineData("FocusNode _held = new();", "_pressed = new Editor { _held = new FocusNode() }._pressed;")]
    // The app's own data is asked by its methods, whatever they take.
    [InlineData("List<Entry> _held = [];", "if (_held.IsEmpty()) _pressed = 1;")]
    [InlineData("List<Entry> _held = [];", "_held.ForEach(entry => _pressed += entry.Count);")]
    [InlineData("List<Entry> _held = [];", "_pressed = _held.Count(entry => entry.Matches(\"a\"));")]
    [InlineData("List<Entry> _held = [];", "_pressed = Of(_held);")]
    [InlineData("Entry? _held;", "if (_held is not null && _held.Equals(null)) _pressed = 1;")]
    [InlineData("Entry? _held;", "if (_held == new Entry(\"\", null!)) _pressed = 1;")]
    [InlineData("Entry? _held;", "if (_held is { } entry) _pressed = (entry with { Count = 2 }).Count;")]
    [InlineData("Dictionary<string, FocusNode> _held = [];", "foreach (var name in _held.Keys) _pressed += name.Length;")]
    [InlineData("List<FocusNode> _held = [];", "_pressed = new List<FocusNode>().Count(_held.Contains);")]
    // A verb is a word of its own, and a query's says nothing of a change.
    [InlineData("List<Entry> _held = [];", "_pressed = _held.Sorted().Count;")]
    [InlineData("Entry _held = new(\"\", null!);", "_pressed = _held.AddressLine(1).Length + _held.Take(3).Count;")]
    [InlineData("HashSet<FocusNode> _held = [];", "if (_held.SetEquals([])) _pressed = 1;")]
    [InlineData("List<FocusNode> _held = [];", "foreach (var one in Enumerable.Reverse(_held)) _pressed++;")]
    [InlineData("IReadOnlyList<FocusNode> _held = [];", "foreach (var one in _held.Reverse().Append(new FocusNode())) _pressed++;")]
    // What it is put in fills nothing of it in.
    [InlineData("FocusNode _held = new();", "var own = new Section(\"Own\", _held); _pressed = own.Title.Length;")]
    [InlineData("FocusNode _held = new();", "var own = new Dictionary<string, FocusNode>(); if (own.TryAdd(\"focus\", _held)) _pressed = 1;")]
    [InlineData("FocusNode _held = new();", "var own = new Dictionary<string, FocusNode>(); own.Add(\"focus\", _held); System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(own, \"a\", out _) = _held;")]
    [InlineData("FocusNode _held = new();", "var own = new FocusNode[2]; Array.Fill(own, _held);")]
    [InlineData("FocusNode[] _held = [];", "var own = new List<FocusNode>(); own.AddRange(source: _held); _pressed = own.Count;")]
    [InlineData("VisualNode? _held;", "var own = new Card(_held!); _pressed = own.GetHashCode();")]
    [InlineData("List<CodeEditorController> _held = [];", "_held.ForEach(editor => new List<CodeEditorController> { new() }.ForEach(own => own.Insert(\"x\")));")]
    // What a hand keeps is read too, and a list a query answers of it is the code's own.
    [InlineData("Chapter _held = new(null!);", "if (_held.Lines.Contains(\"a\")) _pressed = _held.Lines.Count + _held.By.Name.Length;")]
    [InlineData("Chapter _held = new(null!);", "var all = _held.Lines.ToList(); all.Add(\"x\"); var by = _held.By.Copy(); by.Name = \"x\";")]
    [InlineData("Chapter _held = new(null!);", "var line = string.Join(\", \", _held.Lines); line += \"x\"; _pressed = line.Length;")]
    [InlineData("CodeEditorController _held = new();", "_pressed = _held.KeyBindings.Count;")]
    public void AReadOfOne_IsNoMistake(string field, string prefetch) =>
        Run(AppsData + Page("private " + field, prefetch, "private static int Of(List<Entry> entries) => entries.Count;")).Reported.Should().BeEmpty();

    /// <summary>What the browser's code does with one is what one is for.</summary>
    [Fact]
    public void AHandTheBrowserUses_IsNoMistake() =>
        Run(Page("private Navigator? _held;", rest: "private void Go(ComponentContext context) { _held = Navigator.Of(context); _held.Go(\"/\"); }"))
            .Reported.Should().BeEmpty();

    /// <summary>
    /// A struct and a record are data whatever they keep, so nothing holds one back, and the browser makes it again from what
    /// it shows. A <c>SheetValue</c> kept its text in a private field its <c>Text</c> was computed from, so the text a page
    /// loaded arrived and nothing took it (#3001). So what one keeps is what it shows: each store is an automatic property's,
    /// or a property's that a setter fills, which is the way the browser gives it back. The few that keep more are below, each
    /// with what brings it back or why no page loads it.
    /// </summary>
    [Fact]
    public void AValueOfTheContract_ShowsAllItKeeps()
    {
        var values = TypesOfTheContract().Where(type => type.TypeKind == TypeKind.Struct || type.IsRecord).ToList();
        values.Should().HaveCountGreaterThan(80).And.Contain(type => type.Name == "SheetValue");

        var kept = values.SelectMany(type => KeptFromTheWire(type).Select(name => $"{NameOf(type)}.{name}")).ToList();
        var listed = KeepingMore.SelectMany(one => one.Stores).ToList();
        kept.Except(listed).Should().BeEmpty("the browser makes a value again from what it shows, and gives nothing back to these");
        listed.Except(kept).Should().BeEmpty("the list names what is there, and only shrinks");
    }

    private static readonly (string Why, string[] Stores)[] KeepingMore =
    [
        ("a public property answers it, and its setter fills it with what it was given once it has checked it",
        [
            "eQuantic.UI.Primitives.BoxStyle._background", "eQuantic.UI.Primitives.BoxStyle._collapsed",
            "eQuantic.UI.Primitives.BoxStyle._border", "eQuantic.UI.Primitives.BoxStyle._shadows",
            "eQuantic.UI.Primitives.BorderSide._width",
            "eQuantic.UI.Primitives.ContentStyle._iconSize",
            "eQuantic.UI.Primitives.StyleDiff._background", "eQuantic.UI.Primitives.StyleDiff._shadows",
            "eQuantic.UI.Primitives.ThemeBorderSide._width", "eQuantic.UI.Primitives.VectorShape._hover",
        ]),
        ("the wire writes a token by its legs, and each side reads them back (EqJson)",
        [
            "eQuantic.UI.Primitives.ColorToken._mediumDark", "eQuantic.UI.Primitives.ColorToken._mediumLight",
            "eQuantic.UI.Primitives.ColorToken._moreDark", "eQuantic.UI.Primitives.ColorToken._moreLight",
        ]),
        ("the stops and the layers are the constructor's, which Stops and Layers answer and the twin holds, and the rest is computed from them",
        [
            "eQuantic.UI.Primitives.Gradient._resolved", "eQuantic.UI.Primitives.Gradient._stops",
            "eQuantic.UI.Primitives.LayeredBrush._layers",
            "eQuantic.UI.Primitives.OpacityGradient._resolved", "eQuantic.UI.Primitives.OpacityGradient._stops",
        ]),
        ("a border's sides are the constructor's, which its four sides answer and the twin holds, and the rest is what a setter of its own took",
        [
            "eQuantic.UI.Primitives.Border._align", "eQuantic.UI.Primitives.Border._overlay", "eQuantic.UI.Primitives.Border._rest",
            "eQuantic.UI.Primitives.Border._start",
            "eQuantic.UI.Primitives.ThemeBorder._align", "eQuantic.UI.Primitives.ThemeBorder._overlay",
        ]),
        ("the twin holds the members the wire writes, which each of them shows",
        [
            "eQuantic.UI.Primitives.ThemeBrush._colors", "eQuantic.UI.Primitives.ThemeBrush._opacity",
            "eQuantic.UI.Primitives.ThemeColor._node", "eQuantic.UI.Primitives.TileLength._given",
            "eQuantic.UI.Primitives.WebContent._value",
        ]),
        ("a formula's function is the code that computes it, which no wire carries, so each side makes its own catalogue",
        [
            "eQuantic.UI.Sheet.Formulas.FormulaFunction.LocalName", "eQuantic.UI.Sheet.Formulas.FormulaFunction.MeasuresArrays",
            "eQuantic.UI.Sheet.Formulas.FormulaFunction.Placed", "eQuantic.UI.Sheet.Formulas.FormulaFunction.ShapedLikeFirst",
        ]),
        ("a phone's own function for a text size, which its shell hands; on the web a text size is the factor alone",
        [
            "eQuantic.UI.Primitives.TypeScale._size",
        ]),
        ("a scope one build opens and closes, which no page keeps",
        [
            "eQuantic.UI.Primitives.ComponentBoundary.Expansion._entered", "eQuantic.UI.Primitives.ComponentBoundary.Expansion._restore",
        ]),
        ("a scroll view hands it to its slivers on each build, with what the view remembers of its boxes, and no page keeps one",
        [
            "eQuantic.UI.Components.SliverContext.Extents", "eQuantic.UI.Components.SliverContext.Place",
        ]),
    ];

    /// <summary>
    /// The rule reads what a type declares in public, since a compilation reads no more of a referenced assembly. What
    /// makes a class a hand is what it keeps in private, which the wire cannot say and the browser's copy would lack,
    /// so every class of the contract is read whole here, from what each project built: one that keeps something in
    /// private never crosses.
    /// </summary>
    [Fact]
    public void AClassOfTheContractThatKeepsSomethingInPrivate_NeverCrosses()
    {
        var kept = ClassesOfTheContract().Where(KeepsInPrivate).ToList();
        kept.Should().HaveCountGreaterThan(80).And.Contain(type => type.Name == "Navigator");

        Crossing(kept).Should().BeEmpty();
    }

    /// <summary>And the other way: one that keeps nothing in private is data, which a page may load. The rest is what a
    /// page is drawn from, a node and a component, and the few below, each with why it is no data.</summary>
    [Fact]
    public void AClassOfTheContractThatKeepsNothingInPrivate_Crosses()
    {
        var data = ClassesOfTheContract().Where(type => !KeepsInPrivate(type) && !IsDrawn(type)).ToList();

        string.Join(Environment.NewLine, data.Select(NameOf).Except(Crossing(data)).Order(StringComparer.Ordinal)).Should()
            .Be(string.Join(Environment.NewLine, NoData.SelectMany(one => one.Names).Order(StringComparer.Ordinal)));
    }

    private static readonly (string Why, string[] Names)[] NoData =
    [
        ("a piece of a tree, which the page draws",
        [
            "eQuantic.UI.Components.FlexibleSpaceBar", "eQuantic.UI.Components.Sliver", "eQuantic.UI.Components.SliverAppBar",
            "eQuantic.UI.Components.SliverGrid", "eQuantic.UI.Components.SliverPersistentHeader", "eQuantic.UI.Components.SliverToBoxAdapter",
            "eQuantic.UI.Primitives.HeroSide",
        ]),
        ("answers what it is asked, so what it is made for is its methods and not what it holds",
        [
            "eQuantic.UI.Code.CodeKeywordCompletionProvider", "eQuantic.UI.Code.CodeWordCompletionProvider",
            "eQuantic.UI.Code.CodeWordOccurrenceProvider", "eQuantic.UI.Code.JsonLanguage", "eQuantic.UI.Code.PlainTextLanguage",
            "eQuantic.UI.Code.PythonLanguage", "eQuantic.UI.Code.XmlLanguage",
            "eQuantic.UI.Components.SliverGridDelegate", "eQuantic.UI.Components.UniformTableSpans", "eQuantic.UI.Primitives.AbsentMotionSensor",
            "eQuantic.UI.Primitives.CurveSimulation", "eQuantic.UI.Primitives.GestureRecognizerFactory", "eQuantic.UI.Primitives.PhotonTheme",
            "eQuantic.UI.Primitives.Simulation", "eQuantic.UI.Primitives.SingleChildLayoutDelegate", "eQuantic.UI.Primitives.TableSpans",
            "eQuantic.UI.Sheet.SheetEntryLanguage",
        ]),
        ("a file the reader picked and its way to the server, both the browser's own",
        [
            "eQuantic.UI.Primitives.PickedFile", "eQuantic.UI.Primitives.Upload", "eQuantic.UI.Primitives.UploadPolicy",
        ]),
        ("the server's own: its options, and what it answers a request with",
        [
            "eQuantic.UI.Server.Authorization.ServerActionAuthorizationResult", "eQuantic.UI.Server.FrameHostOptions",
            "eQuantic.UI.Server.HtmlTag", "eQuantic.UI.Web.RenderContext",
        ]),
    ];

    private static bool IsDrawn(INamedTypeSymbol type) =>
        Bases(type).Any(at => at.Name is "VisualNode" or "HtmlNode" or "Component" or "Attribute" or "Exception")
        || type.AllInterfaces.Any(contract => contract.Name == "IComponent");

    /// <summary>The names of those the manifest says a page carries, held in a field each.</summary>
    private static List<string> Crossing(IReadOnlyList<INamedTypeSymbol> types)
    {
        var fields = new StringBuilder();
        for (var i = 0; i < types.Count; i++) fields.AppendLine($"private {Written(types[i])}? _of{i};");
        var (manifest, _) = Run(Page(fields.ToString()), ContractReferences.Value);

        manifest.Should().Contain("\"_pressed\"");
        return types.Where((_, i) => manifest.Contains($"\"_of{i}\"", StringComparison.Ordinal)).Select(NameOf).ToList();
    }

    private static string NameOf(INamedTypeSymbol type) => type.ToDisplayString();

    /// <summary>A type as a field of the page names it, a generic one with what each of its parameters is held to.</summary>
    private static string Written(INamedTypeSymbol type) =>
        type.Arity == 0
            ? type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : type.Construct(type.TypeParameters.Select(parameter => parameter.ConstraintTypes.FirstOrDefault()
                    ?? Contract.Value.GetSpecialType(parameter.HasValueTypeConstraint ? SpecialType.System_Int32 : SpecialType.System_String))
                .ToArray()).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>Every assembly an app compiles against, as its project built it, with the framework's.</summary>
    private static readonly Lazy<IReadOnlyList<MetadataReference>> ContractReferences = new(() =>
    {
        var (built, missing) = ContractAssemblies.BuiltApiAssemblies();
        missing.Should().BeEmpty("a class of an assembly this cannot read would pass over the rule without a word");
        var own = built.GroupBy(Path.GetFileName).Select(one => one.OrderBy(path => path, StringComparer.Ordinal).First()).ToList();
        return ContractAssemblies.Framework(own).Concat(own.Select(path => TestReferences.Of(path))).ToList();
    });

    /// <summary>The same assemblies with their private members, which a compiler leaves out unless it is asked.</summary>
    private static readonly Lazy<CSharpCompilation> Contract = new(() => CSharpCompilation.Create("Contract", [], ContractReferences.Value,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, metadataImportOptions: MetadataImportOptions.All)));

    private static IEnumerable<INamedTypeSymbol> ClassesOfTheContract() =>
        TypesOfTheContract().Where(type => type is { TypeKind: TypeKind.Class, IsStatic: false, IsRecord: false });

    private static IEnumerable<INamedTypeSymbol> TypesOfTheContract() =>
        ContractReferences.Value.Select(Contract.Value.GetAssemblyOrModuleSymbol).OfType<IAssemblySymbol>()
            .Where(assembly => ContractAssemblies.SurfaceOf(assembly) == SurfaceClass.Contract)
            .SelectMany(assembly => TypesIn(assembly.GlobalNamespace));

    private static IEnumerable<INamedTypeSymbol> TypesIn(INamespaceOrTypeSymbol space) =>
        space.GetMembers().OfType<INamespaceOrTypeSymbol>().SelectMany(member => member switch
        {
            INamedTypeSymbol type => type.DeclaredAccessibility == Accessibility.Public ? TypesIn(type).Prepend(type) : [],
            _ => TypesIn(member),
        });

    /// <summary>Whether a class, or one it derives from, keeps state no public property answers.</summary>
    private static bool KeepsInPrivate(INamedTypeSymbol type) =>
        Bases(type).Where(at => at.ContainingAssembly.Name.StartsWith("eQuantic", StringComparison.Ordinal))
            .Any(at => at.GetMembers().OfType<IFieldSymbol>().Any(field => field is { IsStatic: false, IsConst: false, DeclaredAccessibility: not Accessibility.Public }
                && !(StoreOf(field) is { } name && at.GetMembers(name).OfType<IPropertySymbol>().Any(property => property.GetMethod?.DeclaredAccessibility == Accessibility.Public))));

    /// <summary>What a value declares and keeps that no name of the wire fills: a field that is no property's store, and the
    /// store of a property no reader sees, or of one that answers what it makes of the store and has no setter.</summary>
    private static IEnumerable<string> KeptFromTheWire(INamedTypeSymbol type) =>
        from field in type.GetMembers().OfType<IFieldSymbol>()
        where field is { IsStatic: false, IsConst: false, DeclaredAccessibility: not Accessibility.Public }
        let name = StoreOf(field)
        where name is null || !type.GetMembers(name).OfType<IPropertySymbol>().Any(property =>
            property.GetMethod is { DeclaredAccessibility: Accessibility.Public } getter && (property.SetMethod is not null || IsAutomatic(getter)))
        select name ?? field.Name;

    private static bool IsAutomatic(IMethodSymbol getter) =>
        getter.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "CompilerGeneratedAttribute");

    private static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType) yield return at;
    }

    /// <summary>The property an auto-property's own field belongs to, by the name the C# compiler gives the field.</summary>
    private static string? StoreOf(IFieldSymbol field) =>
        field.Name.StartsWith('<') && field.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)
            ? field.Name[1..field.Name.IndexOf('>')]
            : null;
}
