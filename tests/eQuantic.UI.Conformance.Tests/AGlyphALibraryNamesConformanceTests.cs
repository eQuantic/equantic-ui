using System.Text.Json;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Lucide;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A page draws the glyph a referenced project's component names (#2594). The compiler's tests read the module the build
/// writes (<c>AGlyphALibraryNamesTests</c>). This one bundles the page, builds it in bun as the boot builds it, and reads
/// the paths it draws, each of which must be the pack's own. The page used to fail there with <c>ReferenceError:
/// LucideIcons is not defined</c>, after a build that reported nothing.
/// </summary>
public class AGlyphALibraryNamesConformanceTests
{
    private const string Seal =
        """
        using eQuantic.UI.Primitives;

        namespace Common;

        public sealed class Seal : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => Icon(eQuantic.UI.Lucide.LucideIcons.Hand);
        }
        """;

    private static string Home(string beside) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace App.Pages;

        [Page("/")]
        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Column(children: [new Common.Seal(), {{beside}}]);
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APage_DrawsTheGlyphALibrarysComponentNames(bool theAppNamesOneToo)
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution()
            .Library("Common", globalUsings: SharedLibrary.Factories, files: [("Seal.cs", Seal)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories,
                files: [("Pages/Home.cs", Home(theAppNamesOneToo ? "Icon(eQuantic.UI.Lucide.LucideIcons.Camera)" : "Text(\"x\")"))]);
        var built = solution.Build(bun: bun, iconPacks: [Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Lucide")]);
        built.Failed.Should().BeFalse($"the solution builds and bundles:\n{built.Errors}");

        PathsDrawn(bun, solution, built).Should().Equal(
            theAppNamesOneToo ? [LucideIcons.Hand.Path, LucideIcons.Camera.Path] : [LucideIcons.Hand.Path],
            "each glyph is drawn from the pack's own data, the library's as the app's");
    }

    /// <summary>The path data of every shape the page's first build draws, in order, from the bundle the build wrote.</summary>
    private static string[] PathsDrawn(string bun, Solution solution, Built built)
    {
        // The runtime a module imports by its bare name, resolved the way a page's import map does.
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        var driver = Path.Combine(solution.Root, "draw.mjs");
        File.WriteAllText(driver,
            $$"""
            import { Home } from '{{new Uri(Path.Combine(built.OutputDirectory, "Home.js")).AbsoluteUri}}';
            globalThis.window = globalThis;
            const paths = (node, into) => {
              if (!node) return into;
              if (node.attributes?.d) into.push(node.attributes.d);
              for (const child of node.children ?? []) paths(child, into);
              return into;
            };
            console.log(JSON.stringify(paths(new Home().render(), [])));
            """);
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"the page builds in the browser's engine:\n{stderr}\n{stdout}");
        return JsonSerializer.Deserialize<string[]>(stdout.Trim())!;
    }
}
