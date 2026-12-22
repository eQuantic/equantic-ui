using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A version mark of the wiki covers the section it opens, so it is the first thing under that section's
/// heading, and the only mark there, in every language a page is written in (#2619).
/// <para>
/// The documentation site gives a whole section to the LAST mark in it, wherever in the section it sits, and
/// tells a reader pinned to an older release that the section is not in theirs. A mark written halfway down,
/// above the one paragraph that is new, therefore marked the older paragraphs over it too: the canvas's
/// cancel, new in 0.3.0-preview.2, was read as the release of everything the page says of <c>Canvas</c>, which
/// ships since 0.2.0-preview.46. Sixty-three marks sat that way, in each of the five languages, before this
/// guard read them.
/// </para>
/// <para>
/// <see cref="WikiVersionMarkTests"/> holds what a mark says; this holds where it says it.
/// </para>
/// </summary>
public class WikiMarkPlaceTests
{
    /// <summary>A mark as the site reads it: the comment, whose words are the same in every language, where the
    /// italic line beside it is not. Both spellings the wiki has used, as in <see cref="WikiVersionMarkTests"/>.</summary>
    private static readonly Regex Mark = new(@"<!--\s*(?:eq:since|since:)\s+(?<said>.+?)\s*-->");

    /// <summary>What stands before a mark's comment on its line when nothing else does: its italic line, in any
    /// language, or nothing.</summary>
    private static readonly Regex ItalicLine = new(@"^\s*(?:\*\w+ \*\*[^*]+\*\*\*\s*)?$");

    private static readonly Regex Heading = new(@"^(?<level>#{1,6})\s+(?<text>.*?)\s*$");

    private static readonly Regex Fence = new(@"^\s*(?<fence>`{3,}|~{3,})(?<info>.*)$");

    [Fact]
    public void EveryVersionMark_OpensItsSection_AndIsTheOnlyOneThere()
    {
        // The wiki is a separate repository: see WikiClone for where it is read from and where its absence fails.
        if (WikiClone.Absent()) return;

        var pages = Pages(WikiClone.Location!);
        var marks = 0;
        var misplaced = new List<string>();
        foreach (var page in pages)
        {
            var found = Read(File.ReadAllLines(page));
            marks += found.Marks;
            misplaced.AddRange(found.Misplaced.Select(entry =>
                $"{Path.GetRelativePath(WikiClone.Location!, page)}:{entry}"));
        }

        // A guard that reads no mark passes, and so does one that reads the English pages alone.
        marks.Should().BeGreaterThan(0, $"the wiki has version marks; none in {WikiClone.Describe()} means the spelling moved");
        pages.Select(page => Path.GetDirectoryName(page)).Distinct().Should().HaveCountGreaterThan(1,
            $"the wiki reads in more than one language, and only one was read from {WikiClone.Describe()}");

        string.Join("\n", misplaced).Should().BeEmpty(
            "the site gives a section to the last mark in it, wherever that mark sits, so a reader on an older release "
            + "is told that the text over it is not in theirs. A mark goes on the line under its heading, and what a later "
            + $"release adds is a subsection of its own, with its own mark (Home, 'For contributors'). Read from {WikiClone.Describe()}");
    }

    [Fact]
    public void AMark_UnderItsHeading_IsWhereItBelongs() => Misplaced("""
        # A page

        ## A section

        *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="A" -->

        What it does.

        ### What came later
        *Desde **0.2.0-preview.2***  <!-- eq:since 0.2.0-preview.2 symbol="B" -->

        More of it.
        """).Should().BeEmpty();

    [Fact]
    public void AMark_BeforeAnySection_CoversThePage_WhateverStandsOverIt() => Misplaced("""
        # A page

        What the page is about.

        *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="A" -->

        ## A section

        What it does.
        """).Should().BeEmpty();

    [Fact]
    public void AMark_UnderOlderText_IsNamedWithItsLineAndHeading() => Misplaced("""
        # A page

        ## A section

        What it does.

        *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="A" -->
        """).Should().ContainSingle().Which.Should().StartWith("7: ").And.Contain("\"A section\"").And.Contain("line 5");

    /// <summary>The older sentence and the mark share a line, and the site reads the mark as the whole section's.</summary>
    [Fact]
    public void AMark_AfterTextOnItsOwnLine_IsNamed() => Misplaced("""
        # A page

        ## A section

        - **Masks** format what is typed. *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="A" -->
        - An older one.
        """).Should().ContainSingle().Which.Should().StartWith("5: ").And.Contain("\"A section\"").And.Contain("line 5");

    /// <summary>The site gives a mark on a heading's own line to the section BEFORE that heading.</summary>
    [Fact]
    public void AMark_OnItsHeadingsLine_IsNamed() => Misplaced("""
        # A page

        ## An older section

        What it does.

        ## A section  <!-- eq:since 0.2.0-preview.1 symbol="A" -->

        What it does.
        """).Should().ContainSingle().Which.Should().StartWith("7: ").And.Contain("the heading \"A section\"");

