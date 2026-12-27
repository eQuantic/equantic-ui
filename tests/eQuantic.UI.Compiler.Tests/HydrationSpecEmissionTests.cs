using System;
using System.IO;
using System.Linq;
using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// Fase 5, slice 7 — the TYPED BOUNDARY. The compiler knows the C# type of every state field and
/// every Server Action's return, so it writes that knowledge into the twin: a
/// <c>static $hydration</c> map naming each field whose wire form differs from its runtime type
/// (long crosses as a string, decimal as a string, records as plain objects), and an
/// <c>$eq$hydrate</c> around every action result that needs one. The runtime coerces ONCE at the
/// boundary — which is what lets the defensive per-use <c>$eq$num$dec/long</c> wraps go.
/// </summary>
public class HydrationSpecEmissionTests
{
    private const string Page = """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        public sealed record Money(decimal Amount, string Currency);
        public sealed record Todo(long Id, string Title, Money Price);

        [Page("/wallet")]
        public sealed class Wallet : StatefulComponent, IServerPrefetch
        {
            private decimal _total = 0m;
            private long _count;
            private List<Todo> _todos = new();
            private Dictionary<string, decimal> _rates = new();
            private string _label = "";
            private int _clicks;

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                => Task.CompletedTask;

            [ServerAction]
            public async Task<decimal> LoadTotal() { await Task.Delay(1); return 1.5m; }

            [ServerAction]
            public async Task<List<Todo>> LoadTodos() { await Task.Delay(1); return new(); }

            [ServerAction]
            public async Task<string> LoadLabel() { await Task.Delay(1); return "x"; }

            public override VisualNode Build(ComponentContext context)
                => new Text(_label, TypeRole.BodyM, context.Theme.TextPrimary);
        }
        """;

    [Fact]
    public void StateFields_CarryTheirHydrationMap()
    {
        var result = Compile();
        // Every value the server carries here, as the manifest lists it: by its wire spec where its
        // JSON form differs from its runtime type, and 'declared' where it does not.
        // A static GETTER, read when the runtime hydrates: a field initializer naming a class runs
        // when this class is defined, and inside the runtime bundle's import cycles that came before
        // the named class existed (a TDZ ReferenceError that stopped the whole bundle loading).
        Assert.Contains("static get $hydration()", result);
        Assert.Contains(
            "return { _clicks: 'declared', _count: $eq$hydrate$long, _label: 'declared', _rates: { dict: $eq$hydrate$decimal }, "
            + "_todos: [Todo], _total: $eq$hydrate$decimal };",
            result);
    }

    [Fact]
    public void AComponentTheManifestDoesNotDescribe_ListsNothing()
    {
        // Compiled without the generator there is no manifest, so the server carries nothing to this
        // page and its twin lists nothing to adopt: the two halves read one description.
        var page = new ComponentCompiler().CompileSource(Page, "Wallet.cs").Single(r => r.ComponentName == "Wallet");

        Assert.DoesNotContain("$hydration", page.TypeScript);
    }

    /// <summary>A rectangular array crosses as its lengths and its elements, so it always carries a spec, which
    /// names its elements' or says they arrive as they are (#2651).</summary>
    [Theory]
    [InlineData("int[,]", "{ rectangular: null }")]
    [InlineData("long[,,]", "{ rectangular: $eq$hydrate$long }")]
    [InlineData("Todo[,]?", "{ rectangular: Todo }")]
    [InlineData("decimal[][,]", "[{ rectangular: $eq$hydrate$decimal }]")]
    [InlineData("decimal[,][]", "{ rectangular: [$eq$hydrate$decimal] }")]
    [InlineData("List<int[,]>", "[{ rectangular: null }]")]
    public void ARectangularArray_CarriesTheSpecThatRebuildsIt(string type, string spec)
    {
        var result = Compile(Page.Replace("private string _label", $"private {type} _grid = null!; private string _label"));

        Assert.Contains($"_grid: {spec}", result);
    }

