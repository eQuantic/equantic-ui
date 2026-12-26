using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Transpiles the REAL shared component sources (<c>eQuantic.UI.Components</c>) with the real
/// compiler — the same pipeline an app build runs — and pins the emitted modules committed at
/// <c>src/eQuantic.UI.Runtime/src/shared/components/</c>, where the runtime's vitest suite EXECUTES
/// them against the vocabulary classes and the generated theme (the write-once proof on web: C#
/// source → eqc → JS → the same DOM the C# WebRealizer produces). The app-shaped fixtures sit in
/// <c>shared/__fixtures__/</c> instead, keeping the package import that is the thing they prove.
/// Refresh both with <c>EQ_UPDATE_TRANSPILED=1</c> after compiler or component changes.
/// </summary>
public class SharedComponentTranspilationTests
{
    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    /// <summary>
    /// The shared library IS its directory. A hand-kept roster here let a new component transpile,
    /// never reach runtime.js, and fail only in the browser with "does not provide an export named
    /// X" — so the set is discovered, and adding a component to the library is the whole ceremony.
    /// </summary>
    internal static string[] SharedSources() => [.. RuntimeTwins.LibrarySources(SrcRoot())];

    /// <summary>
    /// Pure MODEL that the components are written against and that has no platform in it — the two
    /// engines (each its own assembly, every folder of it), the forms' model and the element tree
    /// (docs/ELEMENT-TREE-PLAN.md 3.9). Hand-writing a TypeScript twin of a tokenizer, or of a
    /// reconciler, is exactly the thing this framework exists not to do, so it transpiles with
    /// everything else and the same emission runs on both targets.
    /// </summary>
    internal static string[] SharedModelSources() => [.. RuntimeTwins.ModelSources(SrcRoot())];

    /// <summary>The source tree, which the build that writes the twins' maps reads as this suite does (#2164).</summary>
    private static string SrcRoot() => Path.Combine(RepoRoot(), "src");

    /// <summary>
    /// The folders of Primitives the runtime transpiles, read here and by <see cref="TwinIsTranspiledTests"/>, which
    /// holds every type of them to its <c>[TwinIsTranspiled]</c> mark: an app reaches them as metadata, and the mark is
    /// how its build tells a transpiled twin from a hand-written one. A second copy of this list stopped at Forms, so
    /// Elements, Sorting and Gestures transpiled unmarked, and an object initializer on one of their classes crossed as a
    /// configuration their constructors drop (#1993). The forms' model, the element tree (docs/ELEMENT-TREE-PLAN.md 3.9),
    /// the arithmetic of a sort (#1537), the gesture arena an app's recognizer joins (#1563), the simulations an
    /// animated value runs on (#1559) and the focus object with the manager that walks it (#1897).
    /// </summary>
    internal static readonly IReadOnlyList<string> TranspiledPrimitivesFolders = RuntimeTwins.TranspiledPrimitivesFolders;


    /// <summary>
    /// The three engines' sources, the code editor's, the spreadsheet's and the mask's: each project directory,
    /// recursively, minus what the build writes. Their folders (Document, Languages, Editing…)
    /// organise them for a reader; the transpiler takes all of it, so a type added to any folder
    /// reaches the runtime without a line here.
    /// </summary>
    internal static IEnumerable<string> EngineSources(string root) => RuntimeTwins.EngineSources(Path.Combine(root, "src"));

    /// <summary>
    /// The stateful write-once proof — the SAME authoring shape as the native CounterAppTests
    /// component (fields + SetState + Build), composing the shared Button with a NAMED argument.
    /// Kept as an in-test source: it is a demo/proof, not library surface.
    /// </summary>
    private const string SharedCounterSource = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        public sealed class SharedCounter : StatefulComponent
        {
            private int _count;

            // The C# event-handler idiom (hover intent timers): async is a MODIFIER — the emitted
            // method must carry `async` or its awaits are bundle-time syntax errors.
            private async void BumpSoon()
            {
                await Task.Delay(140);
                SetState(() => _count++);
            }

            // Iterator methods are JS generators — `yield` must land inside a `*method`.
            private IEnumerable<VisualNode> Cells()
            {
                yield return new Text("a", TypeRole.Caption);
                if (_count > 3) yield break;
                yield return new Text("b", TypeRole.Caption);
            }

            public override VisualNode Build(ComponentContext context)
            {
                var column = new Column(gap: Space.S3);
                column.Add(new Text($"Count: {_count}", TypeRole.Title));
                foreach (var cell in Cells()) column.Add(cell);
                column.Add(new Button("Increment", onPressed: () => SetState(() => _count++)));
                column.Add(new Button("Later", onPressed: BumpSoon));
                return column;
            }
        }
        """;

    /// <summary>
    /// The positional-reconciler proof (plan W6 slice 2) — the SAME scenario as the native
    /// ReconcilerTests: a stateful child nested inside a stateful host. The host's SetState rebuilds
    /// its tree with a FRESH child every pass; the web instance store must retain the child by
    /// position (state survives) while <c>AdoptConfig</c> carries the fresh configuration over.
    /// </summary>
    private const string NestedReconcilerSource = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        public sealed class NestedChild : StatefulComponent
        {
            private int _count;
            private string _label;

            public NestedChild(string label = "child")
            {
                _label = label;
            }

            public override VisualNode Build(ComponentContext context)
            {
                var column = new Column(gap: Space.S2);
                column.Add(new Text($"{_label}:{_count}", TypeRole.Caption));
                column.Add(new Button("Add", onPressed: () => SetState(() => _count++)));
                return column;
            }

            public override void AdoptConfig(UiComponent next)
            {
                if (next is NestedChild fresh) _label = fresh._label;
            }
        }

        public sealed class NestedHost : StatefulComponent
        {
            private int _generation;

            public override VisualNode Build(ComponentContext context)
            {
                var column = new Column(gap: Space.S2);
                column.Add(new Button("Bump", onPressed: () => SetState(() => _generation++)));
                column.Add(new NestedChild(label: $"g{_generation}"));
                return column;
            }
        }
        """;

