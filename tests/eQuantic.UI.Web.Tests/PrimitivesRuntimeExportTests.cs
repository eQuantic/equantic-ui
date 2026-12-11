using System.Reflection;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every vocabulary type an app can NAME — Primitives, and the two engines beside it — has a runtime
/// export of the same name.
/// <para>
/// eqc routes the whole <c>eQuantic.UI.Primitives</c> namespace (and <c>eQuantic.UI.Code</c> and
/// <c>eQuantic.UI.Sheet</c>) to
/// <c>@equantic/runtime</c> implicitly — that is what makes the shared vocabulary work without an attribute on every type.
/// The cost is that adding a public class there silently promises an export that may not exist, and
/// the failure lands as far from the cause as it gets: the page dies at hydration on
/// <c>does not provide an export named 'X'</c> while SSR keeps answering 200 with correct markup,
/// so everything looks right until the screen is blank.
/// </para>
/// <para>
/// The existing parity spec compares the runtime's two doors to each other. Nothing compared C# to
/// TypeScript, which is the direction the promise runs in — <c>RouteValues</c> shipped without its
/// twin and took a page down.
/// </para>
/// </summary>
public class PrimitivesRuntimeExportTests
{
    /// <summary>
    /// Types eqc never emits by NAME, so no export is owed.
    /// <list type="bullet">
    /// <item>ENUMS — they cross as string literals (<c>MainAlign.Start</c> → <c>'start'</c>).</item>
    /// <item>INTERFACES — a capability is resolved by name through the service container, and a
    /// type annotation is erased.</item>
    /// <item>ATTRIBUTES — build-time only; nothing survives into the emitted module.</item>
    /// <item><c>[ServerOnly]</c> TYPES — the host keeps them and the compiler now REFUSES a client
    /// reference (EQ2010), so the attribute is the rule and there is nothing left to list. This
    /// used to be a name in the exception list below, maintained by hand, in two files whose
    /// contents had already drifted apart.</item>
    /// </list>
    /// </summary>
    private static bool NeedsExport(Type type) =>
        type is { IsPublic: true, IsEnum: false, IsInterface: false }
        && !typeof(Attribute).IsAssignableFrom(type)
        && !type.IsDefined(typeof(ServerOnlyAttribute), inherit: false)
        && !type.IsGenericTypeDefinition;

    /// <summary>
    /// The types that legitimately have no twin, each for a stated reason — kept as names so a
    /// fourth cannot slip in unnoticed.
    /// </summary>
    private static readonly HashSet<string> NoTwinRequired = [];

    /// <summary>The names inside a serialized list, so a failure says WHICH type appeared rather
    /// than that two JSON documents differ.</summary>
    private static IEnumerable<string> Names(string json) =>
        System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? [];

    private static string Describe(string verb, IReadOnlyCollection<string> names) =>
        names.Count == 0 ? "" : $"{verb} {string.Join(", ", names)}";

    private static string FixturePath()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Runtime")))
            here = here.Parent;

