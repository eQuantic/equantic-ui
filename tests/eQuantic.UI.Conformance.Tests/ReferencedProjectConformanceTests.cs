using System.Runtime.Loader;
using System.Text.Json;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type of a project the app references ANSWERS in the browser as it answers in .NET (#624). The
/// compiler's tests read the modules such a build writes. This runs them: the solution is built as the
/// SDK builds it, bundled by the build's own bundler, and bun calls the cases, a static class of the
/// app's that builds and reads the library's types. The same solution's assemblies, compiled as
/// MSBuild compiles them, are loaded and called in .NET, and the two must agree case by case.
/// <para>
/// What it adds to the modules being right one by one is that they are right TOGETHER: a module
/// that imports another, of another project, which the bundler has to find, and a record of a second
/// project inside a record of the first. Before the fix the build wrote none of the library's modules
/// and the first case threw a <c>ReferenceError</c>.
/// </para>
/// </summary>
public class ReferencedProjectConformanceTests
{
    /// <summary>The cases, in the app's ROOT, which makes the file an entry point of the bundle once a
    /// component reaches it: a static class no component names is server code (#1779), so a page shows
    /// one of them, and a function no component calls is no module (#2196), so the page calls each case.</summary>
    private const string Cases =
        """
        using Common;
        using Domain;
        using eQuantic.UI.Primitives;

        namespace App;

        public static class Cases
        {
            // A record of the library, built here: its own method, and equality by value.
            public static string RecordBuiltAndCompared()
            {
                var next = new Cursor(2).Next();
                return next.Position + "|" + (next == new Cursor(3)) + "|" + (next == new Cursor(2));
            }

            // A static member of the library, read by name.
            public static string StaticMemberRead() => string.Join(",", Palette.Names) + "|" + Palette.Names.Length;

            // A record of the SECOND project, which the app references only through the library.
            public static string RecordOfTheSecondProject()
            {
                var total = new Money(12.50m, "EUR").Plus(new Money(0.25m, "EUR"));
                return total.Amount + "|" + total.Currency + "|" + (total == new Money(12.75m, "EUR"));
            }

            // A record of the library that holds one of the second project, a long past 2^53, an
            // instant with its offset and a Guid: each read as what it is, and copied with `with`.
            public static string RecordHoldingARecord()
            {
                var id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
                var receipt = new Receipt("Order", new Money(1m, "EUR"), 9_007_199_254_740_993,
                    new DateTimeOffset(2026, 10, 12, 9, 30, 0, TimeSpan.FromHours(1)), id);
                var copy = receipt with { Title = "Copy" };
                return (receipt.Number + 1) + "|" + receipt.IssuedAt.Year + "|" + receipt.IssuedAt.Offset.Hours + "|"
                    + receipt.Total.Currency + "|" + copy.Title + "|" + (copy.Total == receipt.Total) + "|" + (copy.Id == id);
            }

            // Members that take the name of a parameter a base of the library captured, which knows nothing of them (#2866).
            public static string MembersOverAParameterOfTheLibrary()
            {
                var gauge = new Gauge();
                var before = gauge.Read() + "|" + gauge.Level;
                gauge.Level = 3;
                var tile = new Tile(5);
                return before + "|" + gauge.Up() + "|" + gauge.Level + "|" + tile.Read() + "|" + tile.Own() + "|" + new Fixed().Read() + "|" + new Fixed().Size;
            }
        }

        public sealed class Gauge() : Meter(1) { public int Level { get; set; } = 7; }

        public sealed class Tile(int size) : Sized(size + 1) { public int Own() => size; }

        public sealed class Fixed() : Sized(2) { public int Size => 9; }

        public sealed class CasesShown : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(
                Cases.RecordBuiltAndCompared() + Cases.StaticMemberRead() + Cases.RecordOfTheSecondProject() + Cases.RecordHoldingARecord()
                    + Cases.MembersOverAParameterOfTheLibrary(),
                TypeRole.BodyM);
        }
        """;

    /// <summary>A class and a component of the library, each with a parameter a member of its own reads.</summary>
    private const string Captures =
        """
        using eQuantic.UI.Primitives;

        namespace Common;

        public class Meter(int level)
        {
            public int Read() => level;
            public int Up() => ++level;
        }

        public abstract class Sized(int size) : StatelessComponent
        {
            public int Read() => size;
            public override VisualNode Build(ComponentContext context) => new Text(size.ToString(), TypeRole.BodyM);
        }
        """;

    private static readonly string[] Names =
        ["RecordBuiltAndCompared", "StaticMemberRead", "RecordOfTheSecondProject", "RecordHoldingARecord", "MembersOverAParameterOfTheLibrary"];

    [SkippableFact]
    public void TypesOfAReferencedProject_AnswerAsDotNet()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = SharedLibrary.Solution().Write("Common", "Captures.cs", Captures).Write("App", "Cases.cs", Cases);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the solution builds and bundles:\n{built.Errors}");

        var expected = InDotNet(solution);
        var actual = InTheBrowsersEngine(bun, solution, built);

        actual.Should().Equal(expected, "every case answers in JavaScript as it answers in .NET. The module of the cases:\n"
            + built.Module("Cases"));
    }

    [SkippableFact]
    public void HandedNoProjects_TheSameCasesAreNotBuilt()
    {
        // The control: an SDK that hands the compiler no list of projects, which is every build
        // before #624. A call of a method of the library's record is refused at the build (EQ2004),
        // and whatever a page wrote of the library, no module of it was ever written.
        var bun = JsExecutor.RequireBun();
        using var solution = SharedLibrary.Solution().Write("Common", "Captures.cs", Captures).Write("App", "Cases.cs", Cases);
        var built = solution.Build(handProjects: false, bun: bun);

        built.Failed.Should().BeTrue("a type read from an assembly has no module to call");
        built.Modules.Should().NotContain(["Cursor", "Money", "Palette", "Receipt"]);
    }

    /// <summary>The cases called on the assemblies MSBuild would have built, in a context of their
    /// own and in the invariant culture the other side prints in.</summary>
    private static string[] InDotNet(Solution solution)
    {
        var context = new AssemblyLoadContext("ReferencedProjectConformance", isCollectible: true);
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var library in new[] { "Domain", "Common" })
                context.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf(library))));
            var cases = context.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf("App"))))
                .GetType("App.Cases")!;
            return Names.Select(name => (string)cases.GetMethod(name)!.Invoke(null, null)!).ToArray();
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
            context.Unload();
        }
    }

    /// <summary>The same cases called on the bundle the build wrote, by bun.</summary>
    private static string[] InTheBrowsersEngine(string bun, Solution solution, Built built)
    {
        // The runtime a module imports by its bare name, resolved the way a page's import map does.
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        // Each case is a function of its own module, an entry point of the bundle (#2196).
        var functions = Names.Select(name => $"Cases${char.ToLowerInvariant(name[0])}{name[1..]}").ToList();
        var imports = string.Concat(functions.Select(function =>
        {
            var bundle = Path.Combine(built.OutputDirectory, function + ".js");
            File.Exists(bundle).Should().BeTrue($"the cases are entry points of the bundle. Written: {string.Join(", ", Directory.GetFiles(built.OutputDirectory).Select(Path.GetFileName))}");
            return $"import {{ {function} }} from '{new Uri(bundle).AbsoluteUri}';\n";
        }));
        var driver = Path.Combine(solution.Root, "run.mjs");
        File.WriteAllText(driver,
            imports
            + "const answer = (read) => { try { return String(read()); } catch (e) { return 'threw: ' + e; } };\n"
            + $"console.log(JSON.stringify([{string.Join(", ", functions.Select(function => $"answer(() => {function}())"))}]));\n");
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"the bundle loads and runs:\n{stderr}\n{stdout}");
        return JsonSerializer.Deserialize<string[]>(stdout.Trim())!;
    }
}