    /// <summary>
    /// The receivers a translation binds once, TYPE-CHECKED: every one of these binds a call's result
    /// as the parameter of an arrow the writer introduces, and most hand that parameter a callback of
    /// the template's own (<c>$0.reduce(($a, $b) => …)</c>). The runtime's strict tsc reads this module
    /// like the components, so a bound parameter that loses its type fails the type-check with TS7006,
    /// which no text pin and no execution can see. TypeScript types an immediately-invoked arrow's
    /// parameters from its arguments; the <c>any</c> once written there threw that type away
    /// (Copilot's third review of #661). A grouping's accumulator is typed the same way, and so is what
    /// a lookup's indexer searches (#727); the LINQ twins' answers keep their types through the call
    /// (#719 to #722). An input a pattern names nothing of is evaluated and discarded through `void`,
    /// never left of a comma as it is, where TypeScript refuses a value it judges free of effects (TS2695,
    /// Copilot's second review of #1157). Never executed: what it proves is the type-check.
    /// </summary>
    private const string BoundReceiversSource = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        public sealed class BoundReceivers : StatelessComponent
        {
            private readonly List<int> _items = [3, 1, 2];
            private readonly List<(int Key, string Name)> _pairs = [(1, "a"), (1, "a"), (2, "b")];
            private readonly Dictionary<string, int> _counts = new() { ["a"] = 1 };
            private readonly List<long> _ticks = [4L, 6L];
            private readonly List<decimal> _prices = [1.5m, 2.25m];
            private bool _seen;
            private int _level = 1;

            private List<int> Items() => _items;

            private List<(int Key, string Name)> Pairs() => _pairs;

            private BoundReceivers Self() => this;

            private static int Twice(int value) => value * 2;

            private static int KeyOf((int Key, string Name) pair) => pair.Key;

            public override VisualNode Build(ComponentContext context)
            {
                var average = Items().Average();
                var doubled = Items().Average(Twice);
                var sum = Items().Sum();
                var total = Pairs().Sum(pair => pair.Key);
                var first = Pairs().OrderBy(KeyOf).First().Name;
                var distinct = Pairs().Distinct().Count();
                Self()._seen |= distinct > 1;
                var count = _counts.TryGetValue(first, out var value) ? value : 0;
                var groups = Items().GroupBy(Twice).Count();
                var lookup = Pairs().ToLookup(KeyOf);
                var named = Pairs().ToLookup(pair => pair.Key, pair => pair.Name);
                var found = lookup[1].Count() + named[2].Count();
                var zipped = Items().Zip(Items()).Sum(pair => pair.First * pair.Second);
                var triples = Items().Zip(Items(), Pairs()).Sum(triple => triple.Third.Key);
                var same = Items().SequenceEqual(Items());
                // A lambda over a long and one over a decimal annotate their parameter as a bigint and the
                // runtime's Decimal, the types the arrays they are handed hold (#758).
                var ticks = _ticks.Select(tick => tick * 2L).Sum();
                var price = _prices.Average(each => each);
                var fallback = Items().FirstOrDefault(9) + Items().LastOrDefault(item => item > 1, 9)
                    + Items().SingleOrDefault(item => item > 2, 9);
                var discarded = (-1 is var _) && (!_seen is var _) && (_level + 1 is var _)
                    && (Items().Count is var _ or 2);
                return new Text($"{average} {doubled} {sum} {total} {first} {distinct} {_seen} {count} "
                    + $"{groups} {found} {zipped} {triples} {same} {fallback} {ticks} {price} {discarded}",
                    TypeRole.Caption);
            }
        }
        """;

    private static Dictionary<string, string> TranspileSharedComponents()
    {
        var modules = new Dictionary<string, string>();
        foreach (var (_, result) in TranspiledSharedComponents()) modules[result.ComponentName] = result.TypeScript;
        return modules;
    }

    /// <summary>
    /// A library module imports every other module of the library from that module's own file, and what the runtime
    /// itself provides through <c>runtime-exports</c> as before (#2196). The aggregator re-exports no twin: the set the
    /// Server builds splits the library into entries, so a twin that took its sibling through the aggregator would pull
    /// every module the aggregator re-exports. A name a module of the runtime's own source owns (the lowering of a
    /// deferred node kind) is taken from that module. A class that EXTENDS the module's own class stays on the aggregator
    /// (<see cref="TwinModules.Aggregated"/>): the two import each other, and a base that took the derived class from its
    /// file would be evaluated after it. A name a module already imports from its own file is left as it is.
    /// </summary>
    private static string ImportsFromTheirModules(string typeScript, string self, IReadOnlySet<string> library,
        TwinModules set)
    {
        var import = Regex.Match(typeScript, @"^import \{ ([^}]*) \} from ""\.\./runtime-exports"";", RegexOptions.Multiline);
        if (!import.Success) return typeScript;
        var names = import.Groups[1].Value.Split(", ");
        var siblings = names.Where(name => name != self && library.Contains(name) && !set.ExtendsSelf(name, self)).ToList();
        var owners = set.Owners;
        var owned = names.Where(name => owners.Any(owner => owner.Exports.Contains(name))).ToList();
        var others = names.Except(siblings).Except(owned).ToList();
        var lines = new List<string>();
        if (others.Count > 0) lines.Add($"import {{ {string.Join(", ", others)} }} from \"../runtime-exports\";");
        lines.AddRange(siblings.Select(name => $"import {{ {name} }} from \"./{name}\";"));
        lines.AddRange(owned.Select(name => $"import {{ {name} }} from \"../{Path.GetFileName(owners.First(owner => owner.Exports.Contains(name)).Module)}\";"));
        return typeScript.Remove(import.Index, import.Length).Insert(import.Index, string.Join("\n", lines));
    }

    /// <summary>
    /// The import an app-shaped fixture makes of the runtime, split by where the runtime's source keeps each name: a twin of the
    /// library from its file under <c>components/</c>, the owner of a deferred lowering from its module, and what is left from
    /// <c>@equantic/runtime</c>.
    /// </summary>
    private static string ImportsFromTheirFiles(string typeScript, IReadOnlySet<string> library, IReadOnlyList<TwinModules.OwnerModule> owners)
    {
        var import = Regex.Match(typeScript, @"^import \{ ([^}]*) \} from ""@equantic/runtime"";", RegexOptions.Multiline);
        if (!import.Success) return typeScript;
        var names = import.Groups[1].Value.Split(", ");
        var twins = names.Where(library.Contains).ToList();
        var owned = names.Where(name => owners.Any(owner => owner.Exports.Contains(name))).ToList();
        var others = names.Except(twins).Except(owned).ToList();
        var lines = new List<string>();
        if (others.Count > 0) lines.Add($"import {{ {string.Join(", ", others)} }} from \"@equantic/runtime\";");
        lines.AddRange(twins.Select(name => $"import {{ {name} }} from \"../components/{name}\";"));
        lines.AddRange(owned.Select(name => $"import {{ {name} }} from \"../{Path.GetFileName(owners.First(owner => owner.Exports.Contains(name)).Module)}\";"));
        return typeScript.Remove(import.Index, import.Length).Insert(import.Index, string.Join("\n", lines));
    }

    /// <summary>Where the library's modules are committed, embedded in the runtime, each with its map.</summary>
    private static string EmbeddedDir() =>
        Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "components");

    /// <summary>Every shared module the pipeline writes, with the C# file it came from: what a test
    /// that reads a module's map needs beside its text (LambdaStatementMapTests).</summary>
    internal static IReadOnlyList<(string SourcePath, CompilationResult Result)> TranspiledSharedComponents() =>
        Transpile().Modules;

    /// <summary>The same modules with the compilation they were written from, which the set's entries are read from.</summary>
    private static (Compilation Compilation, IReadOnlyList<(string SourcePath, CompilationResult Result)> Modules) Transpile()
    {
        var root = RepoRoot();
        var sourcePaths = SharedModelSources()
            .Concat(SharedSources())
            .ToList();

        // The same semantic setup the SDK gives eqc (full resolved references — the SDK passes
        // @(ReferencePathWithRefAssemblies)): here, the test host's trusted platform assemblies,
        // which already include Primitives and eQuantic.UI.Components via project references. Minimal
        // hand-picked refs are NOT equivalent — delegate facades go missing and constructor overloads
        // silently fail to bind (breaking, e.g., named-argument reordering).
        var counterPath = Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "SharedCounter.cs");
        var nestedPath = Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "NestedReconciler.cs");
        var boundPath = Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "BoundReceivers.cs");
        var shapes = ShapeSources(root);
        // The arena's members as an app writes them (#1563): real files, compiled into this suite for the C# side of
        // the arena's fixture, and transpiled here for the browser's.
        var appWritten = AppWrittenFixtureSources(root);
        // The library's trees as the build that writes the twins' maps parses them (RuntimeTwins, #2164).
        var trees = RuntimeTwins.Trees(SrcRoot()).ToList();
        trees.Add(CSharpSyntaxTree.ParseText(SharedCounterSource, path: counterPath));
        trees.Add(CSharpSyntaxTree.ParseText(NestedReconcilerSource, path: nestedPath));
        trees.Add(CSharpSyntaxTree.ParseText(BoundReceiversSource, path: boundPath));
        trees.AddRange(shapes.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)));
        trees.AddRange(appWritten.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)));
        // The shared sources build with <ImplicitUsings> — mirror the generated global usings, or
        // `Action?` fails to bind (CS0246) and the semantic paths silently degrade.
        trees.Add(RuntimeTwins.ImplicitUsingsTree());
        // Full TPA references, INCLUDING eQuantic.UI.Web.Components: since the merge the legacy
        // web set lives outside the eQuantic.UI.Components namespace chain, so the old
        // enclosing-namespace rebinding gotcha is structurally impossible.
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .ToList();
        var compilation = RuntimeTwins.Compilation(trees, references);

        // Not authoritative, and each module carries its map: the settings the build that writes the twins' maps
        // uses (RuntimeTwins.Compiler), so the maps it writes are the ones this pipeline would (#2164).
        var compiler = RuntimeTwins.Compiler(compilation, SrcRoot());

        var modules = new List<(string, CompilationResult)>();
        var compilations = sourcePaths
            .Select(path => (Path: path, Results: compiler.CompileFile(path)))
            .Append((counterPath, compiler.CompileSource(SharedCounterSource, counterPath)))
            .Append((nestedPath, compiler.CompileSource(NestedReconcilerSource, nestedPath)))
            .Append((boundPath, compiler.CompileSource(BoundReceiversSource, boundPath)))
            .Concat(shapes.Select(path => (path, compiler.CompileFile(path))))
            .Concat(appWritten.Select(path => (path, compiler.CompileFile(path))));
        foreach (var (path, results) in compilations)
        {
            foreach (var result in results)
            {
                result.Success.Should().BeTrue(
                    $"{result.ComponentName} must transpile cleanly: " +
                    string.Join("; ", result.Errors.Select(e => e.Message)));
                modules.Add((path, result));
            }
        }
        return (compilation, modules);
    }

    /// <summary>
    /// The emission shapes (#1906): one file each under <c>Fixtures/Shapes</c>, read from the folder, so a pull request
    /// adding one adds its own file and touches nothing another one does. They were one inline source and one list of
    /// names every pull request appended to, and the merge queue met the conflict there three times. What they hold are
    /// the shapes eqc's twins failed the runtime's <c>tsc</c> on: the element engine's (#1303 to #1307), the initializers
    /// of hand-written vocabulary twins (#1823), the generic classes, records and structs (#1845) and those after them.
    /// The project compiles none of them (its own assembly is a reference of the compilation here, and a shape in both
    /// would bind twice); they are written to <c>__fixtures__</c>, where the runtime's <c>tsc</c> reads every line.
    /// </summary>
    private static string[] ShapeSources(string root) =>
        Directory.GetFiles(Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "Shapes"), "*.cs")
            .Order(StringComparer.Ordinal)
            .ToArray();

    /// <summary>What an app writes, as files: the arena's members (#1563) and the code around a focus node (#1897), of
    /// this suite's own, and the dashboard's own recognizer, read from the sample that ships it.</summary>
    private static string[] AppWrittenFixtureSources(string root) =>
    [
        Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "ArenaProbe.cs"),
        Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "ArenaMember.cs"),
        Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "FactoryTypeChange.cs"),
        Path.Combine(root, "samples", "DefaultUIDashboard", "Gestures", "HoldThenDrag.cs"),
        // What an app writes around a focus node (#1897), run by the focus fixture on both sides.
        Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "FocusProbe.cs"),
        Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "FocusSearch.cs"),
    ];

    /// <summary>The source this asks about, kept HERE rather than pointed at a production class.
    /// <para>
    /// It used to read `ButtonStyles.cs`, and that class is gone — its `Metrics` was a tuple view of
    /// seven `Sizing` rungs and its one number moved to the ladder. The rule it was proving is not
    /// about that class and outlived it, so the subject is a source of this test's own: no
    /// production file has to keep carrying an attribute for the compiler's behaviour to stay
    /// asserted, and today no shared component carries it at all.
    /// </para></summary>
    private const string RuntimeProvidedHelperSource = """
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Components;