    [Fact]
    public void AMark_WhoseSymbolHoldsAnAngleBracket_IsRead() => Misplaced("""
        # A page

        ## A section

        What it does.

        *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="static A Map<TPage>(int x) => new(" src="src" -->
        """).Should().ContainSingle().Which.Should().Contain("Map<TPage>(int x) => new(");

    [Fact]
    public void ASecondMark_IsNamed_WhereverItSits() => Misplaced("""
        # A page

        *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="A" -->

        *Since **0.2.0-preview.2***  <!-- eq:since 0.2.0-preview.2 symbol="B" -->

        ## A section

        *Since **0.2.0-preview.3***  <!-- eq:since 0.2.0-preview.3 symbol="C" -->
        *Since **0.2.0-preview.4***  <!-- eq:since 0.2.0-preview.4 symbol="D" -->
        """).Should().HaveCount(2)
        .And.Contain(entry => entry.StartsWith("5: ") && entry.Contains("the page") && entry.Contains("line 3"))
        .And.Contain(entry => entry.StartsWith("10: ") && entry.Contains("\"A section\"") && entry.Contains("line 9"));

    [Fact]
    public void WhatAFenceHolds_IsNeitherAMarkNorAHeading() => Misplaced("""
        # A page

        ## A section

        *Since **0.2.0-preview.1***  <!-- eq:since 0.2.0-preview.1 symbol="A" -->

        How a mark is written:

        ````markdown
        ```bash
        # a comment
        ```
        *Since **0.2.0-preview.2***  <!-- eq:since 0.2.0-preview.2 symbol="B" -->
        ````

        ~~~text
        ```
        *Since **0.2.0-preview.3***  <!-- eq:since 0.2.0-preview.3 symbol="C" -->
        ~~~
        """).Should().BeEmpty();

    private static IReadOnlyList<string> Misplaced(string page) => Read(page.Split('\n')).Misplaced;

    /// <summary>Every page of the wiki, the English ones at its root and each language's under <c>locale/</c>.</summary>
    private static IReadOnlyList<string> Pages(string wiki)
    {
        var locale = Path.Combine(wiki, "locale");
        return Directory.GetFiles(wiki, "*.md")
            .Concat(Directory.Exists(locale) ? Directory.GetFiles(locale, "*.md", SearchOption.AllDirectories) : [])
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// How many marks <paramref name="lines"/> hold, and each one that does not open its section, by its line. The page
    /// itself, over its first section, is a section whose mark may follow the page's own words: it covers them all.
    /// </summary>
    private static (int Marks, IReadOnlyList<string> Misplaced) Read(string[] lines)
    {
        var marks = 0;
        var misplaced = new List<string>();
        var titled = false;
        string? section = null, fence = null;
        int? earlierMark = null, textOver = null;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (Fence.Match(line) is { Success: true } edge)
            {
                var ticks = edge.Groups["fence"].Value;
                if (fence is null) fence = ticks;
                else if (ticks[0] == fence[0] && ticks.Length >= fence.Length && edge.Groups["info"].Value.Trim().Length == 0) fence = null;
                textOver ??= i + 1;
                continue;
            }
            if (fence is not null || string.IsNullOrWhiteSpace(line)) continue;

            if (Heading.Match(line) is { Success: true } heading)
            {
                var name = Mark.Replace(heading.Groups["text"].Value, "").TrimEnd();
                // The page's title opens the page, not a section of it. A second `#` is a section, as the site reads it.
                if (titled || heading.Groups["level"].Length > 1) section = name;
                titled |= heading.Groups["level"].Length == 1;
                earlierMark = textOver = null;
                if (Mark.Match(line) is { Success: true } beside)
                {
                    marks++;
                    misplaced.Add($"{i + 1}: `{beside.Groups["said"].Value}` is on the line of the heading \"{name}\", and goes under it");
                }
                continue;
            }
            if (Mark.Match(line) is not { Success: true } mark)
            {
                textOver ??= i + 1;
                continue;
            }

            marks++;
            if (!ItalicLine.IsMatch(line[..mark.Index])) textOver ??= i + 1;
            var where = section is null ? "the page" : $"the section \"{section}\"";
            if (earlierMark is { } earlier)
                misplaced.Add($"{i + 1}: `{mark.Groups["said"].Value}` is a second mark in {where}, after the one on line {earlier}");
            else if (section is not null && textOver is { } text)
                misplaced.Add($"{i + 1}: `{mark.Groups["said"].Value}` sits in {where} under text of its own, which starts on line {text}");
            earlierMark ??= i + 1;
        }
        return (marks, misplaced);
    }
}
