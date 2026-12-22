using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every "Since 0.2.0-preview.N" in the wiki names the release the feature ACTUALLY shipped in.
/// <para>
/// The marks exist so a reader can tell whether the version they are on has the thing. Nothing
/// checked them, and one was wrong: `InFlow` was documented as preview.15 and shipped in .16 — and
/// since the site mirrors the wiki, a wrong mark is a wrong answer published to everyone reading
/// the documentation.
/// </para>
/// <para>
/// A mark carries the symbol it claims, as an HTML comment the renderer drops:
/// <c>*Since **0.2.0-preview.16*** &lt;!-- since: class InFlow --&gt;</c>. Prose cannot be checked;
/// a search string can. <see cref="FirstReleases"/> finds the first release whose files hold it,
/// which is the release it went out in.
/// </para>
/// </summary>
public class WikiVersionMarkTests
{
    private static string? RepoRoot()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Runtime")))
            here = here.Parent;
        return here?.FullName;
    }

    /// <summary>git in <paramref name="root"/>, each argument passed as one, held to a deadline so
    /// that a git that hangs fails the case rather than holding the test host (#971).</summary>
    private static string Git(string root, params string[] arguments) =>
        ChildProcess.Git(arguments, TimeSpan.FromMinutes(1), root).Output.Trim();

    /// <summary>
    /// A version mark, in either spelling the wiki has used.
    /// <para>
    /// The STRUCTURED one names its parts (<c>eq:since 0.2.0-preview.23 symbol="X" src="path"</c>);
    /// the older one puts the symbol and its path in one string (<c>since: X @ path</c>). Both are
    /// read, because the spelling migrated once while this guard was watching and it went on passing
    /// — having matched nothing at all.
    /// </para>
    /// </summary>
    private const string MarkPattern =
        @"(?m)^\*Since \*\*(?<version>[^*]+)\*\*\*\s*<!--\s*(?:"
        + @"since:\s*(?<symbol>[^>]+?)"
        + @"|eq:since\s+\S+\s+symbol=""(?<name>[^""]+)""(?:\s+src=""(?<src>[^""]+)"")?"
        + @")\s*-->";

    [Fact]
    public void EveryVersionMark_NamesTheReleaseItActuallyShippedIn()
    {
        var root = RepoRoot();
        root.Should().NotBeNull();

        // The wiki is a SEPARATE repository, so this guard bites where the wiki is checked out,
        // which is where the docs are written: beside the repository, where CI clones it and where
        // its absence fails, or in the worktree EQ_WIKI_DIR names (WikiClone).
        if (WikiClone.Absent()) return;
        var wiki = WikiClone.Location!;

        // Without tags every symbol reads as unreleased and the check passes having compared
        // nothing — the exact shape of green tick this guard exists to replace. A shallow CI
        // checkout has none by default.
        Git(root!, "tag", "--list", "v0.2.0-preview.*").Should().NotBeEmpty(
            "the guard compares against tags; fetch them before running it");

        var marks = new List<(string Page, string Claimed, string Symbol)>();
        var checkedMarks = 0;
        foreach (var page in Directory.GetFiles(wiki, "*.md"))
        {
            var text = File.ReadAllText(page);
            foreach (Match mark in Regex.Matches(text, MarkPattern))
            {
                // The structured spelling names the symbol in an attribute and may add the path in
                // another; the older one puts both in one string as `symbol @ path`.
                var symbol = mark.Groups["symbol"].Success
                    ? mark.Groups["symbol"].Value
                    : mark.Groups["name"].Value
                      + (mark.Groups["src"].Success ? $" @ {mark.Groups["src"].Value}" : "");
                checkedMarks++;
                // `? reason` — a mark about work that predates the tags, or that no single symbol
                // pins. Rare and VISIBLE, like every other exception list here: it says "unchecked"
                // rather than guessing a symbol that would make the test agree with itself.
                if (symbol.StartsWith('?')) continue;
                marks.Add((Path.GetFileName(page), mark.Groups["version"].Value.Trim(), symbol));
            }
        }

        // Every mark in one reading of the releases, never one search per mark (#999).
        var releases = FirstReleases.Read(root!, marks.Select(mark => mark.Symbol));
        var building = ReleaseVersion.Of(typeof(WikiVersionMarkTests).Assembly);
        var buildingReleased = Git(root!, "tag", "--list", $"v{building}").Length > 0;
        var wrong = marks
            .Select(mark => (Mark: mark, Mistake: Misclaim(mark.Claimed, releases.Of(mark.Symbol), building, buildingReleased)))
            .Where(entry => entry.Mistake is not null)
            .Select(entry => $"{entry.Mark.Page}: `{entry.Mark.Symbol}` says {entry.Mark.Claimed}, {entry.Mistake}")
            .ToList();

        // A guard that parses NOTHING passes, and that is the failure this whole file exists to
        // prevent — pointed at itself. The mark spelling changed once under exactly these feet;
        // counting what was compared is what turns that from a green tick into a red one.
        checkedMarks.Should().BeGreaterThan(0,
            $"the wiki has version marks; parsing none in {WikiClone.Describe()} means the spelling moved and this guard did not");

        // Every one of them, not the first: finding these one round trip at a time is how a docs
        // audit turns into an afternoon.
        string.Join("\n", wrong).Should().BeEmpty(
            "a version mark is the reader's answer to \"does my version have this\", and the site "
            + $"publishes it. Read from {WikiClone.Describe()}");
    }

    /// <summary>
    /// What is wrong with a mark that claims <paramref name="claimed"/>, or null when nothing is.
    /// <para>
    /// A symbol a release holds shipped in the first one that does (<paramref name="shipped"/>), and
    /// its mark names exactly that. A symbol no release holds yet is a PROMISE, and a promise can be
    /// wrong too: it names the next release, so on the release's own branch, where
    /// <paramref name="building"/> is the version no tag carries yet, it names that version, and
    /// between releases, where <paramref name="building"/> is a tag already, it names one after it.
    /// Reading only the released marks let 0.3.0-preview.1's branch pass with 72 marks promising
    /// 0.2.0-preview.81, a release Edgar chose not to cut, and every one of them would have failed
    /// only after the tag, on main.
    /// </para>
    /// </summary>
    internal static string? Misclaim(string claimed, string? shipped, string building, bool buildingReleased)
    {
        if (shipped is not null)
            return claimed == shipped ? null : $"shipped in {shipped}";
        if (ReleaseNumber.Parse(claimed) is not { } promised)
            return "which is not a release's version";
        if (ReleaseNumber.Parse(building) is not { } next)
            return null;
        if (buildingReleased)
            return promised > next ? null : $"which is released, and this is not in it: it ships after {building}";
        return claimed == building ? null : $"and it ships in {building}, the release this branch builds";
    }

    [Theory]
    // Released: the mark names the first release that holds it, whatever is being built.
    [InlineData("0.2.0-preview.16", "0.2.0-preview.16", "0.3.0-preview.1", false, true)]
    [InlineData("0.2.0-preview.15", "0.2.0-preview.16", "0.3.0-preview.1", false, false)]
    // The release's branch: an unreleased symbol ships in the version no tag carries yet.
    [InlineData("0.3.0-preview.1", null, "0.3.0-preview.1", false, true)]
    [InlineData("0.2.0-preview.81", null, "0.3.0-preview.1", false, false)]
    [InlineData("0.3.0-preview.2", null, "0.3.0-preview.1", false, false)]
    // Between releases: an unreleased symbol ships after the version the tree was last released at.
    [InlineData("0.2.0-preview.81", null, "0.2.0-preview.80", true, true)]
    [InlineData("0.3.0-preview.1", null, "0.2.0-preview.80", true, true)]
    [InlineData("0.2.0-preview.80", null, "0.2.0-preview.80", true, false)]
    [InlineData("0.2.0-preview.9", null, "0.2.0-preview.80", true, false)]
    [InlineData("1.0", null, "0.2.0-preview.80", true, false)]
    public void AMark_NamesTheReleaseItShipsIn_ReleasedOrPromised(
        string claimed, string? shipped, string building, bool buildingReleased, bool right) =>
        (Misclaim(claimed, shipped, building, buildingReleased) is null).Should().Be(right);

    /// <summary>
    /// A mark with no symbol cannot be checked, so it must not exist. Without this the guard is
    /// opt-in, and the next mark someone writes opts out by accident.
    /// </summary>
    [Fact]
    public void EveryVersionMark_SaysWhatItIsAbout()
    {
        if (WikiClone.Absent()) return;   // see above
        var wiki = WikiClone.Location!;

        var unannotated = new List<string>();
        foreach (var page in Directory.GetFiles(wiki, "*.md"))
        {
            var text = File.ReadAllText(page);
            // At the START of a line: Home.md explains the convention in prose, and an example of
            // a mark is not one.
            foreach (Match mark in Regex.Matches(text, @"(?m)^\*Since \*\*[^*]+\*\*\*(?<tail>.{0,200})"))
            {
                var tail = mark.Groups["tail"].Value;
                // Either spelling — see MarkPattern — and in BOTH the symbol is the load-bearing
                // part. The structured one keeps it in an attribute, where it is syntactically
                // optional: a mark can carry a version, satisfy the site's own reader, and name
                // nothing this guard can check. That is the opt-out this test exists to close.
                var named = tail.Contains("<!-- since:", StringComparison.Ordinal)
                    || (tail.Contains("<!-- eq:since", StringComparison.Ordinal)
                        && tail.Contains("symbol=\"", StringComparison.Ordinal));
                if (!named) unannotated.Add($"{Path.GetFileName(page)}: {mark.Value.Split('\n')[0]}");
            }
        }

        string.Join("\n", unannotated).Should().BeEmpty(
            "a mark carries the symbol it claims — `<!-- eq:since … symbol=\"Foo\" -->` — or "
            + $"nothing can check it. Read from {WikiClone.Describe()}");
    }
}