        [RuntimeProvided]
        public static class PretendHelper
        {
            public const float Answer = 42;

            public static float Twice(float value) => value * 2;
        }
        """;

    [Fact]
    public void RuntimeProvidedStaticHelper_IsNotEmittedAsSharedModule()
    {
        var path = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Components", "PretendHelper.cs");

        var fenced = new ComponentCompiler { SymbolsAreAuthoritative = false }
            .CompileSource(RuntimeProvidedHelperSource, path)
            .ToList();
        fenced.Should().NotContain(result => result.ComponentName == "PretendHelper",
            "[RuntimeProvided] static helpers are supplied by @equantic/runtime, not emitted per app");

        // The A/B, and it is what makes the line above mean anything: the SAME source without the
        // attribute IS emitted. Shape kept from the contributor's original (#148).
        var emitted = new ComponentCompiler { SymbolsAreAuthoritative = false }
            .CompileSource(RuntimeProvidedHelperSource.Replace("[RuntimeProvided]", "", StringComparison.Ordinal), path)
            .ToList();

        emitted.Should().ContainSingle(result => result.ComponentName == "PretendHelper");
        emitted.Single().Success.Should().BeTrue(
            string.Join("; ", emitted.Single().Errors.Select(error => error.Message)));
    }

    /// <summary>
    /// AN EXTENSION GOES HOME, and an extension over the runtime VOCABULARY is no exception. JS has
    /// none, so <c>node.Centered()</c> lowers to <c>VisualNodeExtensions.centered(node)</c> with the
    /// receiver first — the shape every other reduced call already took.
    /// <para>
    /// It used to survive as a reduced call, on the reasoning that the runtime carries the
    /// behaviour as an instance method. It did, because the runtime mirrored it there for this
    /// lowering — on <c>VisualNode</c> AND on <c>Component</c>, with a <c>setCenterWrapper</c> seam
    /// between them to break the import cycle that arrangement created. Three artefacts, and the
    /// collision in #245: <c>class StatTile(string label, bool centered = false)</c> lowered its
    /// captured parameter to a field of that name, the field shadowed the method, and the page
    /// failed only in the browser — <c>statTile(...).centered is not a function</c>.
    /// </para>
    /// <para>
    /// Asked HERE because this is the pipeline where symbols bind. The same question asked of
    /// <c>ComponentCompiler.CompileSource</c> with no project compilation answers
    /// <c>.centered()</c> under either lowering — measured, which is why the coverage test that
    /// used to ask it there is gone rather than inverted.
    /// </para>
    /// </summary>
    [Fact]
    public void AnExtensionOverTheRuntimeVocabulary_GoesHomeToItsStatic()
    {
        var modules = TranspileSharedComponents();

        var home = modules.Where(module => module.Value.Contains("VisualNodeExtensions.centered(",
            StringComparison.Ordinal)).Select(module => module.Key).ToList();
        home.Should().NotBeEmpty("the shared library centres nodes in a dozen places");

        var reduced = modules
            .Where(module => Regex.IsMatch(module.Value, @"(?<!VisualNodeExtensions)\.centered\("))
            .Select(module => module.Key)
            .ToList();
        reduced.Should().BeEmpty(
            "an instance `centered()` is a member every component carries, and a component's own "
            + "primary-constructor parameter named `centered` shadows it (#245)");
    }

    /// <summary>
    /// The source this asks about: a STATIC HELPER that centres a node, and a component that calls
    /// it. Neither is library surface — the question is about the emission, and a production class
    /// carrying it would be a class kept alive for a test.
    /// </summary>
    private const string HelperCentresSource = """
        using eQuantic.UI.Primitives;