    [Fact]
    public void ActionResults_HydrateByTheReturnTypeSpec()
    {
        var result = Compile();
        Assert.Contains("return $eq$hydrate(await getServerActionsClient().invoke('Wallet/LoadTotal', []), $eq$hydrate$decimal)", result);
        Assert.Contains("return $eq$hydrate(await getServerActionsClient().invoke('Wallet/LoadTodos', []), [Todo])", result);
        // An identity return stays a bare invoke — the common case keeps its shape.
        Assert.Contains("return await getServerActionsClient().invoke('Wallet/LoadLabel', [])", result);
    }

    /// <summary>A server action's `in` goes to the server, so it is the value there and at the call (#2960).</summary>
    [Fact]
    public void AnActionsInParameter_IsTheValue()
    {
        var result = Compile(Page.Replace("private string _label",
            "[ServerAction] public Task<int> LoadOf(in int id) => Task.FromResult(id); private async Task Ask(int id) { await LoadOf(in id); } private string _label"));

        Assert.Contains("async loadOf(id: number)", result);
        Assert.Contains("invoke('Wallet/LoadOf', [id])", result);
        Assert.Contains("await this.loadOf(id)", result);
    }

    [Fact]
    public void RecordTwins_CarryTheirOwnMap()
    {
        var compiler = new ComponentCompiler();
        var results = compiler.CompileSource(Page, "Wallet.cs");
        var todo = results.Single(r => r.ComponentName == "Todo").TypeScript;
        var money = results.Single(r => r.ComponentName == "Money").TypeScript;
        // The member that hydrates, by its camelCased twin name; nested records point at the class.
        Assert.Contains("static get $hydration() { return { id: $eq$hydrate$long, price: Money }; }", todo);
        Assert.Contains("static get $hydration() { return { amount: $eq$hydrate$decimal }; }", money);
        // The map is the only runtime mention of Money in Todo's module — the import must follow.
        Assert.Contains("import { Money } from \"./Money\";", todo);
    }

    [Fact]
    public void CompatFields_DefaultToTheirRuntimeType()
    {
        // `long _count;` (no initializer) must default 0-as-BigInt: the default IS the field's
        // runtime type — both for arithmetic before any hydration and as the witness legacy
        // payloads are typed by.
        var result = Compile();
        Assert.Contains("$eq$num$long(0)", result);
    }

    /// <summary>
    /// A float crosses the wire as the shortest text that names its SINGLE, and JavaScript parses that
    /// text as the nearest double — a different number until it is rounded back. So a float field, a
    /// float? field and a record's float member all carry <c>$eq$hydrate$single</c>; a double needs no spec, so a
    /// page lists it as <c>'declared'</c> and a record does not list it.
    /// </summary>
    /// <summary>
    /// A vocabulary value type the runtime ships crosses STRUCTURALLY, since its members are known
    /// here, and NAMES its twin, so the payload is rebuilt on that prototype. Before `$eq$hydrate$single` a
    /// Rect needed no spec at all; the first structural spec it got was a plain copy, and a Rect in
    /// a payload lost its getters and methods.
    /// </summary>
    [Fact]
    public void ARuntimeValueType_IsRebuiltOnItsTwin()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            [Page("/frame")]
            public sealed class Frame : StatefulComponent, IServerPrefetch
            {
                private Rect _box;

                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        // The vocabulary has to BIND for its members to be known, which takes the project's
        // compilation with Primitives referenced, as eqc builds it.
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Frame.cs"));
        var results = compiler.CompileSource(source, "Frame.cs");
        var page = results.Single(r => r.ComponentName == "Frame");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        Assert.Contains("_box: { of: Rect, members: { x: $eq$hydrate$single, y: $eq$hydrate$single, width: $eq$hydrate$single, height: $eq$hydrate$single } }", page.TypeScript);
    }

