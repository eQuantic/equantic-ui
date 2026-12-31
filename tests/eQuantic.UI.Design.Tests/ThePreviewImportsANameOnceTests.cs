using System.Text.RegularExpressions;
using eQuantic.UI.Design;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The preview is one script, so what its modules import of the runtime is written once (#3046). A page and a component of its
/// own that both write a price each import the decimal from the module of the runtime's set it is in, and a component of the
/// library from its own: kept as they were, the two imports declared one name twice, and the browser refused the script.
/// </summary>
public sealed class ThePreviewImportsANameOnceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-once-" + Guid.NewGuid().ToString("N"));
    private readonly DesignSession _session = Sessions.AnyPath();

    private const string Page = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        [Page("/probe")]
        public sealed class Probe : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                page.Add(new Price(3m));
                page.Add(new Button((1.5m * 2).ToString("N2")));
                return page;
            }
        }
        """;

    public ThePreviewImportsANameOnceTests()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "Probe.cs"), Page);
        File.WriteAllText(Path.Combine(_directory, "Price.cs"), """
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            public sealed class Price(decimal amount) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Button((amount * 2).ToString("N2"));
            }
            """);
        File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        // The manifest a build of an app leaves beside the runtime, which the editor hands over (`runtimeModules`).
        var manifest = Path.Combine(RealScreensTests.Sample().Dir, "wwwroot", "_equantic", "runtime", "runtime.modules.json");
        File.Exists(manifest).Should().BeTrue($"the sample is built before this project, and leaves {manifest}");
        _session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null, manifest);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void TwoModulesThatImportOneName_DeclareItOnce()
    {
        var compiled = _session.Compile(Path.Combine(_directory, "Probe.cs"), Page);

        compiled.Success.Should().BeTrue(string.Join("\n", compiled.Marks.Select(mark => mark.Message)));
        compiled.Js.Should().Contain("class Price").And.Contain("class Probe");
        var imports = Regex.Matches(compiled.Js, """^import \{([^}]*)\} from "([^"]+)";$""", RegexOptions.Multiline);
        imports.Select(import => import.Groups[2].Value).Should().OnlyHaveUniqueItems()
            .And.Contain("@equantic/runtime").And.Contain("@equantic/runtime/Button.js").And.Contain("@equantic/runtime/semantics.decimal.js");
        imports.SelectMany(import => import.Groups[1].Value.Split(", ")).Should().OnlyHaveUniqueItems(
            $"a script that declares a name twice is refused whole:\n{compiled.Js}");
    }
}
