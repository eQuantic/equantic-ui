using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>System.Text.RegularExpressions</c> crosses with .NET's answers (#1131): each case is written in C#,
/// transpiled by eqc and run on both sides, so the constructor, the statics, the members, the collections'
/// indexers, a <c>foreach</c> and LINQ over the matches, an evaluator and the refusals are the twin's, reached
/// the way a page reaches them. The seeded comparison of the twin itself is <see cref="RegexTwinTests"/>.
/// </summary>
public class RegexConformanceTests
{
    private const string Using = "using System.Text.RegularExpressions;";

    private static void Same(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Using);
    }

    /// <summary>The cases #1131 measured, where no setting of the browser's engine answers as .NET's.</summary>
    [SkippableTheory]
    [InlineData(@"\w+", "café naïve 日本 x_1")]
    [InlineData(@"\d+", "٣٤ 12 ２")]
    [InlineData(@"a\sb", "a\u00a0b a\u2003b a b")]
    [InlineData(@"x$", "ax\r\nbx\ncx")]
    [InlineData("a.b", "a\rb a\nb axb")]
    [InlineData(@"(?<n>ab)\k<n>", "abab ab")]
    [InlineData("(?i)abc", "ABC abc")]
    [InlineData(@"\Afoo", "foo foo")]
    [InlineData(@"foo\z", "foo foo")]
    [InlineData("[a-z-[aeiou]]+", "hello world")]
    [InlineData("^.$", "😀")]
    [InlineData("a|", "ba")]
    [InlineData(@"b\Z", "ab\n")]
    [InlineData(@"\bfoo\b", "foo foofoo _foo foo")]
    [InlineData(@"[\w-.]+@[\w-]+\.com", "ana.b-c@equantic-ui.com, x@y.com")]
    [InlineData("a(?#one letter)*b", "aaab b")]
    [InlineData("(?I)abc(?-i)D", "ABCD abcd")]
    public void AMeasuredCase_MatchesWhereDotNetMatches(string pattern, string input) =>
        Same($"""
            return string.Join(" ", Regex.Matches({Literal(input)}, {Literal(pattern)}, RegexOptions.Multiline)
                .Select(m => m.Index + ":" + m.Length));
            """);

    [SkippableFact]
    public void TheCase_FoldsAsDotNetFoldsIt() =>
        Same("""
            var options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            return Regex.Matches("\u212a k K", "k", options).Count + "|" + Regex.Matches("I ı İ i", "i", options).Count
                + "|" + Regex.IsMatch("A", "[^a]", RegexOptions.IgnoreCase) + "|" + Regex.IsMatch("aB", "a(?i)b");
            """);

    /// <summary>A class that stands alone takes in no case peer, where one in brackets does: under ECMAScript the Kelvin
    /// sign is no word character for having <c>k</c> as its lower case, and <c>k</c> is no <c>\W</c> for it.</summary>
    [SkippableTheory]
    [InlineData(@"\w")]
    [InlineData(@"\W")]
    [InlineData(@"[\w]")]
    [InlineData(@"[\W]")]
    [InlineData(@"[^\w]")]
    public void AClassUnderEcmaScriptAndIgnoreCase_HoldsWhatDotNetsHolds(string pattern) =>
        Same($"""
            return string.Join(" ", Regex.Matches("k K \u212a i I \u0130 \u0131 é", {Literal(pattern)},
                RegexOptions.ECMAScript | RegexOptions.IgnoreCase).Select(m => m.Index));
            """);

    /// <summary>Under ECMAScript a backreference to the whole match, which is not closed while it is matched, reads as
    /// nothing. The browser's <c>\0</c>, which it was written as, is the character NUL.</summary>
    [SkippableTheory]
    [InlineData(@"\k<0>")]
    [InlineData(@"\<0>")]
    [InlineData(@"\k'0'a")]
    [InlineData(@"(a\k<0>)+")]
    public void ABackreferenceToTheWholeMatch_ReadsAsNothing(string pattern) =>
        Same($"""
            return string.Join(" ", Regex.Matches("a\0aa", {Literal(pattern)}, RegexOptions.ECMAScript)
                .Select(m => m.Index + ":" + m.Length));
            """);

    /// <summary>.NET's first reading of a pattern closes <c>[a-[](]]</c> at its first <c>]</c> and counts the <c>(</c> that
    /// follows, and its second reads the whole class. The group it counted has a number and never matches.</summary>
    [SkippableTheory]
    [InlineData(@"[a-[](]](?<n>x)")]
    [InlineData(@"[a-[](]](x)\1")]
    [InlineData(@"[a-[](b)]](?<n>x)(y)")]
    [InlineData(@"[a-[](?<q>]](?<n>x)(y)")]
    [InlineData(@"[a-[](?<5>]](?<n>x)(y)")]
    [InlineData(@"[a-z-[](]](?<n>x)(y)")]
    public void AGroupOnlyTheFirstReadingCounts_HasItsNumberAndNeverMatches(string pattern) =>
        Same($"""
            var regex = new Regex({Literal(pattern)});
            return string.Join(",", regex.GetGroupNames()) + "|" + string.Join(",", regex.GetGroupNumbers()) + "|"
                + string.Join(" ", regex.Matches("axxy axy (xy").Select(m => m.Index + ":" + m.Length + "("
                    + string.Join(",", m.Groups.Values.Select(g => g.Name + (g.Success ? g.Index : -1))) + ")"))
                + "|" + regex.Replace("axxy axy", "[$1$2]");
            """);

    [SkippableFact]
    public void TheGroups_AreNumberedAsDotNetNumbersThem() =>
        Same("""
            var match = new Regex("(?<x>a)(b)(?<y>c)(d)").Match("abcd");
            var named = new Regex("(?<x>a)(b)(?<y>c)(d)");
            return match.Groups[1].Value + match.Groups[3].Value + match.Groups["y"].Value + match.Groups.Count
                + "|" + string.Join(",", named.GetGroupNames()) + "|" + string.Join(",", named.GetGroupNumbers())
                + "|" + named.GroupNumberFromName("y") + named.GroupNameFromNumber(2)
                + "|" + match.Groups["nope"].Success + match.Groups[9].Value.Length
                + "|" + match.Groups["01"].Success + Regex.Match("ab", "(a)(b)").Groups["02"].Value;
            """);

    [SkippableFact]
    public void AMatch_WalksToTheNextAsDotNetDoes() =>
        Same("""
            var parts = new List<string>();
            for (var match = Regex.Match("a1b22c333", @"\d*"); match.Success; match = match.NextMatch())
                parts.Add(match.Index + ":" + match.Value);
            var failed = Regex.Match("x", "a");
            return string.Join(" ", parts) + "|" + failed.Success + failed.Index + failed.Value.Length + failed.Groups.Count
                + "|" + new Regex("^ab$").Match("xxabyy", 2, 2).Index + new Regex("^ab").Match("xxabyy", 2).Success
                + "|" + new Regex("(?<=x)ab").IsMatch("xxabyy", 2);
            """);

    [SkippableFact]
    public void TheMatches_AreWalkedByForeachByLinqAndByIndex() =>
        Same("""
            var matches = Regex.Matches("one two three", @"\w+");
            var walked = "";
            foreach (Match match in matches) walked += match.Value[0];
            return walked + "|" + matches.Count + "|" + matches[1].Value + "|" + matches.Last().Index
                + "|" + string.Join(",", matches.Where(m => m.Length > 3).Select(m => m.Value))
                + "|" + Regex.Count("aaa", "a*");
            """);

    /// <summary>A match is asked for by its type: the runtime's class carries a name of its own, since <c>Group</c> is the
    /// vocabulary's, and a type test writes that one.</summary>
    [SkippableFact]
    public void AMatchHeldAsAnObject_IsToldByItsType() =>
        Same("""
            var match = Regex.Match("a1", @"(\d)");
            var held = new object[] { match, match.Groups[1], "text", new Regex("b"), Regex.Matches("aa", "a") };
            var told = "";
            foreach (var one in held)
                told += one switch
                {
                    Match found => "match " + found.Value,
                    Group group => "group " + group.Value,
                    Regex pattern => "regex " + pattern,
                    MatchCollection all => "matches " + all.Count,
                    _ => "other",
                } + ",";
            return told + "|" + (held[2] is Match) + (held[0] is Group) + "|" + ((held[1] as Match) == null)
                + "|" + ((Match)held[0]).Index
                + "|" + string.Join(",", Regex.Matches("a1b2", @"\d").OfType<Match>().Select(m => m.Value))
                + "|" + string.Join(",", Regex.Matches("a1b2", @"\d").Cast<Match>().Select(m => m.Index))
                + "|" + string.Join(",", Regex.Match("a1b2", @"([a-z])(\d)").Groups.OfType<Group>().Select(g => g.Value))
                + "|" + string.Join(",", Regex.Match("a1b2", @"([a-z])(\d)").Groups.Cast<Group>().Select(g => g.Index))
                + "|" + held.OfType<Group>().Count() + held.OfType<Regex>().Count();
            """);

    [SkippableFact]
    public void AMethodGroupAndAGuardedRead_AnswerAsTheCallDoes() =>
        Same("""
            var digits = new Regex(@"\d");
            Regex none = null;
            Match missing = null;
            var words = new[] { "a1", "b.", "2" };
            return words.Count(digits.IsMatch) + words.First(digits.IsMatch) + "|" + string.Join(",", words.Select(Regex.Escape))
                + "|" + digits?.Replace("a1", m => m.Value + "!") + "|" + (none?.IsMatch("1") ?? false)
                + "|" + digits.Match("a1")?.Groups[0].Value + "|" + (missing?.Groups["x"].Value ?? "none");
            """);

    [SkippableFact]
    public void AReplacement_IsReadByDotNetsRules() =>
        Same("""
            return Regex.Replace("John Smith", @"(\w+) (\w+)", "$2, $1")
                + "|" + Regex.Replace("ab", "(a)(x)?(b)?", "[$+]")
                + "|" + Regex.Replace("ab", "(a)", "[$10]") + Regex.Replace("ab", "(a)", "[$10]", RegexOptions.ECMAScript)
                + "|" + Regex.Replace("ab", "(a)", "[${nope}]") + Regex.Replace("xay", "a", "[$_|$`|$']")
                + "|" + new Regex("a").Replace("aaaa", "b", 2, 1)
                + "|" + Regex.Replace("a1b2", @"\d", m => (int.Parse(m.Value) * 2).ToString())
                + "|" + new Regex("a").Replace("abc", m => null)
                + "|" + Regex.Match("ab", "(a)(b)").Result("$2$1");
            """);

    [SkippableFact]
    public void SplitEscapeAndUnescape_AnswerAsDotNets() =>
        Same("""
            return string.Join(",", Regex.Split("a1b22c", @"(\d)(\d)?")) + "|" + string.Join(",", Regex.Split("abc", ""))
                + "|" + string.Join(",", new Regex(",").Split("a,b,c,d", 3)) + "|" + string.Join(",", new Regex("a").Split("abc", 0))
                + "|" + Regex.Escape("a.b*c+d?e|f{g}h[i]j(k)l^m$n#o p\tq\nr\\s")
                + "|" + Regex.Unescape(@"a\.b\tc\x41\u0042\101\n");
            """);

    private static string Refused(string call) =>
        $"try {{ var refused = {call}; return \"no\"; }} "
        + "catch (ArgumentNullException e) { return \"null: \" + e.Message; } "
        + "catch (ArgumentOutOfRangeException e) { return \"range: \" + e.Message; } "
        + "catch (ArgumentException e) { return \"argument: \" + e.Message; } "
        + "catch (NotSupportedException e) { return \"not supported: \" + e.Message; }";

    /// <summary>Each refusal is .NET's: a pattern .NET cannot parse, at its offset, an argument out of range, a
    /// null, and an option .NET refuses.</summary>
    [SkippableTheory]
    [InlineData("new Regex(\"[\")")]
    [InlineData("new Regex(\"(\")")]
    [InlineData("new Regex(\")\")")]
    [InlineData("new Regex(\"*a\")")]
    [InlineData("new Regex(\"a**\")")]
    [InlineData("new Regex(\"[z-a]\")")]
    [InlineData("new Regex(@\"\\1\")")]
    [InlineData("new Regex(@\"\\q\")")]
    [InlineData("new Regex(@\"\\x4\")")]
    [InlineData("new Regex(\"a{2,1}\")")]
    [InlineData("new Regex(@\"\\k<nope>\")")]
    [InlineData("new Regex(@\"\\p{Nope}\")")]
    [InlineData("new Regex(\"a(?\")")]
    [InlineData("new Regex(\"a\", (RegexOptions)4096)")]
    [InlineData("new Regex(\"a\", RegexOptions.ECMAScript | RegexOptions.Singleline)")]
    [InlineData("new Regex(\"(?=a)b\", RegexOptions.NonBacktracking)")]
    [InlineData("new Regex(\"(?<!a)b\", RegexOptions.NonBacktracking)")]
    [InlineData("new Regex(\"(?>a+)b\", RegexOptions.NonBacktracking)")]
    [InlineData("new Regex(@\"(a)(?=b)\\1\", RegexOptions.NonBacktracking)")]
    [InlineData("new Regex(@\"a+\\b|(?!)\", RegexOptions.NonBacktracking).Match(\"b aa\").Index")]
    [InlineData("new Regex(\"a\", RegexOptions.NonBacktracking | RegexOptions.RightToLeft)")]
    [InlineData("new Regex((string)null)")]
    [InlineData("new Regex(\"a\").IsMatch(\"abc\", 4)")]
    [InlineData("new Regex(\"a\").Match(\"abc\", 1, 5)")]
    [InlineData("new Regex(\"a\").Replace(\"abc\", \"x\", -2)")]
    [InlineData("new Regex(\"a\").Split(\"abc\", -1)")]
    [InlineData("Regex.Matches(\"a\", \"a\")[5]")]
    [InlineData("Regex.Match(\"x\", \"a\").Result(\"$0\")")]
    [InlineData("Regex.Escape(null)")]
    [InlineData("Regex.Unescape(@\"\\q\")")]
    public void ARefusal_IsDotNets(string call) => Same(Refused(call));

    private static string Literal(string text) =>
        "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
}