        here.Should().NotBeNull("the test has to find the repository root to write the fixture");
        return Path.Combine(here!.FullName, "src", "eQuantic.UI.Runtime", "src", "shared",
            "primitives-types.fixture.json");
    }

    /// <summary>
    /// Writes the list the TS side checks against real exports.
    /// <para>
    /// The comparison cannot happen here: <c>runtime-exports.ts</c> ends in
    /// <c>export * from './components'</c>, so reading the file text answers about the file rather
    /// than about the module — a wildcard is invisible to any regex and would make this pass by
    /// looking in the wrong place. What a module actually exports is a question only the module can
    /// answer, so the assertion lives in vitest and this writes it the question. Same cross-pin the
    /// atomizer fixture uses.
    /// </para>
    /// </summary>
    [Fact]
    public void ThePrimitivesTypeList_IsPinnedForTheRuntimeToCheck()
    {
        // The two engines left this namespace for assemblies of their own, and the mask engine has one
        // too, routed to the runtime exactly the same way (the compiler's VocabularyNamespaces), so the
        // promise — and the question — covers all four.
        var assemblies = new[]
        {
            typeof(VisualNode).Assembly, typeof(eQuantic.UI.Code.CodeEditorController).Assembly,
            typeof(eQuantic.UI.Sheet.SheetController).Assembly, typeof(eQuantic.UI.Masking.MaskFormatter).Assembly,
        };
        // A static class that holds no state crosses as functions (#2196), and the runtime exports each of them
        // under the name `Class$member`: it owes no export of the class's own name. Asked of the symbol, by the
        // rule eqc writes its modules by.
        var compilation = CSharpCompilation.Create("Exports", [],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var names = assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(t => RuntimeProvidedTypeScanner.IsVocabularyNamespace(t.Namespace ?? ""))
            .Where(NeedsExport)
            .Where(t => !compilation.GetTypeByMetadataName(t.FullName!).CrossesAsFunctions())
            .Select(t => t.Name)
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var json = FixtureJson.Write(names).TrimEnd('\n');

        var path = FixturePath();
        var current = File.Exists(path) ? File.ReadAllText(path) : null;
        if (current?.TrimEnd() == json.TrimEnd()) return;

        // REGENERATE ONLY WHEN ASKED, like every other pin in this repository
        // (EQ_UPDATE_TRANSPILED, EQ_UPDATE_ENUMS_TS, EQ_UPDATE_IR_BASELINE,
        // EQ_UPDATE_DIAGNOSTICS_BASELINE). This one used to rewrite the file and pass, reasoning
        // that the list is DERIVED so a stale copy is the only way it can be wrong. True, and it
        // misses what the fixture is FOR: it is the QUESTION vitest asks, so rewriting it silently
        // means the new question is never asked until somebody notices a dirty working tree and
        // commits it. Nothing made them.
        //
        // Found for real: DeepLinkRelay and FileFilter arrived in 0.2.0-preview.47, this test
        // rewrote the fixture, went green, and left main naming neither — so the runtime side went
        // on answering the previous release's question, and two types owed an export nobody asked
        // them for.
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_PRIMITIVES_FIXTURE") == "1")
        {
            // LF, not the host's: this file is COMMITTED and compared byte for byte, so a
            // Windows regeneration would rewrite every line ending and fail the pin
            // on the next host that read it.
            File.WriteAllText(path, json + "\n");
            return;
        }

        current.Should().NotBeNull(
            "the fixture does not exist — write it with EQ_UPDATE_PRIMITIVES_FIXTURE=1 and commit it");

        var added = Names(json).Except(Names(current!)).ToList();
        var removed = Names(current!).Except(Names(json)).ToList();
        var summary = string.Join("; ", new[] { Describe("added", added), Describe("removed", removed) }
            .Where(part => part.Length > 0));

        // Same NAMES, different bytes: indentation or ordering, not a type. Worth its own sentence
        // rather than an empty pair of brackets — the answer is "regenerate", with nothing to
        // decide about exports, and reading "changed ()" would send someone looking for a type
        // that is not there.
        var reason = summary.Length > 0
            ? $"the Primitives type list changed ({summary}) — every public type there silently "
              + "promises a runtime export of the same name. Give each new one an export, or a "
              + "REASON in NO_TWIN_OWED (primitives-exports.spec.ts), then regenerate with "
              + "EQ_UPDATE_PRIMITIVES_FIXTURE=1 and commit the fixture WITH the change that caused it"
            : "the fixture names exactly the same types and the FILE still differs — formatting or "
              + "ordering drift rather than a type. Nothing to decide about exports: regenerate "
              + "with EQ_UPDATE_PRIMITIVES_FIXTURE=1 and commit it";

        json.TrimEnd().Should().Be(current!.TrimEnd(), reason);
    }
}
