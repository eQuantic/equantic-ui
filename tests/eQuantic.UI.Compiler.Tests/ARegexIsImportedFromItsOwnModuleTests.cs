using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A module that uses a regular expression imports the runtime's <c>Regex</c> from the module of the runtime's set that
/// exports it (#1131), the regex translator's entry of its own, and never from the core: a page that never matches a
/// pattern downloads none of it. Every shape of module eqc writes is asked, since each routes its imports itself: the
/// component's dropped the name with .NET's types a page never imports, and the page met a <c>Regex</c> nothing defined.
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
                return new Text(found + new Slug("a b").Text + Codes.Of("x1"), TypeRole.BodyM);
            }
        }
        """;

    private const string Slug =
        """
        using System.Text.RegularExpressions;

        namespace eQuantic.Console;

        public sealed class Slug(string title)
        {
            public string Text => Regex.Replace(title, @"\s+", "-");
        }
        """;

    private const string Codes =
        """
        using System.Text.RegularExpressions;

        namespace eQuantic.Console;

        public static class Codes
        {
            public static bool Of(string text) => Regex.IsMatch(text, @"^\w\d$");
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

    /// <summary>What the build wrote for each of <paramref name="modules"/>, with the manifest or with none.</summary>
    private static List<string> Built(string? runtime, params string[] modules)
    {
        var manifest = runtime is null ? null : Path.Combine(Path.GetTempPath(), $"eq-runtime-modules-{Guid.NewGuid():N}.json");
        if (manifest is not null) File.WriteAllText(manifest, runtime);
        try
        {
            using var solution = new Solution().App("Console", globalUsings: SharedLibrary.Factories,
                files: [("Components/Matching.cs", Matching), ("Slug.cs", Slug), ("Codes.cs", Codes)]);
            var built = solution.Build(runtimeModules: manifest);
            return modules.Select(name => built.Module(name)
                ?? throw new InvalidOperationException($"the build wrote no module {name}: {built.Errors}")).ToList();
        }
        finally
        {
            if (manifest is not null) File.Delete(manifest);
        }
    }

    [Theory]
    [InlineData("Matching")]
    [InlineData("Slug")]
    [InlineData("Codes$of")]
    public void TheTwin_IsImportedFromItsEntry_AndNeverFromTheCore(string name)
    {
        var module = Built(Manifest, name).Single();

        module.Should().MatchRegex(@"import \{ Regex \} from ""@equantic/runtime/regex\.js"";");
        module.Should().NotMatchRegex(@"import \{[^}]*\bRegex\b[^}]*\} from ""@equantic/runtime"";", "the core carries no regex");
        module.Should().NotContain("RegExp(", "the pattern is read as .NET reads it");
    }

    [Fact]
    public void EveryUse_NamesTheOneTwin() =>
        Built(Manifest, "Matching").Single()
            .Should().Contain("new Regex(").And.Contain("Regex.replace(").And.Contain("Regex.emptyMatch()");

    [Fact]
    public void ABuildHandedNoManifest_StillImportsTheTwin() =>
        Built(null, "Matching").Single().Should().MatchRegex(@"import \{[^}]*\bRegex\b[^}]*\} from ""@equantic/runtime"";");
}