    /// <summary>
    /// A vocabulary type that holds ITSELF names its twin (#2568's review): a <see cref="eQuantic.UI.Primitives.ThemeColor"/> laid
    /// over another carries the other as its <c>Under</c>, which a spec described member by member would cut where it began,
    /// handing the browser the plain object the wire wrote. The twin's own <c>$hydration</c> revives it, nested as deep as it
    /// goes, and a part look that holds colours names that twin for each of them.
    /// </summary>
    [Fact]
    public void AVocabularyTypeThatHoldsItself_NamesItsTwin()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            [Page("/ink")]
            public sealed class Ink : StatefulComponent, IServerPrefetch
            {
                private ThemeColor? _ink;
                private PartStyle _look = new();
                private Brush? _fill;

                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Ink.cs"));
        var page = compiler.CompileSource(source, "Ink.cs").Single(r => r.ComponentName == "Ink");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));

        page.TypeScript.Should().Contain("_ink: ThemeColor", "the colour is its twin's own to revive, nested colours included");
        page.TypeScript.Should().Contain("colors: [ThemeColor]", "a part look's colours are revived on that twin");
        page.TypeScript.Should().NotContain("of: ThemeColor", "described member by member the colour was cut where it nested");
        // A brush's hierarchy holds itself too (a layered brush holds brushes, #2528), so its twin is named and each
        // payload is rebuilt on the twin of the kind it says, as a field and as the shape of a look's fill.
        page.TypeScript.Should().Contain("_fill: Brush");
        page.TypeScript.Should().Contain("shape: Brush");
        page.TypeScript.Should().NotContain("of: Brush", "described kind by kind the spec that reached Brush again was cut");
    }

    /// <summary>
    /// A CLOSED vocabulary hierarchy held by its base, as C# writes it, crosses as the kind it is (#1938): the base's
    /// twin reads the kind the payload carries (<c>$kindOf</c>), and each kind is described on its own twin. Described
    /// by the base alone, a mask in a page's state was rebuilt on the abstract twin with no kind, and its CSS threw.
    /// A field of a kind itself is rebuilt on that kind's twin, as any vocabulary value is.
    /// </summary>
    [Fact]
    public void AClosedHierarchyHeldByItsBase_CrossesAsTheKindItIs()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            [Page("/kept")]
            public sealed class Kept : StatefulComponent, IServerPrefetch
            {
                private OpacityGradient? _mask;
                private Pattern? _pattern;
                private GridPattern? _grid;
                private SolidBrush? _ink;

                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Kept.cs"));
        var results = compiler.CompileSource(source, "Kept.cs");
        var page = results.Single(r => r.ComponentName == "Kept");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));

        // OpacityGradient is read from metadata, and its constructor is private protected, which a reference
        // assembly does not keep: its own entry holds only what it stores, and each kind is handed its stops by its
        // own public constructor (#2073).
        Assert.Contains($"_mask: {{ of: OpacityGradient, members: {{}}, kinds: [{{ of: LinearOpacityGradient, members: "
            + $"{{ angle: $eq$hydrate$single, stops: {Stops} }} }}, {{ of: RadialOpacityGradient, members: {{ center: {PointSpec}, extent: {ExtentSpec}, "
            + $"stops: {Stops} }} }}] }}", page.TypeScript);
        // A kind's own members come before its bases': a pattern's attachment, then the areas every brush has (#2528).
        Assert.Contains("_pattern: { of: Pattern, members: { attachment: $eq$hydrate$enum, area: $eq$hydrate$enum, clipTo: $eq$hydrate$enum }, kinds: [", page.TypeScript);
        foreach (var kind in new[] { "DrawingPattern", "GridPattern", "ImagePattern" })
            Assert.Contains($"{{ of: {kind}, members: {{", page.TypeScript);
        Assert.Contains("_grid: { of: GridPattern, members: {", page.TypeScript);
        // A solid crosses as the token it holds, which its twin reads before its members (Brush.$revive, #2528).
        Assert.Contains("_ink: { of: SolidBrush, members: {", page.TypeScript);
    }

    /// <summary>What a stop list of a mask hydrates as: each stop on its twin, its two floats rounded to singles.</summary>
    private const string Stops = "[{ of: OpacityStop, members: { offset: $eq$hydrate$single, opacity: $eq$hydrate$single } }]";
    private const string PointSpec = "{ of: Point, members: { x: $eq$hydrate$single, y: $eq$hydrate$single } }";
    private const string ExtentSpec = "{ of: RadialExtent, members: { kind: $eq$hydrate$enum, x: $eq$hydrate$single, y: $eq$hydrate$single } }";

    /// <summary>
    /// A vocabulary value built in its constructor crosses with what it was built with (#1938): its get-only members
    /// that hold what the constructor was handed (<c>Stops</c>, <c>Center</c>, <c>Extent</c>, <c>RadialExtent.Kind</c>,
    /// <c>DrawingPattern.Artwork</c>) are data, each rebuilt on its own twin, and what it computes from them
    /// (<c>Resolved</c>) is not, the twin deriving it. Only settable members were data, so a mask held by its base kept
    /// its stops as the plain JSON the wire wrote, and one held as its own kind, whose members were then all get-only,
    /// named no twin and arrived as a plain object, which no <c>is</c> test recognised.
    /// </summary>
    [Fact]
    public void AValueBuiltInItsConstructor_CrossesWithWhatItWasBuiltWith()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            [Page("/built")]
            public sealed class Built : StatefulComponent, IServerPrefetch
            {
                private RadialOpacityGradient? _radial;
                private LinearOpacityGradient? _linear;
                private RadialExtent _extent;
                private DrawingPattern? _drawing;
                private ITableScrollModel? _scroll;

                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Built.cs"));
        var results = compiler.CompileSource(source, "Built.cs");
        var page = results.Single(r => r.ComponentName == "Built");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));

        Assert.Contains($"_radial: {{ of: RadialOpacityGradient, members: {{ center: {PointSpec}, extent: {ExtentSpec}, stops: {Stops} }} }}",
            page.TypeScript);
        Assert.Contains($"_linear: {{ of: LinearOpacityGradient, members: {{ angle: $eq$hydrate$single, stops: {Stops} }} }}", page.TypeScript);
        Assert.Contains($"_extent: {ExtentSpec}", page.TypeScript);
        Assert.Contains("_drawing: { of: DrawingPattern, members: { artwork: { of: VectorDrawing, members: {", page.TypeScript);
        Assert.DoesNotContain("resolved:", page.TypeScript);
        // An interface has no twin to build on: the runtime exports no value of its name.
        Assert.DoesNotContain("of: ITableScrollModel", page.TypeScript);
    }

    /// <summary>
    /// …and one the browser holds as DATA (<c>[TwinIsData]</c>) crosses as its members alone, naming
    /// no twin to build on: its export is a companion of statics, never a class. A <c>Curve</c> in a
    /// page's state named <c>of: Curve</c>, the design system's object, and the hydration's
    /// <c>instanceof</c> over it threw before the page could hydrate (#518).
    /// </summary>
    [Fact]
    public void ARuntimeValueTypeHeldAsData_CrossesAsItsMembers()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            [Page("/glide")]
            public sealed class Glide : StatefulComponent, IServerPrefetch
            {
                private Curve _easing;

                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Glide.cs"));
        var page = compiler.CompileSource(source, "Glide.cs").Single(r => r.ComponentName == "Glide");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        Assert.Contains("_easing: { members: { x1: $eq$hydrate$single, y1: $eq$hydrate$single, x2: $eq$hydrate$single, y2: $eq$hydrate$single } }", page.TypeScript);
        Assert.DoesNotContain("of: Curve", page.TypeScript);
    }

    [Fact]
    public void AFloat_HydratesAsASingle_AndADoubleDoesNot()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            public sealed record Reading(float Value, double Precise);

            [Page("/gauge")]
            public sealed class Gauge : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private float _level;
                private float? _target;
                private double _exact;
                private Reading _last = new(0, 0);

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Gauge.cs"));
        var results = compiler.CompileSource(source, "Gauge.cs");
        var page = results.Single(r => r.ComponentName == "Gauge");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        Assert.Contains("return { _exact: 'declared', _last: Reading, _level: $eq$hydrate$single, _target: $eq$hydrate$single };", page.TypeScript);
        var reading = results.Single(r => r.ComponentName == "Reading").TypeScript;
        Assert.Contains("static get $hydration() { return { value: $eq$hydrate$single }; }", reading);
    }

    /// <summary>
    /// A record of the app's own source whose widest constructor is private still crosses with what it was built
    /// with: source is the same source in every build, so every constructor of it counts, and only a type read from
    /// metadata is matched to its public ones (#2073).
    /// </summary>
    [Fact]
    public void ARecordInSource_BuiltByAPrivateConstructor_CrossesWithWhatItWasBuiltWith()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            public sealed record Gauge
            {
                private readonly float _level;
                private Gauge(float level) => _level = level;
                public static Gauge At(float level) => new(level);
                public float Level => _level;
            }

            [Page("/meter")]
            public sealed class Meter : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private Gauge _gauge = Gauge.At(0);

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Meter.cs"));
        var results = compiler.CompileSource(source, "Meter.cs");
        Assert.True(results.All(r => r.Success), string.Join("\n", results.SelectMany(r => r.Errors).Select(e => e.Message)));
        var gauge = results.Single(r => r.ComponentName == "Gauge").TypeScript;
        Assert.Contains("static get $hydration() { return { level: $eq$hydrate$single }; }", gauge);
    }

    /// <summary>
    /// A generic record that holds itself with a longer argument has no end of types in it, and its spec ends all the
    /// same: the build described it until its stack was gone (#2771, found in review).
    /// </summary>
    [Fact]
    public void ARecordThatHoldsItselfWithALongerArgument_HasASpecThatEnds()
    {
        const string source = """
            using System.Collections.Generic;
            using eQuantic.UI.Primitives;

            public sealed record Tree<T>(T Value, Tree<List<T>>? Rest);

            [Page("/tree")]
            public sealed class Trees : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private Tree<long>? _tree;

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Trees.cs"));
        var results = compiler.CompileSource(source, "Trees.cs");
        Assert.True(results.All(r => r.Success), string.Join("\n", results.SelectMany(r => r.Errors).Select(e => e.Message)));
        var page = results.Single(r => r.ComponentName == "Trees").TypeScript;
        page.Should().Contain("_tree: { of: Tree, members: { value: $eq$hydrate$long, rest: { of: Tree, members: { value: [$eq$hydrate$long], rest: { of: Tree, members: { value: [[$eq$hydrate$long]],");
        page.Should().Contain("rest: Tree }", "below that it is described by its twin's own map");
    }

    /// <summary>
    /// An abstract record of the app's own source hands what it stores to its protected constructor, and the value
    /// crosses with it: the base's own constructor counts, since source is the same source in every build (#2073,
    /// found in review, where an abstract base was taken for one never built and held nothing as data).
    /// </summary>
    [Fact]
    public void AnAbstractRecordInSource_HandedWhatItStores_CrossesWithIt()
    {
        const string source = """
            using eQuantic.UI.Primitives;

            public abstract record Measure
            {
                private readonly float _value;
                protected Measure(float value) => _value = value;
                public float Value => _value;
            }

            public sealed record Length : Measure
            {
                public Length(float metres, string unit) : base(metres) => Unit = unit;
                public string Unit { get; }
            }

            [Page("/ruler")]
            public sealed class Ruler : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private Measure _measure = new Length(1, "m");

                public override VisualNode Build(ComponentContext context)
                    => new Text("x", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Ruler.cs"));
        var results = compiler.CompileSource(source, "Ruler.cs");
        Assert.True(results.All(r => r.Success), string.Join("\n", results.SelectMany(r => r.Errors).Select(e => e.Message)));
        var measure = results.Single(r => r.ComponentName == "Measure").TypeScript;
        Assert.Contains("static get $hydration() { return { value: $eq$hydrate$single }; }", measure);
    }

    /// <summary>
    /// A dictionary field hydrates into the runtime's dictionary class only where the lowering reads
    /// it as one: the five dictionaries of System.Collections.Generic. Another shape that implements
    /// IDictionary (a ReadOnlyDictionary here) is read by a plain index, which a Dictionary instance
    /// answers with undefined, so it arrives as the plain object JSON made of it (found in review,
    /// #443). A key whose type does not decide carries <c>byValue: 'own'</c>.
    /// </summary>
    [Fact]
    public void ADictionaryField_HydratesIntoTheClassTheLoweringReads()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Collections.ObjectModel;
            using eQuantic.UI.Primitives;

            [Page("/shapes")]
            public sealed class Shapes : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private IReadOnlyDictionary<string, int> _read = new Dictionary<string, int>();
                private ReadOnlyDictionary<string, int>? _wrapped;
                private Dictionary<object, int> _any = new();

                public override VisualNode Build(ComponentContext context)
                    => new Text("", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Shapes.cs"));
        var page = compiler.CompileSource(source, "Shapes.cs").Single(r => r.ComponentName == "Shapes");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        var map = page.TypeScript.Substring(page.TypeScript.IndexOf("$hydration"));
        Assert.Contains("_read: { dict: null }", map);
        Assert.Contains("_any: { dict: null, byValue: 'own' }", map);
        Assert.Contains("_wrapped: 'declared'", map);
    }

    [Fact]
    public void ACollectionField_HydratesIntoTheClassItsCodeReads()
    {
        // Each one crossed as the array the server writes, into code that asks a Set for `has` or a
        // Queue for `dequeue` (#516).
        const string source = """
            using System;
            using System.Collections.Generic;
            using eQuantic.UI.Primitives;

            [Page("/kept")]
            public sealed class Kept : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private HashSet<string> _roles = new();
                private HashSet<long> _ids = new();
                private IReadOnlySet<DateTime> _days = new HashSet<DateTime>();
                private Stack<int> _stack = new();
                private Queue<decimal> _queue = new();
                private LinkedList<string> _list = new();
                private SortedSet<int> _sorted = new();
                private SortedSet<string> _names = new();
                private SortedSet<decimal?> _prices = new();
                private SortedSet<Level> _levels = new();
                private SortedDictionary<string, int> _index = new();
                private SortedList<string, int> _ranks = new();

                public override VisualNode Build(ComponentContext context)
                    => new Text("", TypeRole.BodyM, context.Theme.TextPrimary);
            }

            public enum Level { Low, High }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Kept.cs"));
        var page = compiler.CompileSource(source, "Kept.cs").Single(r => r.ComponentName == "Kept");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        var map = page.TypeScript.Substring(page.TypeScript.IndexOf("$hydration"));
        Assert.Contains("_roles: { collection: $eq$hydrate$set, of: null }", map);
        Assert.Contains("_ids: { collection: $eq$hydrate$set, of: $eq$hydrate$long }", map);
        // A set finds its elements as its element type's default comparer does: a date by value (#531).
        Assert.Contains("_days: { collection: $eq$hydrate$set, of: $eq$hydrate$dateTime, byValue: true }", map);
        Assert.Contains("_stack: { collection: $eq$hydrate$stack, of: null }", map);
        Assert.Contains("_queue: { collection: $eq$hydrate$queue, of: $eq$hydrate$decimal }", map);
        Assert.Contains("_list: { collection: $eq$hydrate$linkedList, of: null }", map);
        // A sorted one says how its element type orders, which the browser cannot tell from a value: a
        // string in the culture, a decimal by its compareTo, an enum by the values of its members.
        Assert.Contains("_sorted: { collection: $eq$hydrate$sortedSet, of: null, order: 'value' }", map);
        Assert.Contains("_names: { collection: $eq$hydrate$sortedSet, of: null, order: 'text' }", map);
        Assert.Contains("_prices: { collection: $eq$hydrate$sortedSet, of: $eq$hydrate$decimal, order: 'comparable' }", map);
        Assert.Contains("_levels: { collection: $eq$hydrate$sortedSet, of: $eq$hydrate$enum, order: { 'low': 0, 'high': 1 } }", map);
        // And which of the two it is: a SortedList refuses a repeated key in its own words.
        Assert.Contains("_index: { dict: null, sorted: $eq$hydrate$sortedDictionary, order: 'text' }", map);
        Assert.Contains("_ranks: { dict: null, sorted: $eq$hydrate$sortedList, order: 'text' }", map);
    }

    /// <summary>
    /// A dictionary that crosses is told how its key is written, as one built in the browser is, so it refuses a key in the same
    /// words. The text is a call of one of the semantics, which the module then imports, and an integer or a string key says nothing.
    /// </summary>
    [Fact]
    public void ADictionarysSpec_SaysHowItsKeyIsWritten_AndImportsTheRuntimeItCalls()
    {
        const string source = """
            using System.Collections.Generic;
            using eQuantic.UI.Primitives;

            public enum Hue { Red = 1, DeepBlue = 2 }

            [Page("/hues")]
            public sealed class Hues : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private Dictionary<Hue, int> _hues;
                private Dictionary<(int, int), int> _cells;
                private SortedDictionary<int, Hue> _ranked;
                private Dictionary<int, Hue> _byId;

                public override VisualNode Build(ComponentContext context)
                    => new Text("", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Hues.cs"));
        var page = compiler.CompileSource(source, "Hues.cs").Single(r => r.ComponentName == "Hues");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        Assert.Matches(@"_hues: \{ dict: null, key: \$eq\$hydrate\$enum, parts: \[\(\$v: any\) => \$eq\$[^\n]*'DeepBlue'", page.TypeScript);
        Assert.Matches(@"_cells: \{[^\n]*parts: \[\(\$v: any\) => \$eq\$text\$tuple\(\$v, \['int32', 'int32'\]\)\]", page.TypeScript);
        Assert.Matches(@"_ranked: \{[^\n]*parts: \[null, \(\$v: any\) => \$eq\$", page.TypeScript);
        Assert.Contains("_byId: { dict: $eq$hydrate$enum, key: 'number' }", page.TypeScript);
        Assert.Matches(@"import \{[^}]*\$eq\$[^}]*\} from ""@equantic/runtime""", page.TypeScript);
    }

    [Fact]
    public void AGeneratedEquality_ImportsTheRuntimeItCalls()
    {
        // A tuple holding an array is found by a comparison eqc generates, a call of the semantics, written
        // into the hydration map and into a ContainsValue. Neither registered the import, and the
        // module that names none of them elsewhere failed to load.
        const string source = """
            using System;
            using System.Collections.Generic;
            using eQuantic.UI.Primitives;

            [Page("/seen")]
            public sealed class Seen : StatefulComponent, IServerPrefetch
            {
                [ServerOnly]
                public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    => System.Threading.Tasks.Task.CompletedTask;

                private HashSet<(int[] Cells, int Row)> _seen;

                public bool Holds(Dictionary<string, (int[] Cells, int Row)> rows, (int[] Cells, int Row) row)
                    => rows.ContainsValue(row);

                public override VisualNode Build(ComponentContext context)
                    => new Text("", TypeRole.BodyM, context.Theme.TextPrimary);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Seen.cs"));
        var page = compiler.CompileSource(source, "Seen.cs").Single(r => r.ComponentName == "Seen");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        Assert.Contains("byValue: $eq$collections$tupleEquality(false, false) }", page.TypeScript);
        Assert.Contains("rows.containsValue(row, $eq$collections$tupleEquality(false, false))", page.TypeScript);
        Assert.Matches(@"import \{[^}]*\$eq\$[^}]*\} from ""@equantic/runtime""", page.TypeScript);
    }

    private static string Compile(string source = Page)
    {
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Wallet.cs"));
        var results = compiler.CompileSource(source, "Wallet.cs");
        var page = results.Single(r => r.ComponentName == "Wallet");
        Assert.True(page.Success, string.Join("\n", page.Errors.Select(e => e.Message)));
        return page.TypeScript;
    }
}

