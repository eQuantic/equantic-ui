using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A module must RESOLVE: every capitalised name its body mentions is one the module declares or
/// imports. Nothing else in the suite asserts this — the emission tests compare TEXT, so a name
/// emitted without its import reads perfectly and dies at load with "X is not defined", taking the
/// whole page with it. The typed boundary is exactly where that happened: a hydration spec names a
/// record (<c>{ _todos: [Todo] }</c>), and a record reaches a page only as a field's declared type
/// or an action's return type — neither of which used to produce a runtime reference, so the type
/// scan that feeds the import router had never needed to collect them.
/// </summary>
public class ModuleResolutionTests
{
    private const string Page = """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        public sealed record Money(decimal Amount);
        public readonly record struct Point(long X, long Y);

        [Page("/wallet")]
        public sealed class Wallet : StatefulComponent, IServerPrefetch
        {
            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                => Task.CompletedTask;

            private List<Money> _monies = new();
            private Money? _maybe;
            private Point _point;
            private Dictionary<string, Money> _byName = new();
            private (decimal Amount, long Id) _tuple;
            private KeyValuePair<string, long> _pair;
            private List<KeyValuePair<string, string>> _words = new();
            private (int, int, int, int, int, int, int, long) _eight;

            [ServerAction]
            public async Task<List<Money>> Load() { await Task.Delay(1); return new(); }
            [ServerAction]
            public async Task<(decimal, long)> Pair() { await Task.Delay(1); return default; }

            public override VisualNode Build(ComponentContext context)
                => new Text("", TypeRole.BodyM, context.Theme.TextPrimary);
        }
        """;

    /// <summary>The page's module as an app's build writes it. The page prefetches, so the manifest
    /// the generator writes lists its fields and the twin's hydration map names their records.</summary>
    private static string Module()
    {
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(Page, "Wallet.cs"));
        var module = compiler.CompileSource(Page, "Wallet.cs").Single(r => r.ComponentName == "Wallet").TypeScript;
        // The map is what names the records here, so a module without one would pass vacuously.
        module.Should().Contain("static get $hydration()");
        return module;
    }

    [Fact]
    public void EveryNameTheBodyMentionsIsImportedOrDeclared()
    {
        var module = Module();

        var available = new HashSet<string>(JsGlobals.Concat(TypeLevelNames));
        foreach (Match import in Regex.Matches(module, @"import\s*\{([^}]*)\}"))
            foreach (var name in import.Groups[1].Value.Split(','))
                available.Add(name.Trim().Split(' ').Last());
        foreach (Match declared in Regex.Matches(module, @"\b(?:class|function|const|let|var)\s+([A-Z][A-Za-z0-9_]*)"))
            available.Add(declared.Groups[1].Value);

        var body = string.Join('\n', module.Split('\n').Where(line => !line.TrimStart().StartsWith("import")));
        // A capitalised name in a VALUE position: after `[`, `,`, `:`, `(` or `new`, never after a dot
        // (a member) and never inside a string.
        var mentioned = Regex.Matches(Regex.Replace(body, @"'[^']*'|""[^""]*""|`[^`]*`", "''"),
                @"(?<![.\w$])(?<!\bimport\s)([A-Z][A-Za-z0-9_]*)\b(?!\s*:)")
            .Select(m => m.Groups[1].Value)
            .ToHashSet();

        mentioned.Except(available).Should().BeEmpty(
            "every capitalised name the emitted module mentions must be declared or imported, or it "
            + "throws \"is not defined\" at load and the page never renders");
    }

    /// <summary>The hydration spec of a TUPLE is positional — it crosses as an array, and has no
    /// twin to name. Naming its symbol (<c>ValueTuple</c>) emitted a reference to a class that
    /// exists in no module at all.</summary>
    [Fact]
    public void ATupleHydratesPositionally()
    {
        var module = Module();
        module.Should().Contain("_tuple: { tuple: [$eq$hydrate$decimal, $eq$hydrate$long] }");
        module.Should().Contain("'Wallet/Pair', []), { tuple: [$eq$hydrate$decimal, $eq$hydrate$long] })");
        module.Should().Contain("_eight: { tuple: [null, null, null, null, null, null, null, $eq$hydrate$long] }");
        module.Should().NotContain("ValueTuple");
    }

    /// <summary>A pair crosses as the array of its key and its value, and is made the runtime's own, which answers to
    /// both names: it says so even where neither half has anything to coerce (#3110).</summary>
    [Fact]
    public void APairIsMadeTheRuntimesOwn()
    {
        var module = Module();
        module.Should().Contain("_pair: { pair: [null, $eq$hydrate$long] }");
        module.Should().Contain("_words: [{ pair: [null, null] }]");
        module.Should().NotContain("KeyValuePair");
    }

    /// <summary>TypeScript's own type-level names. They appear only in annotations
    /// (<c>_byName: Record&lt;string, any&gt;</c>) and are erased before anything runs, so they need
    /// no import and cannot be "not defined".</summary>
    private static readonly string[] TypeLevelNames =
    [
        "Record", "Partial", "Readonly", "Required", "Pick", "Omit", "ReturnType", "Awaited",
    ];

    /// <summary>Names JavaScript itself provides, which no module imports.</summary>
    private static readonly string[] JsGlobals =
    [
        "Array", "Object", "String", "Number", "Boolean", "Math", "JSON", "Map", "Set", "Date",
        "Promise", "Error", "RegExp", "Symbol", "BigInt", "Infinity", "NaN", "Intl",
    ];
}
