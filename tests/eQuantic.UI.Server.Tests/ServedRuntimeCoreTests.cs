using System.Text.Json;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The core is what the boot reaches (#2196), and these cases hold it: every transpiled twin in the core is imported by a
/// hand-written module of the core, the core exports none of the library but what a base class reads, and no module is
/// carried by two outputs. They read the metafile the Server's <c>BundleRuntime</c> keeps beside the set, so what the core
/// holds is what the bundler wrote and no test names a type.
/// </summary>
public class ServedRuntimeCoreTests
{
    private static readonly string Library = Path.Combine(Repository.Root(), "src", "eQuantic.UI.Runtime", "src", "shared", "components", "modules.generated.json");

    private static RuntimeMetafile Served() =>
        RuntimeMetafile.Parse(File.ReadAllText(Path.Combine(Repository.Root(), "src", "eQuantic.UI.Server", "wwwroot", "runtime", "runtime.meta.json")));

    /// <summary>The names of the library's twins that carry a value, and the ones a base class reads from the aggregator.</summary>
    private static (HashSet<string> Twins, string[] Aggregated) LibraryTwins()
    {
        using var library = JsonDocument.Parse(File.ReadAllText(Library));
        var interfaces = library.RootElement.GetProperty("typeOnly").EnumerateArray().Select(name => name.GetString()!).ToHashSet();
        var owned = library.RootElement.GetProperty("owners").EnumerateArray()
            .SelectMany(owner => owner.GetProperty("exports").EnumerateArray().Select(name => name.GetString()!)).ToHashSet();
        var twins = library.RootElement.GetProperty("entries").EnumerateObject().Select(entry => entry.Name)
            .Where(name => !owned.Contains(name)).ToHashSet(StringComparer.Ordinal);
        var aggregated = library.RootElement.GetProperty("aggregated").EnumerateArray().Select(name => name.GetString()!).ToArray();
        return (twins, aggregated);
    }

    [Fact]
    public void EveryTwinInTheCoreIsImportedByTheCore()
    {
        var (twins, _) = LibraryTwins();

        Served().TwinsTheCoreDoesNotImport(twins).Should().BeEmpty(
            "a twin is in the core because a hand-written module of the core imports it from its file, and never because a "
            + "barrel or an aggregator carries the whole library: every page would download what no page of its needs");
    }

    [Fact]
    public void TheCoreExportsNoTwinOfTheLibrary_ButTheOnesABaseClassReads()
    {
        var (twins, aggregated) = LibraryTwins();
        using var manifest = new ServedRuntime().Manifest();
        var core = manifest.RootElement.GetProperty("core").EnumerateArray().Select(name => name.GetString()!).ToHashSet();
        var valued = twins.Where(name => !LibraryInterfaces().Contains(name));

        valued.Where(core.Contains).Order(StringComparer.Ordinal).Should().Equal(aggregated.Order(StringComparer.Ordinal),
            "the core exports what a page needs of the vocabulary, and a twin is a module a page imports from the set's entry "
            + "the manifest names; the aggregator re-exports only the classes that extend the one that reads them");
    }

    /// <summary>A hand-written module of its own (<c>standalone-modules.ts</c>, #1131) is an entry a page imports where it
    /// reaches it: the core reaching it would make every page download it.</summary>
    [Fact]
    public void TheCoreReachesNoModuleThatIsAnEntryOfItsOwn()
    {
        using var library = JsonDocument.Parse(File.ReadAllText(Library));
        var standalone = library.RootElement.GetProperty("standalone").EnumerateArray()
            .Select(module => module.GetProperty("module").GetString()!).ToList();
        standalone.Should().Contain("utils/regex", "the regex translator is kept out of the core")
            .And.Contain("shared/devices/camera", "so is each thing a browser can do, which a page asks for (#2340)");

        var inputs = Served().CoreInputs();
        standalone.Where(module => inputs.Any(input => input.EndsWith("/" + module + ".ts", StringComparison.Ordinal)))
            .Should().BeEmpty("a page that never matches a pattern downloads no regex translator, and one that asks for no camera no camera");
    }

    /// <summary>
    /// The core holds nothing of what a browser can do (#2340): the boot registered all of it, so every page downloaded the
    /// camera, the passkeys and the server's stream of events. Asked of the folder, never of the list alone: a helper two
    /// capabilities share is no entry of its own, and one the core reached would bring what it serves back with it.
    /// </summary>
    [Fact]
    public void TheCoreHoldsNoCapability() =>
        Served().CoreInputs().Where(input => input.Contains("/shared/devices/", StringComparison.Ordinal))
            .Should().BeEmpty("a page downloads the capabilities it asks for");

    /// <summary>What the manifest says a browser answers is a module of the set a page can import, under the class's name.</summary>
    [Fact]
    public void EveryCapabilityIsAnEntryOfTheSet()
    {
        using var manifest = new ServedRuntime().Manifest();
        var entries = manifest.RootElement.GetProperty("entries");
        var capabilities = manifest.RootElement.GetProperty("capabilities").EnumerateObject().ToList();

        capabilities.Should().Contain(capability => capability.Name == "ICamera");
        foreach (var capability in capabilities)
        {
            var realization = capability.Value.GetProperty("class").GetString();
            entries.GetProperty(realization!).GetString().Should().Be(realization);
        }
    }

    /// <summary>
    /// A surface only some pages draw (a table's window, a canvas that fills, a builder's room) is finished against the
    /// document by a module that registers itself when it loads (#2341). The core imported each of them by name to run it,
    /// so a page with no table downloaded the table's whole viewport. Found by what a module does, never by a list: one
    /// that registers a surface and is in the core is in every page.
    /// </summary>
    [Fact]
    public void TheCoreHoldsNoSurface()
    {
        var source = Path.Combine(Repository.Root(), "src", "eQuantic.UI.Runtime", "src");
        var surfaces = Directory.GetFiles(source, "*.ts", SearchOption.AllDirectories)
            .Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal))
            .Where(file => File.ReadAllLines(file).Any(line => line.StartsWith("registerSurface('", StringComparison.Ordinal)))
            .Select(file => Path.GetRelativePath(source, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal).ToList();
        surfaces.Should().Contain("shared/table-viewports.ts").And.HaveCount(6, "each surface the page settles is registered by one module");

        var inputs = Served().CoreInputs();
        inputs.Should().Contain(input => input.EndsWith("/shared/surfaces.ts", StringComparison.Ordinal), "the core asks the ones a page loaded");
        surfaces.Where(module => inputs.Any(input => input.EndsWith("/src/" + module, StringComparison.Ordinal)))
            .Should().BeEmpty("a page that draws no such node downloads nothing of its surface");
    }

    /// <summary>
    /// A helper that takes any value names no type (#3044): it asks the value, which answers under a symbol of
    /// <c>utils/protocols.ts</c>. The formatter tested what it was handed against the decimal, the four dates and the
    /// duration, so a page that wrote an <c>int</c> could not be served without them.
    /// </summary>
    [Fact]
    public void AHelperThatTakesAnyValueReachesNoType()
    {
        string[] helpers = ["utils/format", "utils/collections", "utils/guards", "utils/hydrate-value", "utils/box", "utils/number-convert"];
        string[] types = ["utils/decimal", "utils/datetime", "utils/sorted"];
        var served = Served();

        helpers.SelectMany(helper => types.Select(type => served.Way(helper, type))).OfType<string>()
            .Should().BeEmpty("a value brings the module its type is in, and a helper that names one brings it to every page that calls the helper");
    }

    /// <summary>
    /// A text C# gives no format is written without the formatter, and a number is rounded without the rest of the mathematics
    /// (#3045): the formatter carries the pictures, the currencies and the exact digits of a double, and a page that writes a
    /// count has no use for them.
    /// </summary>
    [Fact]
    public void APlainTextReachesNoFormatter_AndARoundingNoOtherMathematics()
    {
        var served = Served();

        new[] { "utils/format", "utils/number-text", "utils/number-picture", "utils/exact-decimal", "utils/date-text" }
            .Select(formatter => served.Way("utils/plain-text", formatter)).OfType<string>()
            .Should().BeEmpty("a value's own text needs its digits and its culture's symbols");
        served.Way("utils/rounding", "utils/dotnet-math").Should().BeNull("what rounds a colour or a size brings only what rounds");
    }

    /// <summary>
    /// The core holds the semantics it runs on itself (<c>semantics/core.ts</c>), and a page's module brings the rest, by
    /// domain, where its C# uses them (#3046). One of another domain that a module of the core imports is downloaded by every
    /// page of every app, and those that still are, each with what brings it, are the ones below: the list only shrinks.
    /// </summary>
    [Fact]
    public void TheCoreHoldsNoSemanticOfAnotherDomain()
    {
        string[] still =
        [
            "utils/convert-encoding",   // reads the bytes a page's state holds (`shared/primitive-values`)
            "utils/datetime",           // the calendar of a culture (`shared/culture-calendar`), whose twins leave with #3047
            "utils/format-culture",     // the symbols a value's own text is written with (`utils/plain-text`)
            "utils/rectangular-array",  // reads one back from a page's state (`utils/hydrate`)
        ];
        var domains = Path.Combine(Repository.Root(), "src", "eQuantic.UI.Runtime", "src", "semantics");
        var modules = Directory.GetFiles(domains, "*.ts")
            .Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal) && Path.GetFileName(file) != "core.ts")
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"from '\.\./([^']+)';").Select(from => from.Groups[1].Value))
            .Distinct().ToList();
        modules.Should().Contain("utils/decimal").And.Contain("utils/datetime").And.Contain("utils/sorted");

        var inputs = Served().CoreInputs();
        modules.Where(module => inputs.Any(input => input.EndsWith($"/src/{module}.ts", StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal).Should().Equal(still, "a page downloads the semantics its own code uses");
    }

    /// <summary>
    /// Such an entry takes nothing out of the core's chunks either. The regex translator reads the culture and the
    /// exceptions, and its entry, reaching those alone, took them into a chunk of their own: one request and one
    /// preload link more on every page, for a module few pages import.
    /// </summary>
    [Fact]
    public void AModuleThatIsAnEntryOfItsOwn_SplitsNothingOffTheCore()
    {
        using var library = JsonDocument.Parse(File.ReadAllText(Library));
        var entries = library.RootElement.GetProperty("standalone").EnumerateArray()
            .Select(module => $"./{module.GetProperty("entry").GetString()}.js").ToHashSet(StringComparer.Ordinal);
        entries.Should().Contain("./regex.js");

        Served().CoreOutputsSplitBy(entries).Should().BeEmpty(
            "every page loads the core's chunks, so one that exists for an entry of its own is a request every page makes for it");
    }

    [Fact]
    public void NoModuleIsInTwoOutputs()
    {
        Served().InputsInTwoOutputs().Should().BeEmpty("a module that two outputs carry is two copies, and two of its state");
    }

    /// <summary>The cases above ask the metafile; this asks that they can FAIL, with a metafile written for the purpose.</summary>
    [Fact]
    public void TheGuards_FailOnABarrelAndOnATwinInTwoOutputs_AndPassOnATwinTheCoreImports()
    {
        var twins = new HashSet<string> { "Button", "BuildOwner", "Card" };
        var root = "../../../../../eQuantic.UI.Runtime/src";

        // The core imports BuildOwner from its file, and BuildOwner imports Card: both accounted for. Button is imported by
        // nothing but a barrel that the aggregator re-exports.
        string Metafile(bool barrel, bool twice) => $$"""
            { "inputs": {
                "runtime.ts": { "imports": [ { "path": "{{root}}/shared/runtime-exports.ts", "kind": "import-statement" } ] },
                "{{root}}/shared/runtime-exports.ts": { "imports": [
                    { "path": "{{root}}/shared/components/BuildOwner.ts", "kind": "import-statement" }
                    {{(barrel ? $$""", {"path": "{{root}}/shared/components/index.ts", "kind": "import-statement" }""" : "")}} ] },
                "{{root}}/shared/components/BuildOwner.ts": { "imports": [ { "path": "{{root}}/shared/components/Card.ts", "kind": "import-statement" } ] },
                "{{root}}/shared/components/Card.ts": { "imports": [] },
                "{{root}}/shared/components/index.ts": { "imports": [ { "path": "{{root}}/shared/components/Button.ts", "kind": "import-statement" } ] },
                "{{root}}/shared/components/Button.ts": { "imports": [] } },
              "outputs": {
                "./runtime.js": { "inputs": { "{{root}}/shared/components/Card.ts": { "bytesInOutput": 10 } }, "imports": [], "exports": [] },
                "./Card.js": { "inputs": { "{{root}}/shared/components/Card.ts": { "bytesInOutput": {{(twice ? 10 : 0)}} } }, "imports": [], "exports": [] } } }
            """;

        RuntimeMetafile.Parse(Metafile(barrel: false, twice: false)).TwinsTheCoreDoesNotImport(twins).Should().BeEmpty();
        RuntimeMetafile.Parse(Metafile(barrel: false, twice: false)).InputsInTwoOutputs().Should().BeEmpty();

        var withBarrel = RuntimeMetafile.Parse(Metafile(barrel: true, twice: false)).TwinsTheCoreDoesNotImport(twins);
        withBarrel.Should().Contain(problem => problem.StartsWith("Button is in the core", StringComparison.Ordinal) && problem.Contains("index"));
        withBarrel.Should().Contain(problem => problem.Contains("index sits among the twins"));

        RuntimeMetafile.Parse(Metafile(barrel: false, twice: true)).InputsInTwoOutputs()
            .Should().ContainSingle().Which.Should().Contain("Card.ts in ./runtime.js, ./Card.js");
    }

    [Fact]
    public void TheWayGuard_NamesTheModulesOnIt_AndRefusesAModuleTheSetLacks()
    {
        const string root = "../../../../../eQuantic.UI.Runtime/src";
        var metafile = RuntimeMetafile.Parse($$"""
            { "inputs": {
                "{{root}}/utils/format.ts": { "imports": [ { "path": "{{root}}/utils/culture.ts", "kind": "import-statement" },
                    { "path": "{{root}}/utils/box.ts", "kind": "import-statement" } ] },
                "{{root}}/utils/box.ts": { "imports": [ { "path": "{{root}}/utils/decimal.ts", "kind": "import-statement" },
                    { "path": "{{root}}/utils/format.ts", "kind": "import-statement" } ] },
                "{{root}}/utils/culture.ts": { "imports": [ { "path": "{{root}}/utils/decimal.ts", "kind": "dynamic-import" } ] },
                "{{root}}/utils/decimal.ts": { "imports": [] } },
              "outputs": {} }
            """);

        metafile.Way("utils/format", "utils/decimal").Should().Be("format > box > decimal");
        metafile.Way("utils/culture", "utils/decimal").Should().BeNull("a dynamic import is no part of what a page downloads first");
        metafile.Invoking(read => read.Way("utils/format", "utils/money")).Should()
            .Throw<InvalidOperationException>("a module that moved is not one that nothing reaches");
    }

    [Fact]
    public void TheSplitGuard_FailsOnAChunkOneEntryTookOut_AndPassesOnOneTwoOthersShare()
    {
        // The core reads culture, nodes and ids. Button reads the first two, and Regex reads one of the three, or two.
        static string Metafile(string regex) => $$"""
            { "inputs": {},
              "outputs": {
                "./runtime.js": { "inputs": {}, "exports": [], "imports": [ { "path": "./chunks/culture.js", "kind": "import-statement" },
                    { "path": "./chunks/nodes.js", "kind": "import-statement" }, { "path": "./chunks/ids.js", "kind": "import-statement" } ] },
                "./Button.js": { "inputs": {}, "exports": [], "imports": [ { "path": "./chunks/culture.js", "kind": "import-statement" },
                    { "path": "./chunks/nodes.js", "kind": "import-statement" } ] },
                "./regex.js": { "inputs": {}, "exports": [], "imports": [ {{regex}} ] },
                "./chunks/culture.js": { "inputs": {}, "exports": [], "imports": [] },
                "./chunks/nodes.js": { "inputs": {}, "exports": [], "imports": [] },
                "./chunks/ids.js": { "inputs": {}, "exports": [], "imports": [] } } }
            """;

        var split = RuntimeMetafile.Parse(Metafile("""{ "path": "./chunks/culture.js", "kind": "import-statement" }"""));
        split.CoreOutputsSplitBy(new HashSet<string> { "./regex.js" }).Should().Equal("./chunks/culture.js and ./chunks/nodes.js");
        split.CoreOutputsSplitBy(new HashSet<string>()).Should().BeEmpty("the entry counts as any other when it is not asked about");

        var both = RuntimeMetafile.Parse(Metafile("""{ "path": "./chunks/culture.js", "kind": "import-statement" }, { "path": "./chunks/nodes.js", "kind": "import-statement" }"""));
        both.CoreOutputsSplitBy(new HashSet<string> { "./regex.js" }).Should().BeEmpty("the entry reaches both, so it did not part them");

        // What the core alone read was in its own output, until the entry that reads it too took it out.
        var offTheCore = RuntimeMetafile.Parse(Metafile("""{ "path": "./chunks/ids.js", "kind": "import-statement" }"""));
        offTheCore.CoreOutputsSplitBy(new HashSet<string> { "./regex.js" }).Should().Equal("./chunks/ids.js and ./runtime.js");
    }

    private static HashSet<string> LibraryInterfaces()
    {
        using var library = JsonDocument.Parse(File.ReadAllText(Library));
        return library.RootElement.GetProperty("typeOnly").EnumerateArray().Select(name => name.GetString()!).ToHashSet(StringComparer.Ordinal);
    }
}