/// <summary>
/// The STRUCTURAL half of the boundary: a domain record from a REFERENCED assembly — the ordinary
/// shape of a page library — has no twin to name, so its spec names the members instead. Found by
/// the web site: an array of foreign records carried its longs as the strings EqJson wrote, and the
/// first division met "Cannot mix BigInt and other types", in the browser only.
/// </summary>
public class ForeignRecordHydrationTests
{
    private const string Domain = """
        namespace Acme.Domain;

        public enum PackageCategory { Data, Web }

        public sealed record PackageSummary(
            string Id, string Version, long Downloads, PackageCategory Category)
        {
            public bool IsPrerelease => Version.Contains('-');
        }

        public sealed record Movers(PackageSummary Rising, PackageSummary Falling);
        """;

    private const string Page = """
        using System.Threading.Tasks;
        using Acme.Domain;
        using eQuantic.UI.Primitives;

        [Page("/home")]
        public sealed class HomePage : StatelessComponent, IServerPrefetch
        {
            private long _downloads = 790_000;
            private PackageSummary[] _top = [];
            private PackageSummary[] _alsoTop = [];
            private Movers? _movers;

            [ServerOnly]
            public Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken ct)
                => Task.CompletedTask;

            public override VisualNode Build(ComponentContext context)
                => new Text($"{_downloads}", TypeRole.BodyM);
        }
        """;

