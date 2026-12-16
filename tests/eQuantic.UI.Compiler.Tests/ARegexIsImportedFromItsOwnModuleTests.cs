using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A module that uses a regular expression imports the runtime's <c>Regex</c> from the module of the runtime's set that
/// exports it (#1131), the regex translator's entry of its own, and never from the core: a page that never matches a
/// pattern downloads none of it. The constructor, the statics and <c>Match.Empty</c> all name the one twin.
/// </summary>
public class ARegexIsImportedFromItsOwnModuleTests
{
    private const string Matching =
        """
        using System.Text.RegularExpressions;
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace eQuantic.Console;

        public sealed class Matching : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var digits = new Regex(@"\d+");
                var found = digits.Match("a12") == Match.Empty ? "none" : Regex.Replace("a12", @"\d", "#");
                return new Text(found, TypeRole.BodyM);
            }
        }
        """;

    private const string Manifest =
        """
        {
          "set": "0123456789abcdef",
          "core": ["$eq", "Text", "StatelessComponent", "VisualNode", "BuildContext"],
          "entries": { "Regex": "regex", "RegexMatch": "regex" },
          "closure": ["runtime.js"],
          "devClosure": ["runtime.dev.js"],
          "imports": {}
        }
        """;

    [Fact]
    public void TheTwin_IsImportedFromItsEntry_AndEveryUseNamesIt()
    {
        var manifest = Path.Combine(Path.GetTempPath(), $"eq-runtime-modules-{Guid.NewGuid():N}.json");
        File.WriteAllText(manifest, Manifest);
        using var solution = new Solution().App("Console", globalUsings: SharedLibrary.Factories, files: [("Components/Matching.cs", Matching)]);
        try
        {
            var built = solution.Build(runtimeModules: manifest);
            var module = built.Module("Matching") ?? throw new InvalidOperationException("the build wrote no module: " + built.Errors);

            module.Should().MatchRegex(@"import \{ Regex \} from ""@equantic/runtime/regex\.js"";");
            module.Should().NotMatchRegex(@"import \{[^}]*\bRegex\b[^}]*\} from ""@equantic/runtime"";", "the core carries no regex");
            module.Should().Contain("new Regex(").And.Contain("Regex.replace(").And.Contain("Regex.emptyMatch()");
            module.Should().NotContain("$eq.regex");
        }
        finally
        {
            File.Delete(manifest);
        }
    }
}
