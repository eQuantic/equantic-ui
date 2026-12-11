using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A module the build writes imports a type the runtime provides from the module of the runtime's set that exports it
/// (#2196), as the manifest the Server's build wrote says: the core's name from <c>@equantic/runtime</c>, a name an entry
/// exports from <c>@equantic/runtime/&lt;Entry&gt;</c>. A twin the manifest lacks fails the build, naming the type (EQ0003),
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
                return new Column(children: [new CodeEditor("let x = 1;"), Text($"{caret}", TypeRole.BodyM)]);
            }
        }
        """;

    /// <summary>The manifest of a runtime that holds the editor and its engine in modules of their own.</summary>
    private static string Manifest(bool withTheEditor = true) =>
        $$"""
        {
          "set": "0123456789abcdef",
          "core": ["$eq", "Column", "Text", "StatelessComponent", "VisualNode", "BuildContext", "UI$text", "UI$column"],
          "entries": { {{(withTheEditor ? "\"CodeEditor\": \"CodeEditor\"," : "")}} "CodeRange": "eQuantic.UI.Code", "CodePosition": "eQuantic.UI.Code" },
          "closure": ["runtime.js"],
          "devClosure": ["runtime.dev.js"]
        }
        """;

    private static Built Build(string? manifest)
    {
        using var directory = new TempFile(manifest);
        using var solution = new Solution().App("Console", globalUsings: SharedLibrary.Factories, files: [("Components/Editing.cs", Editing)]);
        return solution.Build(runtimeModules: directory.Path);
    }

    [Fact]
    public void ATypeTheCoreExports_IsImportedFromTheCore()
    {
        var module = Build(Manifest()).Module("Editing");

        module.Should().MatchRegex(@"import \{[^}]*\bColumn\b[^}]*\} from ""@equantic/runtime"";");
    }

    [Fact]
    public void ATypeAnEntryExports_IsImportedFromThatEntry()
    {
        var module = Build(Manifest()).Module("Editing");

        module.Should().MatchRegex(@"import \{ CodeEditor \} from ""@equantic/runtime/CodeEditor"";");
        module.Should().MatchRegex(@"import \{[^}]*\bCodeRange\b[^}]*\} from ""@equantic/runtime/eQuantic\.UI\.Code"";",
            "an engine's types come from the engine's entry");
        module.Should().NotMatchRegex(@"import \{[^}]*\bCodeEditor\b[^}]*\} from ""@equantic/runtime"";");
    }

    [Fact]
    public void ATwinTheManifestLacks_FailsTheBuild_NamingTheType()
    {
        var built = Build(Manifest(withTheEditor: false));

        built.Errors.Should().Contain("EQ0003").And.Contain("CodeEditor");
    }

    [Fact]
    public void ABuildHandedNoManifest_ImportsEveryNameFromTheCore()
    {
        var module = Build(manifest: null).Module("Editing");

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
