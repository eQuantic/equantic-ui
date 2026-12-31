using System.Globalization;
using System.Runtime.Loader;
using System.Text.Json;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// The cases of a solution, called on both sides: a static class <c>App.Cases</c> whose methods take nothing and answer a
/// text. .NET calls them on the assemblies the solution was compiled to, and bun on the bundle eqc's build wrote. A
/// function no component calls is no module of the bundle (#2196), so a page of the solution calls each case.
/// </summary>
internal static class CasesOfASolution
{
    /// <summary>Asserts that each of <paramref name="names"/> answers alike on both sides.</summary>
    /// <param name="bun">The engine.</param>
    /// <param name="solution">The solution, built.</param>
    /// <param name="built">What its build wrote, bundled.</param>
    /// <param name="names">The cases' names.</param>
    /// <param name="libraries">The projects the app references, each before the ones that reference it.</param>
    public static void AssertSameAsDotNet(string bun, Solution solution, Built built, IReadOnlyList<string> names, params string[] libraries) =>
        Told(names, InTheBrowsersEngine(bun, solution, built, names)).Should().Equal(Told(names, InDotNet(solution, names, libraries)),
            "every case answers in JavaScript as it answers in .NET. Its module:\n{0}", string.Join("\n", names.Select(name => built.Module(Function(name)))));

    /// <summary>What each case said beside its name, so a failure names the case.</summary>
    private static IEnumerable<string> Told(IEnumerable<string> names, IEnumerable<string> answers) => names.Zip(answers, (name, answer) => $"{name}: {answer}");

    /// <summary>Each case is a function of its own module, an entry point of the bundle (#2196).</summary>
    private static string Function(string name) => $"Cases${char.ToLowerInvariant(name[0])}{name[1..]}";

    /// <summary>The cases called on the assemblies MSBuild would have built, in a context of their
    /// own and in the invariant culture the other side prints in.</summary>
    private static string[] InDotNet(Solution solution, IReadOnlyList<string> names, string[] libraries)
    {
        var context = new AssemblyLoadContext("CasesOfASolution", isCollectible: true);
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            foreach (var library in libraries)
                context.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf(library))));
            var cases = context.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf("App"))))
                .GetType("App.Cases")!;
            return names.Select(name => (string)cases.GetMethod(name)!.Invoke(null, null)!).ToArray();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            context.Unload();
        }
    }

    /// <summary>The same cases called on the bundle the build wrote, by bun.</summary>
    private static string[] InTheBrowsersEngine(string bun, Solution solution, Built built, IReadOnlyList<string> names)
    {
        // The runtime a module imports by its bare name, resolved the way a page's import map does.
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        var functions = names.Select(Function).ToList();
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
