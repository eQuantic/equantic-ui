using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Two wiki branches that each add an entry to the Upgrading pages, under the next release's heading,
/// merge without a conflict (#2401).
/// <para>
/// Every pull request that breaks a contract adds its entry to Upgrading, in English and in Portuguese,
/// under the one heading of the next release, so any two open at once conflicted there as soon as the
/// first one's wiki branch reached master. The merge queue's checkout then refused the second one's
/// branch and the wiki guards failed, and every other time a session merged master into its wiki branch
/// by hand. It was the ledger's shape before #892, an append-only list everyone writes at its end.
/// </para>
/// <para>
/// The ledger became a file per entry, because a merge GitHub performs reads no attribute. Nothing
/// merges the wiki on GitHub: the sessions and the queue's checkout merge it with git, which reads the
/// wiki's <c>.gitattributes</c>, and that file marks the Upgrading pages <c>merge=union</c>. Replayed
/// over the 96 times a merge of the wiki's history conflicted on one of these pages within one release,
/// a union in the <c>diff3</c> conflict style wrote what the person wrote, or the same lines with the
/// entries in another order, 76 times; the rest were a line both sides had edited, kept twice, text the
/// person added while resolving, or blank lines alone. In git's default style the union shares the blank
/// line two entries end with, and 61 of those put one entry's heading against the other's last line. So
/// the queue's checkout merges in the <c>diff3</c> style, the working agreement says to merge the wiki
/// that way, and <see cref="UpgradingPage"/> fails on each shape a union leaves that nobody wrote.
/// </para>
/// </summary>
public class WikiUpgradingPagesTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The release every merge below adds to, written above the wiki's own (#3091): what the next release's
    /// section holds changes by the day, and a test that read it went red on the first entry with no
    /// <c>###</c> section, for a page nobody had written wrong.
    /// </summary>
    private const string NextRelease = "9.0.0-preview.1";

    /// <summary>An entry that breaks nothing, which is a bullet alone.</summary>
    private const string Bullet = "- **An earlier change:** what got simpler with it.";

    /// <summary>A release that holds an entry with a break: its bullet and its section stand apart.</summary>
    private static string WithABreak(string page) => WithRelease(page, simpler =>
        [simpler, Bullet, "", "### An earlier break", "", "Code met an error, and this is what to write."]);

    [Fact]
    public void EveryUpgradingPage_InEveryLanguage_HoldsEachReleaseOnce_AndNothingAMergeLeft()
    {
        if (WikiClone.Absent()) return;
        var copies = WikiClone.Copies("Upgrading");

        copies.Select(copy => copy.Language).Should().Contain(["English", "pt-BR"],
            "Upgrading is written in English and in Portuguese, read from {0}", WikiClone.Describe());
        copies.SelectMany(copy => UpgradingPage.Offences(File.ReadAllText(copy.Path))
                .Select(offence => $"{Path.GetRelativePath(WikiClone.Location!, copy.Path)}: {offence}"))
            .Should().BeEmpty("a merge of the wiki left what nobody wrote, read from {0}", WikiClone.Describe());
    }

    [Fact]
    public void EveryUpgradingPage_InEveryLanguage_MergesWithTheUnionDriver()
    {
        if (WikiClone.Absent()) return;
        var wiki = WikiClone.Location!;
        var paths = WikiClone.Copies("Upgrading").Select(copy => Relative(wiki, copy.Path)).ToList();

        var (exitCode, output, error) = ChildProcess.Git(["-C", wiki, "check-attr", "merge", "--", .. paths], Deadline);

        exitCode.Should().Be(0, error);
        output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Should().Equal(paths.Select(path => $"{path}: merge: union"),
                "the wiki's .gitattributes marks every copy of Upgrading merge=union, read from {0}", WikiClone.Describe());
    }

    [Fact]
    public void TwoBranches_ThatEachAddAnEntryUnderTheNextRelease_MergeWithoutAConflict_EachEntryWhole()
    {
        if (WikiClone.Absent()) return;
        var root = Seeded(out var pages, WithABreak);
        try
        {
            Branch(root, "first", pages, "First");
            Branch(root, "second", pages, "Second");

            Git(root, "checkout", "--quiet", "first");
            var (exitCode, _, error) = Merge(root, "diff3", "second");

            exitCode.Should().Be(0, $"the union driver merges the two entries: {error}");
            foreach (var (path, text) in pages)
            {
                var merged = Read(root, path);
                merged.Should().Be(WithEntry(WithEntry(text, "First"), "Second"),
                    $"{path} holds the first branch's entries and then the second's, each whole");
                UpgradingPage.Offences(merged).Should().BeEmpty($"{path} holds nothing nobody wrote");
            }
        }
        finally
        {
            Remove(root);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TwoBranches_ThatEachAddTheFirstBreakOfARelease_MergeWithoutAConflict_AndTheGuardNamesTheBulletThatMoved(bool holdsABullet)
    {
        if (WikiClone.Absent()) return;
        // The page the day after a release, with nothing under its "What got simpler" line yet, and the page
        // while every entry of the release is a bullet alone. No ### section stands between the end of the list
        // and the end of the release, so each entry's bullet and section are written at one place, and git's
        // merge today keeps the first entry's both before the second's: the second bullet lands under the first
        // entry's text. Once a release holds a ### section the two places are apart. Whichever way a git aligns
        // the two, the page is never wrong in silence: it holds both entries in order, or the guard names the
        // bullet.
        var root = Seeded(out var pages, page => WithRelease(page, simpler => holdsABullet ? [simpler, Bullet] : [simpler]));
        try
        {
            Branch(root, "first", pages, "First");
            Branch(root, "second", pages, "Second");

            Git(root, "checkout", "--quiet", "first");
            var (exitCode, _, error) = Merge(root, "diff3", "second");

            exitCode.Should().Be(0, $"the union driver conflicts on nothing: {error}");
            foreach (var (path, text) in pages)
            {
                var merged = Read(root, path);
                if (merged == WithEntry(WithEntry(text, "First"), "Second")) continue;
                UpgradingPage.Offences(merged).Should().ContainSingle(
                        $"{path}: the second entry's bullet moved under the first entry's text, and the guard says so")
                    .Which.Should().Contain("`- **Second's change:** what got simpler with it.` stands right under `First's code");
            }
        }
        finally
        {
            Remove(root);
        }
    }

    [Fact]
    public void InGitsDefaultConflictStyle_TheUnionSharesTheBlankLine_AndTheGuardSaysWhere()
    {
        if (WikiClone.Absent()) return;
        var root = Seeded(out var pages, WithABreak);
        try
        {
            Branch(root, "first", pages, "First");
            Branch(root, "second", pages, "Second");

            Git(root, "checkout", "--quiet", "first");
            var (exitCode, _, error) = Merge(root, "merge", "second");

            exitCode.Should().Be(0, $"the union driver never conflicts: {error}");
            foreach (var (path, _) in pages)
                UpgradingPage.Offences(Read(root, path)).Should()
                    .Contain(offence => offence.Contains("`### Second's break` has text right above it"),
                        $"{path}: the second entry's heading meets the first one's last line, the trace of the default style")
                    .And.OnlyContain(offence => offence.Contains("has text right above it"),
                        "the default style loses a blank line and nothing else");
        }
        finally
        {
            Remove(root);
        }
    }

    [Fact]
    public void TwoBranches_ThatEachAddTheReleasesHeading_MergeIntoADuplicate_TheGuardRefuses()
    {
        if (WikiClone.Absent()) return;
        var root = Seeded(out var pages);
        try
        {
            foreach (var name in new[] { "first", "second" })
            {
                Git(root, "checkout", "--quiet", "-b", name, "base");
                foreach (var (path, text) in pages)
                    Write(root, path, WithRelease(text, _ => [$"- **{name}'s change.**"]));
                Commit(root, $"{name} adds the release's heading");
            }

            Git(root, "checkout", "--quiet", "first");
            var (exitCode, _, error) = Merge(root, "diff3", "second");

            exitCode.Should().Be(0, $"the union keeps both headings and conflicts on nothing: {error}");
            foreach (var (path, _) in pages)
                UpgradingPage.Offences(Read(root, path)).Should().Contain(offence => offence.Contains(NextRelease)
                        && offence.Contains("is the heading of line"),
                    $"{path}: two branches that each wrote the heading leave it twice, and the guard says so");
        }
        finally
        {
            Remove(root);
        }
    }

    [Fact]
    public void AWholePage_HoldsNothingAMergeLeft() =>
        UpgradingPage.Offences("""
            # Upgrading

            Text, with an issue wrapped to the start of a line
            #863). Not a heading.

            ## To 0.3.0-preview.2

            **What got simpler.**
            - **One:** a bullet.

            ### A break

            **Nothing breaks.** An entry's own opening.

            ```bash
            ## a comment in a script, not a heading
            ### nor this
            ```

            **Migration:** what to write. Code that met it:
            - wrote one thing;
              and went on writing;
            - wrote another.

            **Migration:**
            - a step under a bold introduction.

            ### Another break

            **Nothing breaks.** Another entry's, in the same release.

            - A list item with its code:

              ```csharp
              var shown = true;
              ```

            ~~~bash
            ## a comment in a fence of tildes
            ~~~

            ## To 0.3.0-preview.1

            **What got simpler.** A paragraph, the older shape.

            ### A break

            ## Before that
            """).Should().BeEmpty();

    [Theory]
    [InlineData("## To 0.3.0-preview.2\n\n## To 0.3.0-preview.1\n\n## To 0.3.0-preview.2\n", 5, "is the heading of line 1 again")]
    [InlineData("## To 0.2.0-preview.80\n\n## To 0.3.0-preview.1\n", 3, "and the releases go newest first")]
    [InlineData("## To 0.2.0-preview.9\n\n## To 0.2.0-preview.10\n", 3, "and the releases go newest first")]
    [InlineData("## To 0.3.0-preview.2\n\n### A break\n\ntext.\n\n### A break\n", 7, "is in this release's section already, at line 3")]
    [InlineData("## To 0.3.0-preview.2\n\n**What got simpler.** One.\n\n**What got simpler.** One, and two.\n", 5, "`**What got simpler.**` is in this release's section already")]
    [InlineData("## To 0.3.0-preview.2\n\n### A break\n\ntext.\n### Another\n", 6, "has text right above it")]
    [InlineData("## To 0.3.0-preview.2\n\n**What got simpler.**\n- **One.**\n\n### A break\n\nIts text.\n- **Two.**\n", 9, "stands right under `Its text.`")]
    public void WhatAMergeLeaves_IsFound_AtItsLine(string page, int line, string said) =>
        UpgradingPage.Offences(page).Should().ContainSingle().Which.Should().StartWith($"line {line}: ").And.Contain(said);

    /// <summary>A repository holding the wiki's <c>.gitattributes</c> and every copy of Upgrading as the
    /// wiki has them, each through <paramref name="shape"/> when one is given, committed on a branch named
    /// <c>base</c>. Nothing is left behind when it fails.</summary>
    private static string Seeded(out List<(string Path, string Text)> pages, Func<string, string>? shape = null)
    {
        var wiki = WikiClone.Location!;
        var attributes = Path.Combine(wiki, ".gitattributes");
        File.Exists(attributes).Should().BeTrue(
            "the wiki's .gitattributes marks the Upgrading pages merge=union, read from {0}", WikiClone.Describe());

        var root = Directory.CreateTempSubdirectory("eq-upgrading-").FullName;
        try
        {
            Git(root, "init", "--quiet");
            Git(root, "checkout", "--quiet", "-b", "base");
            Write(root, ".gitattributes", Normal(File.ReadAllText(attributes)));
            pages = WikiClone.Copies("Upgrading")
                .Select(copy => (Path: Relative(wiki, copy.Path), Text: (shape ?? (text => text))(Normal(File.ReadAllText(copy.Path)))))
                .ToList();
            foreach (var (path, text) in pages) Write(root, path, text);
            Commit(root, "the wiki's Upgrading pages");
            return root;
        }
        catch
        {
            Remove(root);
            throw;
        }
    }

    /// <summary>A branch from <c>base</c> that adds <paramref name="name"/>'s entry to every page.</summary>
    private static void Branch(string root, string branch, List<(string Path, string Text)> pages, string name)
    {
        Git(root, "checkout", "--quiet", "-b", branch, "base");
        foreach (var (path, text) in pages) Write(root, path, WithEntry(text, name));
        Commit(root, $"{name}'s entry");
    }

    /// <summary>
    /// <paramref name="page"/> with an entry added the way a pull request adds one, in the newest release's
    /// section: a bullet at the end of the list its "What got simpler" line opens, right under that line
    /// when the list is empty, and a subsection at the end of the section, after its last line of text and
    /// before the rule that closes it, or the next release's heading when there is no rule.
    /// </summary>
    private static string WithEntry(string page, string name)
    {
        var lines = page.Split('\n').ToList();
        var heading = lines.FindIndex(line => line.StartsWith("## ", StringComparison.Ordinal));
        heading.Should().BeGreaterThan(-1, "an Upgrading page has a release's heading");
        var next = lines.FindIndex(heading + 1, line => line.StartsWith("## ", StringComparison.Ordinal)) is var found and > -1
            ? found
            : lines.Count;
        var rule = lines.FindLastIndex(next - 1, next - heading, line => line == "---");
        var close = rule > heading ? rule : next;
        var last = lines.FindLastIndex(close - 1, close - heading, line => line.Trim().Length > 0);
        lines.InsertRange(last + 1, ["", $"### {name}'s break", "", $"{name}'s code meets an error, and this is what to write."]);

        var simpler = lines.FindIndex(heading, last + 1 - heading, Simpler);
        simpler.Should().BeGreaterThan(heading, "the newest release's section opens with its \"What got simpler\" line");
        var end = lines.FindIndex(simpler + 1, last + 1 - simpler, line => line.Trim().Length == 0);
        lines.Insert(end > simpler ? end : last + 1, $"- **{name}'s change:** what got simpler with it.");
        return string.Join('\n', lines);
    }

    /// <summary>
    /// <paramref name="page"/> with <see cref="NextRelease"/>'s section above its newest, holding what
    /// <paramref name="body"/> writes from the page's own "What got simpler" line.
    /// </summary>
    private static string WithRelease(string page, Func<string, IEnumerable<string>> body)
    {
        var lines = page.Split('\n').ToList();
        var heading = lines.FindIndex(line => line.StartsWith("## ", StringComparison.Ordinal));
        var word = lines[heading]["## ".Length..].Split(' ')[0];
        var simpler = lines.FindIndex(heading, Simpler);
        simpler.Should().BeGreaterThan(heading, "the newest release's section has its \"What got simpler\" line");
        lines.InsertRange(heading, [$"## {word} {NextRelease}", "", .. body(lines[simpler]), "", "---", ""]);
        return string.Join('\n', lines);
    }

    /// <summary>The line that opens a release's list of what got simpler, in any language: bold words
    /// ending in a full stop, alone on their line.</summary>
    private static bool Simpler(string line) =>
        line.StartsWith("**", StringComparison.Ordinal) && line.EndsWith(".**", StringComparison.Ordinal);

    private static (int ExitCode, string Output, string Error) Merge(string root, string style, string branch) =>
        ChildProcess.Git(
            ["-c", $"merge.conflictStyle={style}", .. Isolated, .. Identity,
                "merge", "--no-edit", "--no-verify", branch],
            Deadline, root);

    private static void Commit(string root, string message)
    {
        Git(root, "add", "--all");
        Git(root, [.. Identity, "commit", "--quiet", "--no-verify", "--message", message]);
    }

    /// <summary>What every git call in the scratch repository runs with, whatever the host's configuration says:
    /// no line-ending conversion, and no hooks, which a global <c>core.hooksPath</c> would otherwise run on a
    /// checkout.</summary>
    private static readonly string[] Isolated = ["-c", "core.autocrlf=false", "-c", "core.hooksPath=no-hooks"];

    private static readonly string[] Identity =
        ["-c", "user.name=Upgrading", "-c", "user.email=upgrading@example.invalid", "-c", "commit.gpgsign=false"];

    private static void Git(string root, params string[] arguments)
    {
        var (exitCode, _, error) = ChildProcess.Git([.. Isolated, .. arguments], Deadline, root);
        exitCode.Should().Be(0, $"git {string.Join(' ', arguments)}: {error}");
    }

    /// <summary>A path of the wiki as git names it, with forward slashes on every host.</summary>
    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    private static string Normal(string text) => text.ReplaceLineEndings("\n");

    private static string Read(string root, string path) => Normal(File.ReadAllText(Path.Combine([root, .. path.Split('/')])));

    private static void Write(string root, string path, string text)
    {
        var file = Path.Combine([root, .. path.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>git writes its objects read-only, which Windows refuses to delete.</summary>
    private static void Remove(string root)
    {
        if (!Directory.Exists(root)) return;
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(root, recursive: true);
    }
}
