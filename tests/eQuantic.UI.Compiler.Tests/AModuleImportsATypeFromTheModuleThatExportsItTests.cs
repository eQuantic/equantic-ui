using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A module the build writes imports a type the runtime provides from the module of the runtime's set that exports it
/// (#2196), as the manifest the Server's build wrote says: the core's name from <c>@equantic/runtime</c>, a name an entry
/// exports from <c>@equantic/runtime/&lt;Entry&gt;.js</c>. A twin the manifest lacks fails the build, naming the type (EQ0003),
/// where it used to fail the page at load. A build handed no manifest imports every name from the core.
/// </summary>
public class AModuleImportsATypeFromTheModuleThatExportsItTests
{
    private const string Editing =
        """
        using eQuantic.UI.Code;
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.Console;

        public sealed class Editing : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var caret = new CodeRange(new CodePosition(0, 1));
                var column = new Column(gap: Space.S3);
                column.Add(new CodeEditor("let x = 1;"));
                column.Add(new Text($"{caret}", TypeRole.BodyM));
                return column;
            }
        }
        """;

    /// <summary>The manifest of a runtime that holds the editor and its engine in modules of their own.</summary>
    private static string Manifest(bool withTheEditor = true) =>
        $$"""
        {
          "set": "0123456789abcdef",
          "core": ["$eq$starts", "$eq$services$resolve", "$eq$text$plain", "Column", "Text", "StatelessComponent", "VisualNode", "BuildContext", "Space"],
          "entries": { {{(withTheEditor ? "\"CodeEditor\": \"CodeEditor\"," : "")}} "CodeRange": "eQuantic.UI.Code", "CodePosition": "eQuantic.UI.Code" },
          "closure": ["runtime.js"],
          "devClosure": ["runtime.dev.js"],
          "imports": {},
          "capabilities": {}
        }
        """;

    /// <summary>The app built with a manifest, kept on disk while the case reads what the build wrote.</summary>
    private sealed class Run : IDisposable
    {
        private readonly TempFile _manifest;
        private readonly Solution _solution;

        public Run(string? manifest)
        {
            _manifest = new TempFile(manifest);
            _solution = new Solution().App("Console", globalUsings: SharedLibrary.Factories, files: [("Components/Editing.cs", Editing)]);
            Built = _solution.Build(runtimeModules: _manifest.Path);
        }

        public Built Built { get; }

        public string Module => Built.Module("Editing") ?? throw new InvalidOperationException("the build wrote no module: " + Built.Errors);

        public void Dispose()
        {
            _solution.Dispose();
            _manifest.Dispose();
        }
    }

    [Fact]
    public void ATypeTheCoreExports_IsImportedFromTheCore()
    {
        using var run = new Run(Manifest());
        var module = run.Module;

        module.Should().MatchRegex(@"import \{[^}]*\bColumn\b[^}]*\} from ""@equantic/runtime"";");
    }

    [Fact]
    public void ATypeAnEntryExports_IsImportedFromThatEntry()
    {
        using var run = new Run(Manifest());
        var module = run.Module;

        module.Should().MatchRegex(@"import \{ CodeEditor \} from ""@equantic/runtime/CodeEditor.js"";");
        module.Should().MatchRegex(@"import \{[^}]*\bCodeRange\b[^}]*\} from ""@equantic/runtime/eQuantic\.UI\.Code\.js"";",
            "an engine's types come from the engine's entry");
        module.Should().NotMatchRegex(@"import \{[^}]*\bCodeEditor\b[^}]*\} from ""@equantic/runtime"";");
    }

    [Fact]
    public void ATwinTheManifestLacks_FailsTheBuild_NamingTheType()
    {
        using var run = new Run(Manifest(withTheEditor: false));

        run.Built.Errors.Should().Contain("EQ0003").And.Contain("CodeEditor");
    }

    [Fact]
    public void ABuildHandedNoManifest_ImportsEveryNameFromTheCore()
    {
        using var run = new Run(null);
        var module = run.Module;

        module.Should().MatchRegex(@"import \{[^}]*\bCodeEditor\b[^}]*\} from ""@equantic/runtime"";");
        module.Should().NotContain("@equantic/runtime/");
    }

    /// <summary>A file holding the manifest for the life of one build.</summary>
    private sealed class TempFile : IDisposable
    {
        public TempFile(string? text)
        {
            Path = text is null ? null : System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"eq-runtime-modules-{Guid.NewGuid():N}.json");
            if (Path is not null) File.WriteAllText(Path, text!);
        }

        public string? Path { get; }

        public void Dispose()
        {
            if (Path is not null) File.Delete(Path);
        }
    }
}