        namespace App;

        public static class Helpers
        {
            public static VisualNode Boxed() => new Text("x").Centered();
        }
        """;

    /// <summary>
    /// A HOME THE CONVERSION INTRODUCED IS IMPORTED WHEREVER IT IS INTRODUCED. The call is written
    /// on the receiver, so the home's name appears in no syntax the import scanner walks — the
    /// component path has always merged the conversion's own set for that reason, and the static
    /// helper path merged only the app-level half. Measured, before the fix:
    /// <code>
    /// import { Text } from "@equantic/runtime";
    /// export class Helpers {
    ///     static boxed() { return VisualNodeExtensions.centered(new Text('x')); }
    /// }
    /// </code>
    /// A qualified call to a name the module never imports — "VisualNodeExtensions is not defined",
    /// at LOAD rather than at the call, so the page shows nothing at all.
    /// <para>Mutation: drop the `UsedRuntimeTypes` union from the helper path and the import goes
    /// with it.</para>
    /// </summary>
    [Fact]
    public void AStaticHelper_ImportsTheExtensionHomeItCalls()
    {
        var path = Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Fixtures", "Helpers.cs");
        var compiler = new ComponentCompiler { SymbolsAreAuthoritative = false };
        compiler.SetProjectCompilation(BindingCompilation(HelperCentresSource, path));

        var helper = compiler.CompileSource(HelperCentresSource, path)
            .Single(result => result.ComponentName == "Helpers$boxed").TypeScript;

        helper.Should().Contain("VisualNodeExtensions.centered(", "the extension goes home");
        helper.Should().MatchRegex(@"import \{[^}]*\bVisualNodeExtensions\b[^}]*\} from ""@equantic/runtime""",
            "and a qualified call to a name the module does not import fails the whole module at load");
    }

    /// <summary>
    /// The same question one module kind over: a RECORD whose method centres a node. A record is
    /// emitted by its own emitter with its own import block, so "the component path merges it" says
    /// nothing about this one.
    /// </summary>
    private const string RecordCentresSource = """
        using eQuantic.UI.Primitives;

        namespace App;

        public record Card(string Title)
        {
            public VisualNode Boxed() => new Text(Title).Centered();
        }
        """;

    /// <summary>
    /// AND THE RECORD PATH IS ITS OWN IMPORT BLOCK. `RecordTypeEmitter.EmitModule` builds its
    /// imports from a SYNTAX scan, and a reduced extension call names its home in no syntax — so
    /// the third module kind repeated the second one's bug. Measured, before the fix:
    /// <code>
    /// import { $eq, Text } from "@equantic/runtime";
    /// export class Card { … boxed() { return VisualNodeExtensions.centered(new Text(this.title)); } }
    /// </code>
    /// A qualified call to a name the module never imports, which fails at LOAD rather than at the
    /// call — so a page holding one such record renders nothing at all.
    /// <para>Mutation: drop the `UsedRuntimeTypes` union from the record path and the import goes
    /// with it, while the call stays.</para>
    /// </summary>
    [Fact]
    public void ARecord_ImportsTheExtensionHomeItCalls()
    {
        var path = Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Fixtures", "Card.cs");
        var compiler = new ComponentCompiler { SymbolsAreAuthoritative = false };
        compiler.SetProjectCompilation(BindingCompilation(RecordCentresSource, path));

        var record = compiler.CompileSource(RecordCentresSource, path)
            .Single(result => result.ComponentName == "Card").TypeScript;

        record.Should().Contain("VisualNodeExtensions.centered(", "the extension goes home here too");
        record.Should().MatchRegex(@"import \{[^}]*\bVisualNodeExtensions\b[^}]*\} from ""@equantic/runtime""",
            "and a record module that names a home it does not import dies at load, like any other");
    }

    /// <summary>
    /// A Primitives extension whose home the runtime does NOT provide. `LayoutTransparency` is the
    /// question a realizer asks about a wrapper (does it carry no geometry of its own); a page never
    /// names it, the runtime exports no twin, and the home is `[ServerOnly]`. It stands where
    /// `CurveEvaluator` stood until #1559 crossed that one to the browser, a builder needing the eased
    /// number itself.
    /// </summary>
    private const string HostOnlySource = """
        using eQuantic.UI.Primitives;

        namespace App;

        public static class Wrappers
        {
            public static bool At(SingleChildNode wrapper) => wrapper.IsLayoutTransparent();
        }
        """;

    /// <summary>
    /// A HOME GOES HOME ONLY IF THE RUNTIME SAYS IT PROVIDES ONE, and one the vocabulary keeps on the
    /// host is REFUSED. The namespace cannot decide it: `eQuantic.UI.Primitives` routes to the
    /// runtime implicitly, and it also holds types the runtime deliberately does not export. Sending
    /// `LayoutTransparency.IsLayoutTransparent` home would emit `import { LayoutTransparency } from "@equantic/runtime"`
    /// against a bundle with no such export, which fails the whole module at LOAD. The reduced form
    /// this case pinned until #518 failed at the CALL instead, `wrapper.isLayoutTransparent is not a function`, in a
    /// build that reported nothing. Neither works, so the build says so: EQ2010, and no import.
    /// <para>
    /// `[RuntimeProvided]` is what sends a home home, and it is the attribute's own contract ("the
    /// TS export must carry the SAME name"). `VisualNodeExtensions` carries it; `LayoutTransparency`
    /// carries `[ServerOnly]`.
    /// </para>
    /// <para>Mutation: take the attribute off `VisualNodeExtensions` and the shared twins revert to
    /// `.centered()`, failing the byte fixtures and the pin above; take `[ServerOnly]` off
    /// `LayoutTransparency` and this case fails instead, on a build with no error.</para>
    /// </summary>
    [Fact]
    public void AHostOnlyHome_IsRefused_AndNamesNoImport()
    {
        var path = Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Fixtures", "Wrappers.cs");
        var compiler = new ComponentCompiler { SymbolsAreAuthoritative = false };
        compiler.SetProjectCompilation(BindingCompilation(HostOnlySource, path));

        var result = compiler.CompileSource(HostOnlySource, path)
            .Single(result => result.ComponentName == "Wrappers$at");

        result.Errors.Should().Contain(error => error.Code == "EQ2010" && error.Message.Contains("LayoutTransparency.IsLayoutTransparent"),
            "the call names a home the runtime keeps no twin of, and the build is where to say so");
        result.TypeScript.Should().NotContain("LayoutTransparency",
            "and nothing names, or imports, what the bundle has not");
    }

    /// <summary>
    /// A type of the model declared in the sources beside the assembly that holds it, as the twins' own compilation has the
    /// focus nodes, and handed to a vocabulary node's constructor, which takes the assembly's.
    /// </summary>
    private const string TwiceDeclaredSource = """
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Primitives
        {
            public class FocusNode { }
        }

        namespace App
        {
            public static class Fields
            {
                public static VisualNode Held(FocusNode node, Action<bool> hears) =>
                    new Focus(new Text("x"), focusNode: node, onFocusChange: hears);
            }
        }
        """;

    /// <summary>
    /// NAMED ARGUMENTS KEEP THEIR PLACES WHERE THE CALL BINDS NO CONSTRUCTOR (#1900). The two <c>FocusNode</c>s are two types
    /// to C#, so the call binds none, and its arguments went out in the order written with the skipped one left out:
    /// <c>CodeGoToView</c>'s twin handed its callback to <c>autofocus</c>, and the go-to field never heard the keyboard leave.
    /// </summary>
    [Fact]
    public void ANamedArgument_KeepsItsPlace_WhereAnArgumentsTypeIsDeclaredTwice()
    {
        var path = Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Fixtures", "Fields.cs");
        var compiler = new ComponentCompiler { SymbolsAreAuthoritative = false };
        compiler.SetProjectCompilation(BindingCompilation(TwiceDeclaredSource, path));

        compiler.CompileSource(TwiceDeclaredSource, path).Single(result => result.ComponentName == "Fields$held")
            .TypeScript.Should().Contain("node, false, hears)", "the skipped `autofocus` is passed its default, before the callback");
    }

    /// <summary>
    /// And no construction of the library is laid out by the order it is written in: each that names an argument binds a
    /// constructor, or names the only one that declares what it names.
    /// </summary>
    [Fact]
    public void EveryConstructionOfTheLibraryThatNamesAnArgument_FindsItsConstructor()
    {
        var compilation = Transpile().Compilation;
        var lost = new List<string>();
        var asked = 0;
        foreach (var tree in compilation.SyntaxTrees)
        {
            var helper = new SemanticHelper(compilation.GetSemanticModel(tree));
            foreach (var creation in tree.GetRoot().DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>()
                .Where(creation => creation.ArgumentList?.Arguments.Any(argument => argument.NameColon is not null) == true))
            {
                asked++;
                if (helper.GetConstructor(creation) is null) lost.Add($"{creation.GetLocation().GetLineSpan()}: {creation}");
            }
        }

        asked.Should().BeGreaterThan(100, "a reader that finds no construction proves nothing of any");
        lost.Should().BeEmpty("its arguments would reach the twin in the order written, each in another's place");
    }

    /// <summary>The semantic setup the SDK gives eqc, for a source of this test's own.</summary>
    private static CSharpCompilation BindingCompilation(string source, string path)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(dll => dll.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(dll => (MetadataReference)TestReferences.Of(dll))
            .ToList();
        return CSharpCompilation.Create("BoundProbe",
            [
                CSharpSyntaxTree.ParseText(source, path: path),
                SdkImplicitUsings.Tree(),
            ],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    [Fact]
    public void SharedComponents_TranspiledFixtures_MatchCommittedModules()
    {
        var (compilation, transpiled) = Transpile();
        var modules = transpiled.ToDictionary(module => module.Result.ComponentName, module => module.Result.TypeScript);

        // ONE committed copy per module, and which one it is follows from what the module IS.
        //
        // - components/<N>.ts — every LIBRARY component, embedded in the runtime and re-exported
        //   from its index, with the import source rewritten to the internal aggregator. This set
        //   has to be on disk whatever else is true: the bundle imports it.
        // - __fixtures__/<N>.ts — the app-shaped FIXTURES, keeping "@equantic/runtime",
        //   because what they exist to prove IS the per-app emission. Names carry no suffix so the
        //   relative imports between them resolve.
        //
        // There used to be a second copy of every library component under __transpiled__/, keeping
        // the package specifier for the specs to execute. It added no assertion: `Embedded` is a
        // pure rewrite, so one copy determines the other, and vitest ALIASES "@equantic/runtime" to
        // src/index.ts — the very distinction the second copy carried is erased by the config that
        // makes it runnable, and importing through the alias pulled the barrel (and the other copy)
        // back in as a cycle. The specs import components/ directly now, and ~8,000 generated lines
        // left the repository.
        var fixtureDir = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "__fixtures__");
        var embeddedDir = EmbeddedDir();
        // EVERY module the shared library produces is runtime-provided — a hardcoded roster here
        // meant a new component transpiled fine, never reached runtime.js, and only failed in the
        // browser with "does not provide an export named X". What the library declares IS the set,
        // read from the file each module came from: every other module is an in-test proof, kept out
        // of the runtime a consumer ships (#1906), where a list of their names was kept by hand.
        var library = SharedModelSources().Concat(SharedSources()).Select(Path.GetFullPath).ToHashSet(StringComparer.Ordinal);
        var embeddedNames = transpiled
            .Where(module => library.Contains(Path.GetFullPath(module.SourcePath)))
            .Select(module => module.Result.ComponentName)
            .ToHashSet();
        var set = TwinModules.Read(RepoRoot(), compilation,
            transpiled.Where(module => embeddedNames.Contains(module.Result.ComponentName)).ToList());
        // A fixture is shaped as an app's module and keeps "@equantic/runtime" for what the core exports. A twin of the library is
        // a module of the runtime's set, which an app imports from the entry the manifest names, so the fixture takes it from
        // the file the runtime's source keeps it in, the way the specs resolve a set the browser serves (#2196).
        string Fixture(string typeScript) =>
            ImportsFromTheirFiles(typeScript, embeddedNames, set.Owners);
        string Embedded(string name, string typeScript) =>
            ImportsFromTheirModules(typeScript.Replace("from \"@equantic/runtime\"", "from \"../runtime-exports\""), name, embeddedNames, set);
        // The library modules' MAPS are not written here: they are the build's (#2164), written by the runtime's project
        // through the same RuntimeTwins as this pipeline, and the Server's build composes the set's maps with them.
        // Committed, a map that holds all of its mappings on one line made any two pull requests that moved a line of
        // the library's C# conflict there. They are compared below with the ones this pipeline makes.

        // The set the Server builds from the modules (#2196): each twin's entry, and the modules of the runtime's own
        // source that own a deferred lowering. There is no barrel: what the core carries is what the boot imports. Written
        // beside the twins it is read with.
        var modulesPath = Path.Combine(embeddedDir, "modules.generated.json");
        var modulesJson = set.ToJson();

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_TRANSPILED") == "1")
        {
            Directory.CreateDirectory(fixtureDir);
            Directory.CreateDirectory(embeddedDir);
            foreach (var (name, typeScript) in modules)
            {
                if (embeddedNames.Contains(name))
                    File.WriteAllText(Path.Combine(embeddedDir, $"{name}.ts"), Embedded(name, typeScript));
                else
                    File.WriteAllText(Path.Combine(fixtureDir, $"{name}.ts"), Fixture(typeScript));
            }
            File.WriteAllText(modulesPath, modulesJson);
            return;
        }

        File.ReadAllText(modulesPath).Should().Be(modulesJson,
            "the Server builds the runtime's set from this file, so it must say what the library holds now — regenerate "
            + "with EQ_UPDATE_TRANSPILED=1");

        foreach (var (name, typeScript) in modules)
        {
            var isLibrary = embeddedNames.Contains(name);
            var path = Path.Combine(isLibrary ? embeddedDir : fixtureDir, $"{name}.ts");
            var expected = isLibrary ? Embedded(name, typeScript) : Fixture(typeScript);

            File.Exists(path).Should().BeTrue(
                $"the runtime executes the transpiled {name} in vitest — generate once with EQ_UPDATE_TRANSPILED=1");
            File.ReadAllText(path).Should().Be(expected,
                $"the committed transpiled {name} must be regenerated (EQ_UPDATE_TRANSPILED=1) after compiler/component changes");
        }

        // And every twin's MAP as the build wrote it (#2164): the runtime's project writes them with eqc twin-maps, through
        // RuntimeTwins as this pipeline does but against its own references, and the Server composes the served runtime's
        // map with them, silently without one it cannot find. A map the build did not write, or wrote otherwise, is the
        // overlay naming a C# line of other TypeScript than the module pinned above, and one no module carries is stale.
        // This suite's build builds the Server, whose build writes them, so the folder is there to read.
        var buildsMaps = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "obj", "twin-maps");
        Directory.Exists(buildsMaps).Should().BeTrue("the Server's build, which this suite's build runs, writes the twins' maps there");
        // The build writes the folder again only when a source, a reference or eqc changed, so a folder changed after it
        // is repaired by deleting it, which the messages say.
        const string Repair = " (a folder changed after the build wrote it is written again by deleting "
            + "src/eQuantic.UI.Runtime/obj/twin-maps and building)";
        var maps = transpiled
            .Where(module => embeddedNames.Contains(module.Result.ComponentName) && module.Result.SourceMap is not null)
            .ToDictionary(module => module.Result.ComponentName, module => module.Result.SourceMap!);
        foreach (var (name, map) in maps)
        {
            var path = Path.Combine(buildsMaps, $"{name}.ts.map");
            File.Exists(path).Should().BeTrue($"the build writes {name}'s map, which the served runtime's map leads through{Repair}");
            File.ReadAllText(path).Should().Be(map, $"the build writes {name}'s map of the module pinned above{Repair}");
        }
        var strayMaps = Directory.GetFiles(buildsMaps, "*.ts.map")
            .Select(path => Path.GetFileName(path)[..^".ts.map".Length])
            .Where(name => !maps.ContainsKey(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        string.Join(", ", strayMaps).Should().BeEmpty($"the build writes no map that no module of the library carries{Repair}");

        // Nothing but the twins: a file left behind by a component that was renamed
        // or removed would go on being executed by a spec that still imports it, and the comparison
        // above cannot see a file it never looks for.
        var stray = Directory.GetFiles(embeddedDir, "*.ts")
            .Where(path => path.EndsWith(".ts", StringComparison.Ordinal))
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !embeddedNames.Contains(name!))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        string.Join(", ", stray!).Should().BeEmpty(
            "these modules are in shared/components and the library no longer declares them — delete "
            + "them, or the runtime keeps embedding a component nothing produces");
    }

    /// <summary>
    /// No source map is committed (#2164). A map holds all of its mappings on one line, so a committed one made any two
    /// pull requests that moved a line of the C# it maps conflict on it, and neither could merge until it was written
    /// again: four of the five conflicts that stopped the merge queue on 2026-12-09 were the twins' UI.ts.map. The
    /// twins' maps are the runtime's project's build output, and git's index is what says nothing came back.
    /// </summary>
    [Fact]
    public void NoSourceMapIsCommitted()
    {
        var (exitCode, output, error) = ChildProcess.Git(["ls-files", "--", "*.ts.map", "*.js.map"],
            TimeSpan.FromMinutes(1), RepoRoot());

        exitCode.Should().Be(0, error);
        output.Trim().Should().BeEmpty("a source map is a build output, and committed it conflicts on every line it maps");
    }

    [Fact]
    public void TranspiledButton_ImportsTheVocabularyFromTheRuntime()
    {
        var button = TranspileSharedComponents()["Button"];

        // Vocabulary types resolve to the runtime package (semantic namespace discovery), never ./modules.
        button.Should().Contain("from \"@equantic/runtime\"");
        button.Should().NotContain("from \"./Box\"");
        button.Should().NotContain("from \"./Variant\"", "enums lower to string literals and are never imported");

        // The C# defaults survive as JS parameter defaults.
        button.Should().Contain("variant: any = 'primary'");
        button.Should().Contain("size: any = 'medium'");

        // The BoxStyle object initializer survives as a config object (was silently dropped before).
        button.Should().Contain("new BoxStyle({ height: height");
        // A `const` INLINES at the use site — the same thing Roslyn does for a C# consumer, and what
        // lets a component default to a constant from an assembly the bundle never ships.
        button.Should().Contain("minWidth: this.style?.minWidth ?? (slot?.minWidth ?? (own.minWidth ?? 64))");

        // Each rung read on its own, through the theme's slots in the plan's order (#1241): the
        // button's own ladder, then the theme's Controls, then Sizing, at the context's density. The
        // instance's own style comes ahead of the theme's slot (#1606).
        button.Should().Contain("let ladder = ControlsTheme.merge(own.controls, ControlsTheme.merge((slot?.controls ?? null), (this.style?.controls ?? null)))");
        // The kind is the recipe the slot states for the variant, laid over the box the component built (#2568): the
        // component names no variant of its own. Only that variant's look is read: merging the tables whole merged the
        // other kinds' looks too, on every build.
        button.Should().Contain("let look = VariantStyles.lookOf(own.container, (slot?.container ?? null), this.variant)");
        button.Should().Contain("look = PartStyle.merge(look, mine.of(this.variant))");
        button.Should().Contain("look.applyTo(new BoxStyle({ height: height");
        button.Should().Contain("let height = ControlMetrics$height(context, this.size, ladder)");
        button.Should().Contain("let labelSize = ControlMetrics$labelSize(context, this.size, ladder)");
        button.Should().Contain("let gap = ControlMetrics$gap(context, this.size, ladder)");
        button.Should().NotContain("ButtonStyles", "the tuple view is gone, and the ladder is the surface");
        // Shape is theme-driven (Material overrides the ladder) — resolved from the enum member string,
        // as the default a slot's radius stands in front of.
        button.Should().Contain("theme.shape(this.size === 'xLarge' ? 'large' : 'medium')");
    }

    /// <summary>A CORE page composing shared components through the adapter — the unification bridge.</summary>
    private const string BridgePageSource = """
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Components;
        using eQuantic.UI.Web;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        public class SharedBridgePage : StatelessComponent
        {
            public override IComponent Build(RenderContext context) =>
                new VisualNodeComponent(new Card(new Button("Ok"), CardKind.Outlined));
        }
        """;

    [Fact]
    public void CorePage_ComposingSharedThroughTheAdapter_ImportsItFromTheRuntime()
    {
        var root = RepoRoot();
        var pagePath = Path.Combine(root, "tests", "eQuantic.UI.Web.Tests", "Fixtures", "SharedBridgePage.cs");
        var trees = new List<Microsoft.CodeAnalysis.SyntaxTree>
        {
            CSharpSyntaxTree.ParseText(BridgePageSource, path: pagePath),
            SdkImplicitUsings.Tree(),
        };
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .ToList();
        var compilation = CSharpCompilation.Create("BridgePage", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var result = compiler.CompileSource(BridgePageSource, pagePath).Single();

        result.Success.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.Message)));
        // The adapter carries [RuntimeProvided] → routed to the runtime package, not ./VisualNodeComponent.
        result.TypeScript.Should().Contain("VisualNodeComponent");
        result.TypeScript.Should().Contain("from \"@equantic/runtime\"");
        result.TypeScript.Should().NotContain("from \"./VisualNodeComponent\"");
        result.TypeScript.Should().Contain("new VisualNodeComponent(new Card(new Button(VisualNode.fromString('Ok')), 'outlined'))");
    }

    /// <summary>Compiles a single page source against the full reference set (helper for routing tests).</summary>
    private static string TranspilePage(string source, string fileName)
    {
        var pagePath = Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Fixtures", fileName);
        var trees = new List<Microsoft.CodeAnalysis.SyntaxTree>
        {
            CSharpSyntaxTree.ParseText(source, path: pagePath),
            SdkImplicitUsings.Tree(),
        };
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .ToList();
        var compilation = CSharpCompilation.Create("PageProbe", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var result = compiler.CompileSource(source, pagePath).Single();
        result.Success.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.TypeScript;
    }

    [Fact]
    public void SharedLibraryTypes_AreRuntimeProvided_NeverPerAppModules()
    {
        // The shared-library Button (the ONLY Button since the legacy web set was excised) is
        // runtime-provided: the import routes to @equantic/runtime, never to a per-app module.
        var sharedPage = TranspilePage("""
            using eQuantic.UI.Primitives;
            using eQuantic.UI.Components;
            using eQuantic.UI.Web;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public class SharedButtonPage : StatelessComponent
            {
                public override IComponent Build(RenderContext context) =>
                    new VisualNodeComponent(new Button("shared"));
            }
            """, "SharedButtonPage.cs");

        sharedPage.Should().Contain("Button");
        sharedPage.Should().Contain("from \"@equantic/runtime\"");
        sharedPage.Should().NotContain("from \"./Button\"");
    }

    /// <summary>
    /// A list-detail's titles are builders (#2086), and a string still reads through the lambda: the words cross as
    /// the node C# converts them to on the lambda's return, through the conversion's twin, so each call returns a new
    /// node as it does in C#.
    /// </summary>
    [Fact]
    public void AListDetailsStringTitle_CrossesAsTheNodeItsBuilderReturns()
    {
        var page = TranspilePage("""
            using eQuantic.UI.Primitives;
            using eQuantic.UI.Components;
            using eQuantic.UI.Web;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public class InboxPage : StatelessComponent
            {
                public override IComponent Build(RenderContext context) =>
                    new VisualNodeComponent(new ListDetail(() => new Text("The list"), listTitle: () => "Inbox"));
            }
            """, "InboxPage.cs");

        page.Should().Contain("() => VisualNode.fromString('Inbox')");
    }

    [Fact]
    public void TranspiledSharedCounter_UsesTheDirectStatefulShape()
    {
        var counter = TranspileSharedComponents()["SharedCounter"];

        // The stateful shape: direct SetState on the component.
        counter.Should().Contain("extends StatefulComponent");
        counter.Should().NotContain("createState");

        // C# implicit field default: `private int _count;` must initialize (undefined would poison ++).
        counter.Should().Contain("_count: number = 0;");

        // The NAMED argument lands at the constructor's real position, with the skipped parameters
        // filled from their C# defaults — JS has no named arguments. The words cross as the node C# converts
        // them to, through the conversion's twin (#1607).
        counter.Should().Contain("new Button(VisualNode.fromString('Increment'), 'primary', 'medium', () => this.setState(() => this._count = this._count + 1 | 0))");

        // async void — the modifier drives the emission, not the return type (the site's
        // hover-intent grace timer found this: awaits inside a non-async function don't parse).
        counter.Should().Contain("async bumpSoon(");

        // Iterator methods MATERIALISE: every sequence in the emitted world is an array, so an
        // iterator fills one and returns it. As a JS generator it looked right and then read as
        // undefined the moment any LINQ operator touched the result.
        counter.Should().Contain("cells() {").And.NotContain("*cells(");
        counter.Should().Contain("const $seq$ = []");
        counter.Should().Contain("$seq$.push(new Text('a', 'caption'))");
        counter.Should().Contain("if (this._count > 3) return $seq$;", "`yield break` returns what it built");
    }

    [Fact]
    public void ATranspiledConstructor_AppliesTheConfigObjectLAST()
    {
        var button = TranspileSharedComponents()["Button"];

        // A C# object initializer runs AFTER the constructor, so the config object must be applied
        // after every positional assignment and after the C# body. Handing it to `super()` first put
        // it first, and each positional parameter's own default then overwrote it — which is how
        // `new Button(label, Variant.Outline, SizeVariant.Small) { OnPressed = f }` shipped with
        // `onPressed = null`: a button that renders perfectly and answers nothing.
        button.Should().Contain("super();").And.NotContain("super(props);");
        button.Should().Contain("if (props && typeof props === 'object') Object.assign(this, props);");

        var assign = button.IndexOf("Object.assign(this, props)", StringComparison.Ordinal);
        var positional = button.IndexOf("if (onPressed !== undefined) this.onPressed = onPressed;",
            StringComparison.Ordinal);
        assign.Should().BeGreaterThan(positional, "the initializer is what the author wrote last");
    }

    [Fact]
    public void TranspiledNestedChild_CarriesTheAdoptConfigContract()
    {
        var modules = TranspileSharedComponents();
        var child = modules["NestedChild"];

        // The reconciler contract transpiles as-is: adoptConfig with the declaration-pattern type
        // check, copying the fresh configuration into the retained instance.
        child.Should().Contain("adoptConfig(");
        child.Should().Contain("instanceof NestedChild");
        child.Should().Contain("this._label = ");

        // The host composes the child positionally; the web store reconciles it by lowering path.
        modules["NestedHost"].Should().Contain("new NestedChild(");
    }

    [Fact]
    public void SharedComponentsNeverRebuildAPositionalTwinFromAnObject()
    {
        // A positional twin takes its arguments IN ORDER, so `new TypeStyle({...})` reaches the
        // browser as a control with no size at all. The compiler's rule (patch, never rebuild) is
        // pinned in eQuantic.UI.Compiler.Tests — PositionalRecordWithTests — where it belongs; what
        // this guards is that no shared component ever emits the broken shape.
        foreach (var (name, ts) in TranspileSharedComponents())
            ts.Should().NotContain("new TypeStyle({", $"{name} rebuilds a positional twin");
    }

    /// <summary>
    /// THE ELEMENT ENGINE'S <c>VisitChildren</c> TRANSPILES WITHOUT A FENCE, ahead of E3a (#1127),
    /// which carries the engine into the runtime. The engine as a whole does not transpile yet: it is
    /// <c>[ServerOnly]</c>, its kinds reach the engine's internals, and E3a starts from what refuses
    /// it. So this lifts the REAL text of the method out of <c>Element.cs</c>, <c>NodeElement.cs</c>
    /// and <c>ComponentElement.cs</c> into a probe that holds the same fields, and runs it through eqc.
    /// <para>
    /// Finding exactly one method of that name in each file is part of the check: the runtime twin
    /// has one method per name, and the visitor's overloads are what refused the engine once
    /// (EQ1007). A second <c>VisitChildren</c> in any of the three fails here before it reaches eqc.
    /// </para>
    /// </summary>
    [Fact]
    public void TheElementEnginesVisitChildren_TranspilesWithoutAFence()
    {
        string Method(string file)
        {
            var text = File.ReadAllText(Path.Combine(RepoRoot(), "src", "eQuantic.UI.Primitives", "Elements", file));
            return CSharpSyntaxTree.ParseText(text).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Single(method => method.Identifier.Text == "VisitChildren")
                .WithoutLeadingTrivia().ToFullString();
        }

        var source = $$"""
            using System;
            using System.Collections.Generic;

            namespace Probe;

            public abstract class Element
            {
                {{Method("Element.cs")}}
            }

            public sealed class NodeElement : Element
            {
                private readonly List<Element?> _children = new();

                {{Method("NodeElement.cs")}}
            }

            public sealed class ComponentElement : Element
            {
                private Element? _child;

                {{Method("ComponentElement.cs")}}
            }
            """;
        var path = Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Fixtures", "VisitChildrenProbe.cs");
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(BindingCompilation(source, path));

        var results = compiler.CompileSource(source, path);

        results.Should().OnlyContain(result => result.Success,
            string.Join("; ", results.SelectMany(result => result.Errors).Select(error => $"{error.Code} {error.Message}")));
        foreach (var kind in new[] { "NodeElement", "ComponentElement" })
            Regex.Matches(results.Single(result => result.ComponentName == kind).TypeScript, @"\bvisitChildren\(")
                .Should().ContainSingle($"{kind}'s twin has the one method");
    }
}
