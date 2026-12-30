using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// An atomic class is <c>eq-</c> and a 32-bit hash in base 36, and a short word is spelled with the same characters: a
/// declaration written to hash to one would share a class the theme's stylesheet and the lowerings write by hand
/// (#1947). So those classes are a LIST both producers own before they name anything, and this test reads the sources and
/// fails on a name of that shape that is neither in it nor said here to be something else than a class.
/// </summary>
public class AHandWrittenClassIsNeverAHashsTests
{
    private static readonly Regex Spelled = new(@"(?<![\w-])eq-([0-9a-z]{1,7})(?![\w-])", RegexOptions.Compiled);

    /// <summary>The names of that shape that are no class, so no rule of one meets an atomic rule.</summary>
    private static readonly Dictionary<string, string> NotAClass = new()
    {
        ["eq-appear"] = "the keyframes of the spinner",
        ["eq-atomic"] = "the id of the atomic sheet's element",
        ["eq-canvas"] = "a data attribute",
        ["eq-faces"] = "the id of the face rules' element",
        ["eq-fade"] = "the keyframes of a loop that fades",
        ["eq-fault"] = "an id of the development overlay",
        ["eq-focus"] = "an event",
        ["eq-none"] = "an element no page has, in a selector's :not() for its weight",
        ["eq-origin"] = "a data attribute",
        ["eq-pinned"] = "a data attribute",
        ["eq-scale"] = "the keyframes of a loop that scales",
        ["eq-shell"] = "a key of the server's",
        ["eq-source"] = "an id of the development overlay",
        ["eq-theme"] = "the cookie of the theme's mode",
        ["eq-upload"] = "the key a remembered upload is stored under",
    };

    [Fact]
    public void EveryNameAHashCanSpell_IsOwnedByTheList_OrIsNoClass()
    {
        var found = Found();

        found.Keys.Should().Contain(HandWrittenClasses.Names, "a class nothing writes leaves the list");
        var unlisted = found.Where(name => !HandWrittenClasses.Names.Contains(name.Key) && !NotAClass.ContainsKey(name.Key))
            .Select(name => $"{name.Key}  {name.Value}").ToList();
        Assert.True(unlisted.Count == 0,
            "A hash can spell this name, so a declaration could share it (#1947). A class goes in HandWrittenClasses and its "
            + "twin HAND_WRITTEN_CLASSES, or takes a name no hash spells; anything else goes in this test's list with what it is:\n  "
            + string.Join("\n  ", unlisted));
        NotAClass.Keys.Except(found.Keys).Should().BeEmpty("a name nothing writes leaves this list");
    }

    [Fact]
    public void TheTwinOwnsTheSameNames()
    {
        TheTwins("HAND_WRITTEN_CLASSES").Should().BeEquivalentTo(HandWrittenClasses.Names);
        TheTwins("SELECTED_DECLARATIONS").Should().Equal(SelectedDeclarations.All);
    }

    private static IEnumerable<string> TheTwins(string name)
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "style-atomizer.ts"));
        var list = Regex.Match(source, name + @"[^=]*=\s*\[(?<names>[^\]]*)\]");
        list.Success.Should().BeTrue("the twin's list is where this test reads it");
        return Regex.Matches(list.Groups["names"].Value, "'([^']+)'").Select(match => match.Groups[1].Value);
    }

    /// <summary>The instrument itself: a word of seven characters or fewer whose value fits the hash is found, and a longer
    /// one, a larger one and a part of another name are not.</summary>
    [Theory]
    [InlineData("class: 'eq-field'", "eq-field")]
    [InlineData("\".eq-shape.eq-shape:focus-visible {\"", "eq-shape")]
    [InlineData("'eq-pressable'", null)]
    [InlineData("'eq-overlay'", null)]
    [InlineData("--eq-color, data-eq-pinned, eq-loop-rest-hidden", null)]
    public void TheScan_FindsANameAHashCanSpell(string line, string? expected) =>
        Names(line).Distinct().Should().Equal(expected is null ? [] : [expected]);

    private static IEnumerable<string> Names(string line) => Spelled.Matches(line)
        .Where(match => Value(match.Groups[1].Value) <= uint.MaxValue).Select(match => match.Value);

    private static ulong Value(string base36) =>
        base36.Aggregate(0UL, (value, digit) => value * 36 + (ulong)(char.IsAsciiDigit(digit) ? digit - '0' : digit - 'a' + 10));

    /// <summary>Each name to the first place that writes it, comments and the gates' own names left out.</summary>
    private static SortedDictionary<string, string> Found()
    {
        var root = RepoRoot();
        var found = new SortedDictionary<string, string>(StringComparer.Ordinal);
        string[] roots = ["eQuantic.UI.Web", "eQuantic.UI.Server", Path.Combine("eQuantic.UI.Runtime", "src")];
        foreach (var path in roots.SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, "src", folder), "*", SearchOption.AllDirectories)))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (!relative.EndsWith(".cs", StringComparison.Ordinal) && !relative.EndsWith(".ts", StringComparison.Ordinal)) continue;
            if (relative.EndsWith(".spec.ts", StringComparison.Ordinal) || Regex.IsMatch(relative, "/(obj|bin|node_modules|wwwroot)/")) continue;
            var number = 0;
            foreach (var line in File.ReadLines(path))
            {
                number++;
                var text = line.TrimStart();
                if (text.StartsWith("//") || text.StartsWith('*') || text.StartsWith("/*")) continue;
                foreach (var name in Names(text))
                    if (!Regex.IsMatch(name, "^eq-v[cmx]?")) found.TryAdd(name, $"{relative}:{number.ToString(CultureInfo.InvariantCulture)}");
            }
        }
        return found;
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("repository root not found");
    }
}
