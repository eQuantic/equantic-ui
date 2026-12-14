using System.Globalization;
using System.Runtime.Loader;
using System.Text.Json;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The formula engine's twin, built as an app's build builds it and ready to run under the bun the SDK ships (#989). The
/// package's own sources, which its pack carries under <c>tools/source</c>, are a package of the solution
/// (<see cref="Solution.SourcePackage"/>) and an app is written over it, one page whose build reaches the code the test
/// wants run: eqc compiles through <see cref="AppBuild"/> what the page reaches, the modules it wrote are bundled with the
/// runtime a module imports by its bare name, and a test runs a script of its own over them. The app's assembly, which
/// Roslyn made of the same C# beside the package's, is what .NET answers from.
/// </summary>
internal sealed class FormulaTwin : IDisposable
{
    public const string Package = "eQuantic.UI.Sheet.Formulas";

    private readonly string _bun;
    private readonly string _directory = Directory.CreateTempSubdirectory("eq-formula-twin-").FullName;

    /// <summary>The twin of the package, with the app's <paramref name="files"/> beside a page that evaluates
    /// <paramref name="reach"/>, a C# expression of the probes' names, which is how the build comes to reach them.</summary>
    public FormulaTwin(string reach, params (string Path, string Text)[] files)
    {
        _bun = JsExecutor.RequireBun();
        Solution = new Solution()
            .SourcePackage(Package, files: PackageSources())
            .App("Probe", references: [Package], files: [.. files, ("Pages/Home.cs", Page(reach))]);
        var built = Solution.Build(bun: _bun);
        built.Failed.Should().BeFalse($"the app builds over the package:\n{built.Errors}");
        Bundle(built);
    }

    /// <summary>The solution the twin was built from, whose assemblies .NET answers from.</summary>
    public Solution Solution { get; }

    private static string Page(string reach) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace Probe;

        [Page("/")]
        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text({{reach}}, TypeRole.BodyM);
        }
        """;

    /// <summary>The package's own C# files, as its pack writes them under <c>tools/source</c>.</summary>
    private static (string Path, string Text)[] PackageSources()
    {
        var root = RepoRoot.Find() ?? throw new InvalidOperationException("the repository's root was not found");
        var directory = Path.Combine(root, "src", Package);
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(Path.Combine(directory, "obj") + separator, StringComparison.Ordinal)
                && !file.StartsWith(Path.Combine(directory, "bin") + separator, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(file => (Path.GetRelativePath(directory, file).Replace('\\', '/'), File.ReadAllText(file)))
            .ToArray();
    }

    /// <summary>The modules the build wrote, bundled as a build bundles them, and the runtime they import by its bare name
    /// resolved as a page's import map resolves it.</summary>
    private void Bundle(Built built)
    {
        built.Modules.Should().NotBeEmpty($"the build wrote the modules the page reaches:\n{built.Output}");
        var written = Path.GetDirectoryName(built.ModulePath(built.Modules[0]))!;
        string? bundled;
        using (var bundler = new ModuleBundler(_bun, _directory))
            bundled = bundler.Bundle(built.Modules.Select(built.ModulePath).ToList(), Path.Combine(_directory, "out"), written, SourceMapMode.None);
        bundled.Should().BeNull($"the modules bundle:\n{bundled}");

        var shim = Path.Combine(_directory, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");
    }

    /// <summary>
    /// Runs <paramref name="script"/> over the bundle, in <paramref name="culture"/> when one is named: the culture is
    /// installed after the modules load and before the script runs, as boot installs it for a page the server rendered in it.
    /// A module is imported from <c>./out/&lt;Type&gt;.js</c>. Answers what it printed.
    /// </summary>
    public string Run(string name, string imports, string script, string? culture = null, int timeoutMs = 120_000)
    {
        var driver = Path.Combine(_directory, name + ".mjs");
        File.WriteAllText(driver, imports + (culture is null ? "" : ConformanceRunner.CultureInstall(culture)) + script);
        var (code, stdout, stderr) = JsExecutor.RunProcess(_bun, ["run", driver], timeoutMs);
        code.Should().Be(0, $"the twin runs {name}:\n{stderr}\n{stdout}");
        return stdout.Trim();
    }

    /// <summary>
    /// A probe's <c>Run()</c>, a static method of <c>Probe.&lt;probe&gt;</c> answering a list of strings, run in .NET in
    /// each of <paramref name="cultures"/>: the assembly the solution made of the same sources the twin was built from.
    /// </summary>
    public Dictionary<string, string[]> DotNetAnswers(string probe, string[] cultures)
    {
        var context = new AssemblyLoadContext(probe, isCollectible: true);
        var package = Solution.AssemblyOf(Package);
        context.Resolving += (_, name) => name.Name == Package ? context.LoadFromAssemblyPath(package) : null;
        var before = CultureInfo.CurrentCulture;
        try
        {
            var type = context.LoadFromAssemblyPath(Solution.AssemblyOf("Probe")).GetType("Probe." + probe)!;
            var answers = new Dictionary<string, string[]>();
            foreach (var culture in cultures)
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                // A probe that asks what answers later (a completion, a hint) is async: its task is waited for here, as
                // the driver awaits its promise.
                var ran = type.GetMethod("Run")!.Invoke(null, null)!;
                answers[culture] = (ran is Task<List<string>> later ? later.GetAwaiter().GetResult() : (List<string>)ran).ToArray();
            }
            return answers;
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
            context.Unload();
        }
    }

    /// <summary>The same probe run under Bun, in each of <paramref name="cultures"/>, over the modules the app's build wrote.</summary>
    public Dictionary<string, string[]> TwinAnswers(string probe, string[] cultures) =>
        cultures.ToDictionary(culture => culture, culture => JsonSerializer.Deserialize<string[]>(
            Run($"run-{probe}-{culture}", $"import {{ {probe} }} from './out/{probe}.js';\n",
                $"console.log(JSON.stringify(await {probe}.run()));\n", culture))!);

    public void Dispose()
    {
        Solution.Dispose();
        try { Directory.Delete(_directory, recursive: true); } catch { /* best effort */ }
    }
}
