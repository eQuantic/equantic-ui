using System.Text.Json;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// The pages of an app, each built by its container on both sides and asked what it says: .NET builds one with
/// <c>ActivatorUtilities</c>, as the server does, and the browser with what eqc wrote from the same <c>Program.cs</c>, as its
/// router does (<c>buildPage</c>). The app is built as the SDK builds one, its registrations read from
/// <c>App.Setup.Register</c>, which its <c>Program.cs</c> declares.
/// </summary>
internal static class PagesOfAnApp
{
    /// <summary>Asserts that every page of <paramref name="names"/> answers its <c>Says()</c> alike on both sides.</summary>
    public static void AssertSameAsDotNet(string program, string pages, params string[] names) => AssertSame(program, pages, names, layout: null);

    /// <summary>Asserts that <paramref name="layout"/>, built around <paramref name="page"/>, answers its <c>Says()</c> alike
    /// on both sides: .NET builds one from the page alone, as the server does, and the browser as its <c>LayoutHost</c> does.</summary>
    public static void AssertSameAroundAPage(string program, string pages, string page, string layout) => AssertSame(program, pages, [page], layout);

    private static void AssertSame(string program, string pages, string[] names, string? layout)
    {
        var bun = JsExecutor.RequireBun();
        // A layout is a module of the bundle because the app names it, where the server reads which it is.
        var named = layout is null ? "" : $"new eQuantic.UI.Server.UIOptions().UseLayout<App.{layout}>();\n";
        using var solution = new Solution().App("App", files:
            [("Program.cs", program.Replace("App.Setup.Register(", named + "App.Setup.Register(")), ("Pages/Pages.cs", pages)]);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");

        string[] told = layout is null ? names : [.. names, layout];
        Told(told, InTheBrowser(bun, solution, built, names, layout)).Should().Equal(Told(told, OnTheServer(solution.AssemblyOf("App"), names, layout)));
    }

    /// <summary>What each page said beside its name, so a failure names the page.</summary>
    private static IEnumerable<string> Told(string[] names, string[] answers) => names.Zip(answers, (name, answer) => $"{name}: {answer}");

    /// <summary>What each page says, built by .NET's container over the registrations the app wrote.</summary>
    private static string[] OnTheServer(string assembly, string[] names, string? layout)
    {
        var loaded = new System.Runtime.Loader.AssemblyLoadContext("ContainerPages", isCollectible: true);
        try
        {
            using var image = new MemoryStream(File.ReadAllBytes(assembly));
            var app = loaded.LoadFromStream(image);
            var services = new ServiceCollection();
            app.GetType("App.Setup")!.GetMethod("Register")!.Invoke(null, [services]);
            using var provider = services.BuildServiceProvider();
            var built = names.Select(name => ActivatorUtilities.CreateInstance(provider, app.GetType($"App.{name}")!)).ToList();
            if (layout is not null) built.Add(Activator.CreateInstance(app.GetType($"App.{layout}")!, built[0])!);
            return built.Select(page => (string)page.GetType().GetMethod("Says")!.Invoke(page, null)!).ToArray();
        }
        finally
        {
            loaded.Unload();
        }
    }

    /// <summary>What each page's twin says, built as the browser's router builds it (<c>buildPage</c>), from the modules
    /// the build wrote.</summary>
    private static string[] InTheBrowser(string bun, Solution solution, Built built, string[] names, string? layout)
    {
        // The runtime a module imports by its bare name, resolved the way a page's import map does.
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        var modules = new Uri(Path.GetDirectoryName(built.ModulePath(names[0]))! + Path.DirectorySeparatorChar).AbsoluteUri;
        var core = new Uri(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Runtime", "src", "core") + Path.DirectorySeparatorChar).AbsoluteUri;
        var driver = Path.Combine(solution.Root, "build-pages.mjs");
        File.WriteAllText(driver,
            $"import {{ buildPage }} from '{core}service-provider.ts';\n"
            + $"import {{ LayoutHost }} from '{core}layout-host.ts';\n"
            + string.Concat((layout is null ? names : names.Append(layout)).Select(type => $"import {{ {type} }} from '{modules}{type}.ts';\n"))
            + $"const built = [{string.Join(", ", names)}].map((page) => buildPage(page));\n"
            + (layout is null ? "" : $"built.push(new LayoutHost({layout}, built[0]).layout);\n")
            + "console.log(JSON.stringify(built.map((each) => each.says())));\n");
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"every page builds in the browser's engine:\n{stderr}\n{stdout}\n"
            + string.Join("\n", names.Select(built.Module)));
        return JsonSerializer.Deserialize<string[]>(stdout.Trim())!;
    }
}
