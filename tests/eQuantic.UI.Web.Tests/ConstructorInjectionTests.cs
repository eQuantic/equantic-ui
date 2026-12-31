using eQuantic.UI.Compiler;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A page takes what it needs through its constructor — a photo library, a ledger, a configuration
/// — and natively ActivatorUtilities gives it. In the browser the constructor has to resolve it
/// itself, or "the same page on all four targets" stops being true exactly where an app stops being
/// a drawing and starts doing something.
/// <para>
/// The rule is asked of the MODEL, not guessed from a name: a constructor parameter whose type is
/// an INTERFACE is a dependency, unless the interface says it is a value (<c>[NotAService]</c>, #2070);
/// everything else is data the caller passes, a label, a variant, a callback.
/// </para>
/// </summary>
public class ConstructorInjectionTests
{
    private const string PageSource = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        public sealed class DependentPage : StatefulComponent
        {
            private readonly IPhotoLibrary _library;

            public DependentPage(IPhotoLibrary library, string title = "Pick")
            {
                _library = library;
            }

            public override VisualNode Build(ComponentContext context) =>
                new Button(title: "Choose");
        }
        """;

    private static string Transpile(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: "DependentPage.cs");
        var usings = SdkImplicitUsings.Tree();

        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));

        var compilation = CSharpCompilation.Create("Injection", [tree, usings], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var page = compiler.CompileSource(source, "DependentPage.cs").Single();
        page.Errors.Should().BeEmpty();
        return page.TypeScript;
    }

    /// <summary>
    /// The same, for a fixture that declares SEVERAL types — eqc answers with one module per type,
    /// and a test about a call site wants the module the call site is in without having to know
    /// which one that is.
    /// </summary>
    private static string TranspileAll(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: "DependentPage.cs");
        var usings = SdkImplicitUsings.Tree();

        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));

        var compilation = CSharpCompilation.Create("Injection", [tree, usings], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var modules = compiler.CompileSource(source, "DependentPage.cs").ToList();
        modules.SelectMany(module => module.Errors).Should().BeEmpty();
        return string.Join("\n", modules.Select(result => result.TypeScript));
    }

    /// <summary>
    /// A screen composes a component by the factory the SDK writes for it, and the factory hands the capability over by
    /// <c>CapabilityScope.Require</c> or <c>Resolve</c>, which the twin's own constructor asks for itself where it is handed
    /// <c>undefined</c>. Nothing of the call crosses, so nothing of it is asked for a translation: a screen that composed such
    /// a component was refused in a file the app never wrote (the second review of #2890).
    /// </summary>
    [Theory]
    [InlineData("IClock clock")]
    [InlineData("IClock? clock")]
    public void AComponentComposedByItsFactory_BuildsWithNoneOfTheScope(string capability)
    {
        var source = $$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Ticker({{capability}}, string text) : StatelessComponent
            {
                public bool Has => clock is not null;
                public override VisualNode Build(ComponentContext context) => new Text(text, TypeRole.BodyM);
            }

            public sealed class Screen : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => AppUI.Ticker("r");
            }
            """;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));
        var written = CSharpCompilation.Create("App", [CSharpSyntaxTree.ParseText(source, path: "Screen.cs"), SdkImplicitUsings.Tree()],
            references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        CSharpGeneratorDriver.Create(new Generators.AppFactorySurfaceGenerator())
            .RunGeneratorsAndUpdateCompilation(written, out var compilation, out _);
        var factories = compilation.SyntaxTrees.Single(tree => tree.FilePath.EndsWith("AppUI.g.cs", StringComparison.Ordinal));

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var modules = compiler.CompileSource(source, "Screen.cs")
            .Concat(compiler.CompileSource(factories.ToString(), factories.FilePath)).ToList();

        factories.ToString().Should().Contain("CapabilityScope.", "the factory asks the scope, on the server");
        modules.SelectMany(module => module.Errors).Select(error => error.Message).Should().BeEmpty();
        string.Join("\n", modules.Select(module => module.TypeScript)).Should().NotContain("CapabilityScope")
            .And.Contain("$eq$services$resolve('IClock')").And.MatchRegex(@"new Ticker\(undefined, text\b");
    }

    /// <summary>What arms the scope is the host's, and a page that names it is told so.</summary>
    [Theory]
    [InlineData("CapabilityScope.Require<IClock>(\"Page\").ToString()", "Require")]
    [InlineData("CapabilityScope.With<IClock>(null!).ToString()", "With")]
    [InlineData("CapabilityScope.Current?.ToString()", "Current")]
    public void WhatArmsTheScope_IsRefusedInAPage(string expression, string member)
    {
        var tree = CSharpSyntaxTree.ParseText($$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Page : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text({{expression}} ?? "", TypeRole.BodyM);
            }
            """, path: "Page.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(CSharpCompilation.Create("App", [tree, SdkImplicitUsings.Tree()], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)));

        compiler.CompileSource(tree.ToString(), "Page.cs").SelectMany(module => module.Errors).Should().ContainSingle()
            .Which.Should().Match<CompilationError>(error => error.Code == "EQ2010" && error.Message.Contains($"CapabilityScope.{member}'"));
    }

    /// <summary>
    /// The capability a component asks for ITSELF, in the hook that has no context.
    ///
    /// <para>
    /// OnMount is where a subscription belongs — it runs once, on the instance that stays, and
    /// pairs with OnUnmount. It receives no ComponentContext, so until the component itself could
    /// resolve, the only way to reach a capability at depth was inside Build behind a run-once
    /// flag: the subscription lived in the method the framework calls repeatedly.
    /// </para>
    /// </summary>
    [Fact]
    public void AComponentResolvesItsOwnCapability_WhereThereIsNoContext()
    {
        var section = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class TickingSection : StatefulComponent
            {
                private IDisposable? _tick;
                private int _step;

                protected override void OnMount() =>
                    _tick = GetService<IClock>()?.Every(TimeSpan.FromSeconds(1),
                        () => SetState(() => _step++));

                protected override void OnUnmount() => _tick?.Dispose();

                public override VisualNode Build(ComponentContext context) =>
                    new Text($"step {_step}", TypeRole.BodyM);
            }
            """);

        // The same registry a constructor dependency comes from — there is one place a capability
        // lives on this target, and both ways of asking have to reach it.
        section.Should().Contain("$eq$services$resolve('IClock')");
        section.Should().NotContain("this.getService(",
            "the component's JS class has no such method — that call would throw where the C# ran");
        section.Should().Contain("onMount()");
    }

    /// <summary>
    /// The same capability, taken by a PRIMARY constructor, in a component that sits in the middle
    /// of a tree rather than at a route.
    ///
    /// <para>
    /// A page gets its dependencies because something constructs it and passes them. A section does
    /// not: it is composed as `PairLoop()` by whoever draws it, so if the transpiler treats the
    /// parameter as an argument the caller forgot, the field is undefined and the component is
    /// silently inert — a timer that never ticks, a diagram that never moves. A dependency nobody
    /// passes is the container's, whichever constructor form declares it.
    /// </para>
    /// </summary>
    [Fact]
    public void APrimaryConstructorDependency_IsResolved_AtAnyDepth()
    {
        var section = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class TickingSection(IClock clock) : StatefulComponent
            {
                private IDisposable? _tick;
                private int _step;

                protected override void OnMount() =>
                    _tick = clock.Every(TimeSpan.FromSeconds(1), () => SetState(() => _step++));

                protected override void OnUnmount() => _tick?.Dispose();

                public override VisualNode Build(ComponentContext context) =>
                    new Text($"step {_step}", TypeRole.BodyM);
            }
            """);

        section.Should().Contain("$eq$services$resolve('IClock')",
            "the container answers for it, exactly as ActivatorUtilities does natively");
        section.Should().NotContain("if (clock !== undefined)",
            "treating it as a forgotten argument is what makes the section inert in silence");
    }

    /// <summary>A service stands in the signature where C# declares it, and is the container's where nobody passes one, which
    /// is what <c>undefined</c> says: a C# caller hands an object or <c>null</c> (#2868, #3041).</summary>
    [Fact]
    public void ADependency_IsResolved_WhereNobodyPassesIt() =>
        Transpile(PageSource).Should().MatchRegex(
            @"constructor\((?:[^)]*, )?library\?: any\b[^)]*\) \{\s*if \(library === undefined\) \{\s*library = \$eq\$services\$resolve\('IPhotoLibrary'\);");

    /// <summary>
    /// The clock crosses like any other capability, and the SUBSCRIPTION crosses with it: a
    /// component that starts a timer in OnMount and disposes it in OnUnmount must arrive in the
    /// browser having done both, or every page navigation leaves a timer running against a
    /// component nobody can see.
    /// </summary>
    /// <summary>A page taking a clock, with <paramref name="constructor"/> as its constructor.</summary>
    private static string ClockPage(string constructor) => Transpile($$"""
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        public sealed class TickPage : StatefulComponent
        {
            private readonly IClock? _clock;
            private string _label = "";
            private int _n;

            {{constructor}}

            public override VisualNode Build(ComponentContext context) => new Text($"{_label} {_n}", TypeRole.BodyM);
        }
        """);

    /// <summary>The names the emitted constructor binds, as a parameter or with <c>const</c>, in order.</summary>
    private static List<string> ConstructorBindings(string module)
    {
        var start = module.IndexOf("constructor(", StringComparison.Ordinal);
        var end = module.IndexOf("build(", start, StringComparison.Ordinal);
        return System.Text.RegularExpressions.Regex
            .Matches(module[start..end], @"(?:\bconst |constructor\(|, )([A-Za-z_$][\w$]*)(?=\?: any| = )")
            .Select(match => match.Groups[1].Value)
            .ToList();
    }

    [Theory]
    // A dependency is bound under the name the constructor BODY reads it by. The binding was
    // camel-cased while the body read the parameter as written: `IClock Clock` bound `clock`
    // beside a body reading `Clock`, a ReferenceError at `new`...
    [InlineData("IClock Clock", "Clock", "Clock$ = $eq$services$resolve('IClock')", "this._clock = Clock$")]
    // ...and `@default` bound `default`, a reserved word, so the module did not parse.
    [InlineData("IClock @default", "@default", "default$ = $eq$services$resolve('IClock')", "this._clock = default$")]
    public void ADependency_IsBoundUnderTheNameTheBodyReads(string parameter, string read, string bound, string used)
    {
        var page = ClockPage($"public TickPage({parameter}) {{ _clock = {read}; }}");

        page.Should().Contain($"constructor({bound.Split(' ')[0]}?: any").And.Contain(bound).And.Contain(used);
    }

    [Fact]
    public void ALocalNamedProps_LeavesTheConfigObjectANameOfItsOwn()
    {
        // The constructor's body shares the block its parameters are declared in, so a local `props`
        // was `let props` beside the config parameter: "Identifier 'props' has already been declared",
        // and the initializer's `Object.assign` read the local (found in review, #399).
        var page = ClockPage("public TickPage(string label) { var props = label; _label = props; }");

        page.Should().Contain("constructor(label?: any, $props?: any)").And.Contain("let props = label")
            .And.Contain("Object.assign(this, $props)");
    }

    [Fact]
    public void AParameterNamedProps_LeavesTheConfigObjectANameOfItsOwn()
    {
        // The config object an initializer arrives in is `props`, and a parameter of that name made
        // `constructor(props?: any, props?: any)`, which a strict module refuses (Copilot's review of
        // #399). It moves to `$props` there, a name no C# parameter can take.
        var page = ClockPage("public TickPage(string props) { _label = props; }");

        page.Should().Contain("constructor(props?: any, $props?: any)")
            .And.Contain("Object.assign(this, $props)").And.Contain("this._label = props");
    }

    [Fact]
    public void ABuildParameter_IsBoundUnderTheNameTheBodyReads()
    {
        // `build` took `context` whatever C# called it, so a `Build(ComponentContext ctx)` read a
        // `ctx` nothing declared, a ReferenceError at the first render.
        var page = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class TickPage : StatelessComponent
            {
                public override VisualNode Build(ComponentContext ctx) =>
                    new Text(ctx == null ? "none" : "some", TypeRole.BodyM);
            }
            """);

        page.Should().Contain("build(ctx: BuildContext)").And.Contain("ctx == null");
    }

    [Fact]
    public void ABuildParameterThatOnlyNamesAMember_IsUnread()
    {
        // `this.ctx` is the field, not the parameter: counted by its name alone it kept `ctx`, an
        // unused parameter the module's noUnusedParameters check refuses (Copilot's review of #399).
        var page = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class TickPage : StatelessComponent
            {
                private readonly string ctx = "field";

                public override VisualNode Build(ComponentContext ctx) => new Text(this.ctx, TypeRole.BodyM);
            }
            """);

        page.Should().Contain("build(_ctx: BuildContext)");
    }

    [Fact]
    public void AServerActionParameter_IsRenamedInTheStubAndItsCall()
    {
        // The stub wrote `run(class)` and `[class]`, a module that did not parse (Copilot's review of
        // #399): the signature and the call it forwards take the same legal name.
        var page = Transpile("""
            using System.Threading.Tasks;
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class TickPage : StatefulComponent
            {
                [ServerAction]
                public Task<int> Run(int @class) => Task.FromResult(@class);

                public override VisualNode Build(ComponentContext context) => new Text("t", TypeRole.BodyM);
            }
            """);

        page.Should().Contain("run(class$").And.Contain("[class$]").And.NotContain("run(class:");
    }

    [Fact]
    public void APassedParameter_IsBoundUnderTheNameTheBodyReads()
    {
        // The signature camel-cased it too: `constructor(label…)` beside a body reading `Label`.
        var page = ClockPage("public TickPage(string Label) { _label = Label; }");

        page.Should().Contain("constructor(Label$?: any, props?: any)").And.Contain("this._label = Label$");
    }

    [Theory]
    // The shape Copilot's review of #399 named: a function the casing leaves alone, beside a
    // dependency whose binding was camel-cased onto its name, `clock` bound twice, a module that did
    // not parse. Bound as the body reads it, the dependency is `Clock$` and the two never meet.
    [InlineData("IClock Clock", "int clock() => 3;", "_n = clock();", "const clock = () =>", "this._n = clock()")]
    // The usual shape: the function's cased name is the dependency's own, so the function yields, to the first
    // name with a number: a `$` alone is a class's in lower case (#2919).
    [InlineData("IClock clock", "int Clock() => 3;", "_n = Clock();", "const clock$2 = () =>", "this._n = clock$2()")]
    public void ALocalFunction_BesideADependency_TakesANameOfItsOwn(
        string parameter, string function, string call, string declared, string called)
    {
        var page = ClockPage($"public TickPage({parameter}) {{ {function} _clock = {parameter.Split(' ')[1]}; {call} }}");

        page.Should().Contain(declared).And.Contain(called);
        // The dependency, the config and the function, and never one name for two. The count keeps the
        // check from passing on a constructor it failed to read.
        ConstructorBindings(page).Should().HaveCount(3)
            .And.OnlyHaveUniqueItems("a name declared twice in one scope does not parse");
    }

    [Fact]
    public void AClockSubscription_CrossesWithItsDisposal()
    {
        var ticking = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class TickingPage : StatefulComponent
            {
                private readonly IClock _clock;
                private IDisposable? _tick;
                private int _step;

                public TickingPage(IClock clock)
                {
                    _clock = clock;
                }

                protected override void OnMount() =>
                    _tick = _clock.Every(TimeSpan.FromMilliseconds(1700),
                        () => SetState(() => _step = (_step + 1) % 4));

                protected override void OnUnmount() => _tick?.Dispose();

                public override VisualNode Build(ComponentContext context) =>
                    new Text($"step {_step}", TypeRole.BodyM);
            }
            """);

        ticking.Should().Contain("$eq$services$resolve('IClock')");
        ticking.Should().Contain("onMount()");
        ticking.Should().Contain(".every(");
        ticking.Should().Contain("onUnmount()");
        ticking.Should().Contain(".dispose()");
        // The interval is the runtime's TimeSpan, which is what the web realization reads the
        // milliseconds off. A bare number here would mean the two sides disagree about the unit.
        // `FromMilliseconds(1700)` binds .NET 9's long overload, and the bound tree records the
        // int→long conversion the syntax never shows; a transpiled long is a BigInt (ValueFlow).
        ticking.Should().Contain("timeSpan.fromMilliseconds(1700n)");
    }

    [Fact]
    public void TheResolvedModule_ImportsTheRuntimeNamespaceItUses()
    {
        // A module imports every one of the semantics it calls. This one emitted the resolve
        // line and no import: every page taking a dependency died on a ReferenceError the
        // moment it was constructed — the whole feature, dead in a browser, green in the suite.
        Transpile(PageSource).Should().Contain("$eq$services$resolve").And.MatchRegex(@"import \{[^}]*\$eq\$services\$resolve[^}]*\} from ""@equantic/runtime""");
    }

    [Fact]
    public void DataParameters_StayExactlyWhereTheyWere()
    {
        Transpile(PageSource).Should().Contain("title: any = 'Pick'");
    }

    [Fact]
    public void ItResolves_BEFORE_TheConstructorBodyThatUsesIt()
    {
        var page = Transpile(PageSource);

        var resolved = page.IndexOf("$eq$services$resolve", StringComparison.Ordinal);
        var used = page.IndexOf("this._library = library", StringComparison.Ordinal);

        resolved.Should().BeGreaterThan(-1);
        used.Should().BeGreaterThan(resolved, "the body can only use what is already resolved");
    }

    [Fact]
    public void AComponentTakingOnlyData_IsUntouched()
    {
        // The rule must not reach a component: it takes what it draws, and every one of those is
        // passed by whoever writes the tree.
        var component = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Plain : StatelessComponent
            {
                public Plain(string label, Variant variant = Variant.Primary) { }

                public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
            }
            """);

        component.Should().Contain("label?: any").And.Contain("variant: any = 'primary'");
        component.Should().NotContain("$eq$services$resolve");
    }

    [Fact]
    public void ACollectionInterface_IsDATA_NotADependency()
    {
        // The first version of this rule took `IReadOnlyList<T>` for a service, and an Accordion
        // resolving its own rows from a container is nonsense. The committed transpilation caught
        // it within the hour; this keeps it caught.
        var component = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Listing : StatelessComponent
            {
                public Listing(IReadOnlyList<string> rows, IEnumerable<int> counts) { }

                public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
            }
            """);

        component.Should().NotContain("$eq$services$resolve");
        component.Should().Contain("rows?: any").And.Contain("counts?: any");
    }

    /// <summary>The runtime's own namespace is <c>System</c> and what is under it, never every name that begins with those
    /// letters: an app's <c>SystemsBio</c> declares services like any other.</summary>
    [Fact]
    public void AnInterfaceOfANamespaceThatOnlyBeginsLikeSystem_IsAService() =>
        TranspileAll("""
            using eQuantic.UI.Primitives;

            namespace SystemsBio
            {
                public interface IPipette { string Draw(); }
            }

            namespace eQuantic.UI.Web.Tests.Fixtures
            {
                public sealed class Bench(SystemsBio.IPipette pipette, string label) : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text(label + pipette.Draw(), TypeRole.BodyM);
                }
            }
            """).Should().Contain("constructor(pipette?: any, label?: any, props?: any)").And.Contain("$eq$services$resolve('IPipette')");

    /// <summary>A field that takes a rule of the vocabulary's, a renderer of the app's own and a clock.</summary>
    private const string Ruled = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.UI.Web.Tests.Fixtures;

        [NotAService]
        public interface IMark { string Of(string text); }

        public interface IStars : IMark { }

        public sealed class Bold : IMark { public string Of(string text) => "*" + text; }

        public sealed class Ruled(string label, IClock? clock, ITextInputFormatter? rule, IMark mark, int size = 1) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Text(mark.Of(label) + size + (rule is null) + (clock is null), TypeRole.BodyM);
        }

        public sealed class Rated(IStars stars) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(stars.Of("a"), TypeRole.BodyM);
        }

        [Page("/marked")]
        public sealed class MarkedPage(IMark mark) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Ruled(mark.Of("a"), null, null, new Bold(), size: 2);
        }
        """;

    /// <summary>
    /// An interface that says it is a value is the caller's to pass (#2070): the twin's constructor asks no container for it,
    /// and the site that builds the component hands it over. Read as a service, a field's formatter was dropped in the
    /// browser, and nothing said so.
    /// </summary>
    [Fact]
    public void AnInterfaceTheAuthorPasses_IsData()
    {
        var modules = TranspileAll(Ruled);

        modules.Should().Contain("constructor(label?: any, clock?: any, rule?: any, mark?: any, size: any = 1, props?: any)")
            .And.Contain("$eq$services$resolve('IClock')", "a service beside it is still the container's")
            .And.NotContain("$eq$services$resolve('ITextInputFormatter')")
            .And.Contain("null, null, new Bold(), 2)");
    }

    /// <summary>The mark is the interface's own: one that extends a marked interface is a service until it says otherwise.</summary>
    [Fact]
    public void AnInterfaceThatExtendsOne_IsAService() =>
        TranspileAll(Ruled).Should().Contain("$eq$services$resolve('IStars')");

    /// <summary>A page takes the value its interface says it is, as a component does, and beside its constructor eqc writes
    /// how the container builds it.</summary>
    [Fact]
    public void APage_TakesTheValue_AndSaysHowTheContainerBuildsIt() =>
        TranspileAll(Ruled).Should().Contain("constructor(mark?: any, props?: any)")
            .And.MatchRegex(@"static \$fromServices\(\) \{\s*const mark = \$eq\$services\$resolve\('IMark'\);\s*"
                + @"if \(mark === undefined \|\| mark === null\) throw new Error\([^\n]*\);\s*return new this\(mark\);\s*\}");

    /// <summary>
    /// What a construction site hands stands where C# binds it, the service included: the twin's constructor
    /// takes one in its C# place, so nothing slides. It was dropped once, whatever it was, and `new Probe(clock, "a", 1)`
    /// had to lose the right argument or arrive as `("a" = clock, 1 = "a")`, which surfaced as `dp.toFixed is not a
    /// function`, three layers away.
    /// <para>
    /// Thousands of people will write this constructor thousands of ways, so the place is the PARAMETER's and never the
    /// argument's: whichever form the call site chose, the same value goes to the same place, and a service C# leaves to
    /// its default is the <c>null</c> C# hands.
    /// </para>
    /// </summary>
    [Theory]
    // Capability first, the rest positional.
    [InlineData("new Probe(null!, \"a\", 1)", "new Probe(null, 'a', 1)")]
    [InlineData("new Probe(new Wall(), \"a\", 1)", "new Probe(new Wall(), 'a', 1)")]
    // Capability in the MIDDLE — the case a positional drop by index got wrong.
    [InlineData("new Middle(\"a\", null!, 1)", "new Middle('a', null, 1)")]
    // Named, and reordered against the declaration.
    [InlineData("new Middle(after: 1, before: \"a\", clock: null!)", "new Middle('a', null, 1)")]
    // A trailing default the caller omitted stays omitted.
    [InlineData("new Middle(\"a\", null!)", "new Middle('a', null)")]
    // TWO capabilities, one at each end.
    [InlineData("new Pair(null!, \"a\", null!)", "new Pair(null, 'a', null)")]
    // One the caller left out is C#'s null, after the last argument too.
    [InlineData("new Late(\"a\")", "new Late('a', 1, null)")]
    [InlineData("new Late()", "new Late('x', 1, null)")]
    // One that may be nothing when it runs is C#'s null, never the undefined that asks the container.
    [InlineData("new Probe(Found, \"a\")", "new Probe(this.found ?? null, 'a')")]
    public void AConstructionSitePassesTheCapabilityInItsPlaceWhicheverWayItIsWritten(string written, string expected)
    {
        var section = TranspileAll($$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Probe(IClock clock, string label, int n = 0) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Button(title: label);
            }

            public sealed class Middle(string before, IClock clock, int after = 3) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Button(title: before);
            }

            public sealed class Pair(IClock clock, string label, INetworkStatus net) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Button(title: label);
            }

            public sealed class Late(string label = "x", int n = 1, IClock? clock = null) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Button(title: label);
            }

            public sealed class Wall : IClock
            {
                public IDisposable Every(TimeSpan interval, Action onTick) => null!;
            }

            public sealed class Host : StatelessComponent
            {
                private IClock Found { get; set; } = null!;
                public override VisualNode Build(ComponentContext context) => {{written}};
            }
            """);

        section.Should().Contain(expected);
    }

    /// <summary>
    /// The same places beside an object initializer, whose config rides the twin's trailing slot (#1827): the parameters
    /// the call leaves out are filled before it, each by its own default, or the config lands in the place of one.
    /// </summary>
    [Theory]
    [InlineData("new Quark(null!, mood: \"x\") { Size = 3 }", "new Quark(null, 'x', { size: 3 })")]
    [InlineData("new Quark(null!, \"y\") { Size = 4 }", "new Quark(null, 'y', { size: 4 })")]
    [InlineData("new Quark(null!) { Size = 5 }", "new Quark(null, 'calm', { size: 5 })")]
    [InlineData("new Middle(\"a\", null!) { Tone = \"warm\" }", "new Middle('a', null, 3, { tone: 'warm' })")]
    public void AConstructionWithADependency_PutsTheInitializerInTheTwinsTrailingSlot(string written, string expected)
    {
        var section = TranspileAll($$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Quark(IClock clock, string mood = "calm") : StatelessComponent
            {
                public int Size { get; init; }
                public override VisualNode Build(ComponentContext context) => new Button(title: mood + Size);
            }

            public sealed class Middle(string before, IClock clock, int after = 3) : StatelessComponent
            {
                public string Tone { get; init; } = "plain";
                public override VisualNode Build(ComponentContext context) => new Button(title: before + after + Tone);
            }

            public sealed class Host : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => {{written}};
            }
            """);

        section.Should().Contain(expected);
    }

    /// <summary>
    /// The STATIC resolver, written by hand. It is public API in Primitives — a component reaches
    /// for it where it has neither a context nor a constructor to take one through — and it names a
    /// class the browser has never heard of, so without a mapping the module fails to load whole.
    /// <para>
    /// Pinned on its own because the case that motivated it no longer exercises it: a generated
    /// factory writes `new Quark(CapabilityScope.Resolve&lt;IClock&gt;()!, …)` and that argument is
    /// the twin's own asking, passed as undefined. Nothing else would fail if the mapping were deleted.
    /// </para>
    /// </summary>
    [Fact]
    public void TheStaticResolver_CrossesToTheSameRegistry()
    {
        var page = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Ambient : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    CapabilityScope.Resolve<IClock>() is null
                        ? new Text("no clock", TypeRole.BodyM)
                        : new Text("ticking", TypeRole.BodyM);
            }
            """);

        page.Should().Contain("$eq$services$resolve('IClock')");
        page.Should().NotContain("CapabilityScope",
            "the browser has no such class, and a module naming it fails to load whole");
    }

    /// <summary>
    /// A capability the component said it CANNOT work without — `IClock`, not `IClock?`. On a target
    /// that has none, the answer has to be a sentence naming it, at the seam. Otherwise undefined
    /// travels into the component and fails at some member access that never mentions capabilities,
    /// and the person reading the stack is on the one target where the screen does not work.
    /// </summary>
    [Fact]
    public void ARequiredCapability_SaysWhichOneIsMissing()
    {
        var section = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Needy(IClock clock) : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
            }
            """);

        section.Should().Contain("$eq$services$resolve('IClock')");
        section.Should().Contain("throw new Error(");
        section.Should().Contain("Needy needs IClock");
    }

    /// <summary>
    /// And the component that declared it copes — `IClock?` — is left to cope. Reading a nullable
    /// parameter as a demand would turn a working app into a throwing one, on the target where the
    /// author already decided what absence means.
    /// </summary>
    [Fact]
    public void ANullableCapability_IsHandedOverAsItComes()
    {
        var section = Transpile("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Relaxed(IClock? clock) : StatefulComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
            }
            """);

        section.Should().Contain("$eq$services$resolve('IClock')");
        section.Should().NotContain("throw new Error(");
    }

    /// <summary>
    /// The guard the rule was written for: a System interface is NOT a dependency.
    /// `IReadOnlyList&lt;T&gt;` is how a component receives its items, and an Accordion resolving its
    /// rows from a container is nonsense — so that argument is the caller's alone, beside a clock that
    /// is the container's where the caller hands none.
    /// </summary>
    [Fact]
    public void ASystemInterfaceIsData_BesideAService()
    {
        var section = TranspileAll("""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Listing(IReadOnlyList<string> rows, IClock clock) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    new Button(title: rows.Count.ToString());
            }

            public sealed class Host : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    new Listing(new List<string>(), null!);
            }
            """);

        section.Should().Contain("new Listing([], null)").And.NotContain("resolve('IReadOnlyList");
    }

    /// <summary>
    /// The browser hands a layout the page alone, as <c>UseLayout</c>'s constructor takes it. Its twin has the widest one, so
    /// where that one takes a service it says where the page goes, and that the layout has none.
    /// </summary>
    [Theory]
    [InlineData("Frame(IClock? clock, VisualNode page)", "return new this(null, page);")]
    [InlineData("Frame(VisualNode page, IClock? clock)", "return new this(page, null);")]
    [InlineData("Frame(VisualNode page, string title)", null)]
    public void ALayout_SaysWhereThePageGoes_WhereItsTwinTakesAService(string widest, string? built)
    {
        var frame = Transpile($$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace eQuantic.UI.Web.Tests.Fixtures;

            public sealed class Frame : StatelessComponent
            {
                private readonly VisualNode _page;

                public Frame(VisualNode page) => _page = page;
                public {{widest}} => _page = page;

                public override VisualNode Build(ComponentContext context) => _page;
            }
            """);

        if (built is null) frame.Should().NotContain("$aroundPage");
        else frame.Should().Contain("static $aroundPage(page: any)").And.Contain(built);
    }

}