    [Fact]
    public void AForeignRecordsMembersKeepTheBoundaryTyped()
    {
        // The domain assembly is REAL metadata, not source — compiled here and referenced by path,
        // exactly as a page library's consumer builds. The references are NAMED, the framework and
        // the vocabulary: the assemblies the test process happens to have loaded depend on the tests
        // that ran before this one, and alone it had not loaded the vocabulary, so IServerPrefetch did
        // not bind and the page had no hydration spec at all.
        var named = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Append(typeof(eQuantic.UI.Primitives.IServerPrefetch).Assembly.Location)
            .Distinct()
            .ToList();
        var processRefs = named
            .Select(path => TestReferences.Of(path))
            .Cast<Microsoft.CodeAnalysis.MetadataReference>()
            .ToList();
        var domainPath = Path.Combine(Path.GetTempPath(), $"acme-domain-{Guid.NewGuid():N}.dll");
        var pagePath = Path.Combine(Path.GetTempPath(), $"acme-page-{Guid.NewGuid():N}");
        try
        {
            var domain = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
                    "Acme.Domain",
                    [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(Domain)],
                    processRefs,
                    new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(
                        Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary));
            using (var output = File.Create(domainPath))
                domain.Emit(output).Success.Should().BeTrue(
                    string.Join("; ", domain.GetDiagnostics()
                        .Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)));

            Directory.CreateDirectory(pagePath);
            File.WriteAllText(Path.Combine(pagePath, "HomePage.cs"), Page);

            var refs = named.Append(domainPath).ToList();
            var compilation = eQuantic.UI.Compiler.Services.ProjectCompilationHelper
                .CreateCompilationFromSources(
                    [Path.Combine(pagePath, "HomePage.cs")], refs, "Acme.Site");

            var compiler = new ComponentCompiler();
            compiler.SetProjectCompilation(GeneratedProject.Generated(compilation));
            var twin = compiler.CompileDirectory(pagePath)
                .Single(r => r.ComponentName == "HomePage").TypeScript;

            // The scalar keeps its tag, and the foreign array gets the STRUCTURAL spec — member
            // names camelCased exactly as EqJson writes them, the computed property absent (it is
            // not a payload slot), no import of a module that exists nowhere. An enum's member is
            // revived from the digits of a value no member names (#1238).
            twin.Should().Contain("_downloads: $eq$hydrate$long");
            twin.Should().Contain("_top: [{ members: { downloads: $eq$hydrate$long, category: $eq$hydrate$enum } }]");
            twin.Should().NotContain("from \"./PackageSummary\"");

            // A second FIELD of the same foreign type gets its own walk (the public overload
            // starts a fresh visiting set per field), so it was never at risk — pinned anyway.
            twin.Should().Contain("_alsoTop: [{ members: { downloads: $eq$hydrate$long, category: $eq$hydrate$enum } }]");

            // The shape that WAS at risk: two members of the same foreign type inside ONE spec
            // share the walk's visiting set. The guard is a recursion STACK, not a memo — left
            // marked after the first member, the second silently got no spec at all.
            twin.Should().Contain(
                "_movers: { members: { rising: { members: { downloads: $eq$hydrate$long, category: $eq$hydrate$enum } }, falling: { members: { downloads: $eq$hydrate$long, category: $eq$hydrate$enum } } } }");
        }
        finally
        {
            if (Directory.Exists(pagePath)) Directory.Delete(pagePath, recursive: true);
            if (File.Exists(domainPath)) File.Delete(domainPath);
        }
    }
}
