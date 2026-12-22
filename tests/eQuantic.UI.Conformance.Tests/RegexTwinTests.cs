using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The runtime's twin of <c>Regex</c> (#1131) against .NET's, over seeded patterns and seeded texts. The patterns
/// are written from the constructs the twin reads (letters, classes and their subtractions, the categories, the
/// anchors, every kind of group, alternations, greedy and lazy quantifiers, backreferences, inline options) under
/// the options it takes, and the texts hold what tells the two engines apart: accented and Turkish letters, the
/// Kelvin sign, Arabic digits, a no-break space, a carriage return, an emoji's surrogate pair, a CJK letter.
/// <para>
/// Each case compares every match with its groups, the group names, two replacements and a split, or the refusal, type,
/// message and offset, and what <c>Escape</c> and <c>Unescape</c> make of the pattern. A pattern the twin refuses as the
/// browser cannot match it as .NET does is counted, never compared: the twin answers what .NET answers or says it cannot.
/// What .NET itself refuses under <c>NonBacktracking</c> is compared, message and all.
/// </para>
/// <para>
/// Another run puts every construct inside every other, another every class under every option, and another is over
/// patterns nobody meant to write: tokens in any order, and a sound pattern with one put in the middle. .NET reads a
/// pattern twice, so the error it reports is not always the first a reader meets, and what it takes is wider than it
/// looks: <c>[\w-.]</c> is a class, and a comment may stand between a letter and its <c>*</c>.
/// </para>
/// <para>
/// Where .NET's two engines answer differently, .NET has no one answer: its backtracking engine makes some loops
/// atomic ahead of a word boundary (<c>\W+\B</c> over two spaces and a letter finds nothing, where its
/// <c>NonBacktracking</c> engine and the documented semantics find the first space). The twin gives the documented
/// answer, and such a case is counted apart when the twin's answer is the <c>NonBacktracking</c> one.
/// </para>
/// </summary>
public class RegexTwinTests
{
    private sealed record Case(string Pattern, int Options, string Text, string Replacement);

    private static readonly string[] Letters = ["a", "b", "x", "é", "K", "k", "ı", "İ", "i", "I", "1", "_", " ", "-", "\\.", "日"];

    private static readonly string[] Classes =
    [
        @"\w", @"\W", @"\d", @"\D", @"\s", @"\S", ".", "[a-c]", "[^a]", @"[\w-[aeiou]]", @"\p{L}", @"\p{Lu}", @"\p{Nd}",
        "[a-zA-Z]", @"[\s\d]", "[^\\n]",
    ];

    private static readonly string[] Anchors = ["^", "$", @"\b", @"\B", @"\A", @"\z", @"\Z"];

    /// <summary>A number among them leaves a gap in the groups' numbers, which .NET's walks and splits read in their own way.</summary>
    private static readonly string[] GroupNames = ["n0x", "n1x", "n2x", "2", "5"];

    private static readonly string[] Quantifiers = ["*", "+", "?", "{1,2}", "{2}", "*?", "+?", "??", "{0,3}?"];

    /// <summary>What holds another pattern.</summary>
    private static readonly string[] Holders =
    [
        "({0})", "(?<n>{0})", "(?:{0})", "(?i:{0})", "(?>{0})", "(?={0})", "(?!{0})", "(?<={0})", "(?<!{0})",
        "(?:{0})+", "(?:{0})+?", "(?:{0}){1,2}", "({0})?", "(?:{0}|b)", "(?:b|{0})",
    ];

    /// <summary>What a holder holds: more than one letter, so the order it is read in tells, a choice whose first branch is
    /// a prefix of the second, and loops of each kind.</summary>
    private static readonly string[] Held = ["ab", "a|ab", "a+", "a+?b", @"\b\w", "(a)b"];

    private static readonly int[] OptionSets =
    [
        0, (int)RegexOptions.IgnoreCase, (int)RegexOptions.Multiline, (int)RegexOptions.Singleline,
        (int)RegexOptions.ExplicitCapture, (int)(RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
        (int)(RegexOptions.IgnoreCase | RegexOptions.Multiline), (int)(RegexOptions.ECMAScript | RegexOptions.Multiline),
        (int)(RegexOptions.ECMAScript | RegexOptions.IgnoreCase),
        (int)(RegexOptions.ECMAScript | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
        (int)RegexOptions.NonBacktracking, (int)(RegexOptions.NonBacktracking | RegexOptions.IgnoreCase),
    ];

    /// <summary>How .NET's refusal under <c>NonBacktracking</c> begins, which the twin gives in the same words.</summary>
    private const string NoBacktracking = "RegexOptions.NonBacktracking is not supported";

    private static readonly int[] MalformedOptionSets =
    [
        .. OptionSets, (int)RegexOptions.IgnorePatternWhitespace, (int)(RegexOptions.IgnorePatternWhitespace | RegexOptions.IgnoreCase),
        (int)(RegexOptions.IgnorePatternWhitespace | RegexOptions.ExplicitCapture), (int)RegexOptions.ECMAScript,
    ];

    /// <summary>What a malformed or an unusual pattern is made of.</summary>
    private static readonly string[] Tokens =
    [
        "(", ")", "[", "]", "{", "}", "*", "+", "?", "|", "\\", "^", "$", "-", ",", ":", "<", ">", "'", "!", "=", "#", "1", "2", "0",
        "a", "b", "z", "x", "k", "p", "P", "u", "c", "n", "i", "w", "d", "s", " ", "\n", "\u200d",
        "(?", "(?<", "(?'", "(?<n>", "(?<1>", "(?<2>", "(?<0>", "(?<01>", "(?<n-", "(?<n-1>", "(?<-n>", "(?<-1>", "(?<\u200da>", "(?'=",
        "(?:", "(?=", "(?!", "(?<=", "(?<!", "(?>", "(?#", "(?#c)", "(?#c)*", "(?)", "(?(", "(?i)", "(?I)", "(?+i)", "(?i-s:", "(?-I:", "(?x)", "(?n)",
        @"\k<n>", @"\k<1>", @"\k<", @"\k'n'", @"\<n>", @"\<1>", @"\'n'", @"\1", @"\2", @"\8", @"\11", @"\12", @"\0", @"\07",
        @"\x4", @"\x41", @"\u00", @"\u0041", @"\cA", @"\c", @"\c1", @"\b", @"\q", @"\_", @"\e", @"\a", @"\-", @"\ ", @"\é", "\\\u200d",
        @"\p{L}", @"\p{", @"\pL", @"\p{Nope}", @"\p{IsGreek}", "{2}", "{2,", "{2,1}", "{,3}", "{2} ?", "{99999999999}",
        "[a-", "[z-a]", "[a-z-[b]]", "[a-z-[b]c]", "[a-[b]]", @"[\w-a]", @"[\w-.]", @"[\d-", @"[\--", "-]", @"[a-\w]", "[^]", "[]]", "[[:alpha:]]",
    ];

    private static readonly string[] ReplacementUnits =
    [
        "$", "$$", "$1", "$2", "$10", "$12", "$0", "$&", "$`", "$'", "$+", "$_", "${1}", "${01}", "${0}", "${n}", "${n0x}", "${n", "${", "${}", "$n",
        "$99999999999", "${99999999999}", "a", "{", "}", "1", "n", "é",
    ];

    private static readonly string[] TextUnits =
    [
        "a", "b", "x", "A", "B", "é", "É", "K", "k", "ı", "İ", "i", "I", "1", "٣", " ", " ", "\n", "\r", "_",
        "😀", "日", "-", ".", "aa", "ab",
    ];

    private static string Atom(Random random, int depth, ref int groups)
    {
        switch (random.Next(depth > 2 ? 6 : 10))
        {
            case 0 or 1 or 2:
                return Letters[random.Next(Letters.Length)];
            case 3 or 4:
                return Classes[random.Next(Classes.Length)];
            case 5:
                return Anchors[random.Next(Anchors.Length)];
            case 6:
                groups++;
                return $"({Sequence(random, depth + 1, ref groups)})";
            case 7:
                return random.Next(4) switch
                {
                    0 => $"(?:{Sequence(random, depth + 1, ref groups)}|{Sequence(random, depth + 1, ref groups)})",
                    1 => $"(?<{GroupNames[random.Next(GroupNames.Length)]}>{Sequence(random, depth + 1, ref groups)})",
                    2 => $"(?>{Sequence(random, depth + 1, ref groups)})",
                    _ => $"(?i:{Sequence(random, depth + 1, ref groups)})",
                };
            case 8:
                return random.Next(4) switch
                {
                    0 => $"(?={Sequence(random, depth + 1, ref groups)})",
                    1 => $"(?!{Sequence(random, depth + 1, ref groups)})",
                    2 => $"(?<={Sequence(random, depth + 1, ref groups)})",
                    _ => $"(?<!{Sequence(random, depth + 1, ref groups)})",
                };
            default:
                return groups > 0 ? $@"\{1 + random.Next(groups)}" : "a";
        }
    }

    private static string Sequence(Random random, int depth, ref int groups)
    {
        var builder = new StringBuilder();
        for (var count = 1 + random.Next(3); count > 0; count--)
        {
            var atom = Atom(random, depth, ref groups);
            builder.Append(atom);
            // As a pattern is written: a quantifier after a letter, a class or a group, never after an anchor or a
            // lookaround, which a loop would only turn on the spot.
            var zeroWidth = Anchors.Contains(atom) || atom.StartsWith("(?=") || atom.StartsWith("(?!") || atom.StartsWith("(?<=")
                || atom.StartsWith("(?<!") || atom.StartsWith('\\') && char.IsDigit(atom[^1]);
            if (!zeroWidth && random.Next(3) == 0) builder.Append(Quantifiers[random.Next(Quantifiers.Length)]);
        }
        return builder.ToString();
    }

    private static string Sound(Random random)
    {
        var groups = 0;
        var pattern = Sequence(random, 0, ref groups);
        return random.Next(5) == 0 ? pattern + "|" + Sequence(random, 0, ref groups) : pattern;
    }

    /// <summary>Tokens in any order, or a sound pattern with one of them put somewhere in it.</summary>
    private static string Malformed(Random random)
    {
        if (random.Next(3) > 0) return Several(random, Tokens, 1 + random.Next(6));
        var sound = Sound(random);
        return sound.Insert(random.Next(sound.Length + 1), Tokens[random.Next(Tokens.Length)]);
    }

    private static string Several(Random random, string[] units, int count) =>
        string.Concat(Enumerable.Range(0, count).Select(_ => units[random.Next(units.Length)]));

    private static List<Case> Cases(int count, int seed, Func<Random, string> pattern, int[] options)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, count).SelectMany(_ =>
        {
            var (written, chosen) = (pattern(random), options[random.Next(options.Length)]);
            return Enumerable.Range(0, 4).Select(_ => new Case(written, chosen,
                Several(random, TextUnits, random.Next(12)), Several(random, ReplacementUnits, random.Next(4)))).ToList();
        }).ToList();
    }

    /// <summary>Every unit outside printable ASCII written as <c>\uXXXX</c>: a match may end inside an emoji's pair, as
    /// .NET's does, and half a pair is text no JSON reader takes.</summary>
    private static string Ascii(string text)
    {
        var builder = new StringBuilder();
        foreach (var unit in text)
            builder.Append(unit is >= ' ' and <= '~' and not '\\' ? unit.ToString() : $"\\u{(int)unit:x4}");
        return builder.ToString();
    }

    /// <summary>What .NET answers: the matches with their groups, the replacements, a split and the names, or what it threw.</summary>
    private static string OnDotNet(Case one) => Ascii(Answer(one, RegexOptions.None));

    /// <summary>What .NET's <c>NonBacktracking</c> engine answers, where it takes the pattern.</summary>
    private static string OnDotNetWithoutBacktracking(Case one) => Ascii(Answer(one, RegexOptions.NonBacktracking));

    private static string Attempt(Func<string> answer)
    {
        try
        {
            return answer();
        }
        catch (Exception error)
        {
            return $"error: {error.GetType().Name}: {error.Message}";
        }
    }

    private static string Answer(Case one, RegexOptions engine) => Attempt(() => Regex.Unescape(one.Pattern)) + " || " + Regex.Escape(one.Pattern)
        + " || " + Attempt(() =>
        {
            var regex = new Regex(one.Pattern, (RegexOptions)one.Options | engine);
            var matches = regex.Matches(one.Text).Select(match =>
                $"{match.Index}:{match.Length}({string.Join(",", match.Groups.Cast<Group>().Skip(1).Select(g => g.Success ? $"{g.Index}:{g.Length}" : "-"))})");
            return string.Join(" ", matches) + " | " + regex.Replace(one.Text, "<$&>") + " | " + string.Join("/", regex.Split(one.Text))
                + " | " + Attempt(() => regex.Replace(one.Text, one.Replacement)) + " | " + string.Join(",", regex.GetGroupNames());
        });

    /// <summary>
    /// The shapes .NET's backtracking engine makes atomic ahead of a word boundary where its <c>NonBacktracking</c>
    /// engine does not, measured in #1131: a loop of <c>\W</c> before a <c>\B</c>, and a loop of a negated class
    /// before a <c>\b</c>. A pattern with a backreference has no <c>NonBacktracking</c> answer to compare, so there, and
    /// only there, the shape is read from the pattern.
    /// </summary>
    private static bool AtomicAheadOfABoundary(string pattern) =>
        Regex.IsMatch(pattern, @"\\W[+*{].*\\B") || Regex.IsMatch(pattern, @"\[\^[^\]]*\][+*{].*\\b");

    private static string Program(string runtime, IReadOnlyList<Case> cases) => $$"""
        import { Regex } from '{{runtime}}';
        const cases = {{JsonSerializer.Serialize(cases.Select(one => new object[] { one.Pattern, one.Options, one.Text, one.Replacement }))}};
        const ascii = (text) => [...Array(text.length).keys()].map((i) => {
          const unit = text.charCodeAt(i);
          return unit >= 0x20 && unit <= 0x7e && unit !== 0x5c ? text[i] : '\\u' + unit.toString(16).padStart(4, '0');
        }).join('');
        const attempt = (answer) => {
          try {
            return answer();
          } catch (error) {
            if (error.name === 'NotSupportedException' && !error.message.startsWith('{{NoBacktracking}}')) throw error;
            return `error: ${error.name}: ${error.message}`;
          }
        };
        const out = cases.map(([pattern, options, text, replacement]) => {
          try {
            return ascii(attempt(() => Regex.unescape(pattern)) + ' || ' + Regex.escape(pattern) + ' || ' + attempt(() => {
              const regex = new Regex(pattern, options);
              const matches = [...regex.matches(text)].map((match) =>
                `${match.index}:${match.length}(${[...match.groups].slice(1).map((g) => (g.success ? `${g.index}:${g.length}` : '-')).join(',')})`);
              return matches.join(' ') + ' | ' + regex.replace(text, '<$&>') + ' | ' + regex.split(text).join('/')
                + ' | ' + attempt(() => regex.replace(text, replacement)) + ' | ' + regex.getGroupNames().join(',');
            }));
          } catch (error) {
            // The twin's own refusal, and nothing else: any other error is the twin failing.
            if (error?.name !== 'NotSupportedException') throw error;
            return 'unsupported';
          }
        });
        console.log('=' + JSON.stringify(out));
        """;

    private sealed record Tally(int Compared, int Refused, int Matched, int Errors, int Disagreeing);

    /// <summary>
    /// Asks both sides every case, fails naming the first that differ, and counts what was asked. The twin is asked first,
    /// and .NET only what the twin takes: over a loop whose body may match nothing, which the twin refuses, .NET 10's own
    /// engine can turn forever and take the test host's memory with it (<c>a|\s{0,3}?(\z)+?(?&lt;![a-zA-Z])</c> over a
    /// no-break space, under IgnoreCase; .NET 11 answers it).
    /// </summary>
    private static Tally Same(IReadOnlyList<Case> cases)
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var web = JsonSerializer.Deserialize<List<string>>(
            JsExecutor.Run(Program(runtime, cases), timeoutMs: 300_000).Split('\n').Single(line => line.StartsWith('='))[1..])!;

        // The twin reads the app's culture, which is none here: the invariant one, on both sides.
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            var differences = new List<string>();
            var tally = new Tally(0, 0, 0, 0, 0);
            foreach (var (one, answer) in cases.Zip(web))
            {
                if (answer == "unsupported")
                {
                    tally = tally with { Refused = tally.Refused + 1 };
                    continue;
                }
                var dotnet = OnDotNet(one);
                // .NET's own reader failing inside, which is no behaviour to carry.
                if (dotnet.Contains("error: IndexOutOfRangeException")) continue;
                var threw = dotnet.Contains("|| error: ");
                // A lookaround .NET reads away before it looks for one (`(?=^)`), which the twin refuses.
                if (!threw && answer.Contains("|| error: NotSupportedException: " + NoBacktracking))
                {
                    tally = tally with { Refused = tally.Refused + 1 };
                    continue;
                }
                tally = tally with
                {
                    Compared = tally.Compared + 1,
                    Errors = tally.Errors + (threw ? 1 : 0),
                    Matched = tally.Matched + (threw || dotnet.Contains("||  | ") ? 0 : 1),
                };
                if (dotnet == answer) continue;
                // Where its other engine takes the pattern, that engine's answer decides. The shape decides where it does not,
                // for a pattern .NET and the twin both take: an error is never an engine's choice.
                var other = OnDotNetWithoutBacktracking(one);
                var bothTake = !threw && !answer.Contains("|| error: ");
                if (other == answer || (bothTake && other.Contains("|| error: NotSupportedException: ") && AtomicAheadOfABoundary(one.Pattern)))
                {
                    // .NET's own engines disagree here, and the twin's answer is the documented one.
                    tally = tally with { Disagreeing = tally.Disagreeing + 1 };
                    continue;
                }
                differences.Add($"\n  {JsonSerializer.Serialize(one)}:\n    .NET    {dotnet}\n    the web {answer}");
            }
            differences.Should().BeEmpty($"the twin answers as .NET does ({tally}): {string.Concat(differences.Take(5))}");
            return tally;
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [SkippableFact]
    public void SeededPatterns_OverSeededTexts_AnswerAsDotNet()
    {
        var cases = Cases(600, 2026_10_27, Sound, OptionSets);

        var tally = Same(cases);

        tally.Matched.Should().BeGreaterThan(600, "the seeded patterns match often enough to compare");
        tally.Refused.Should().BeLessThan(cases.Count / 4, "the twin refuses only what the browser cannot match as .NET does");
    }

    /// <summary>
    /// Every construct inside every other, before a letter and after one, so no pair waits for a seed to meet it: an
    /// atomic group in a lookbehind, which both engines read from the right, was written to be read from the left, and
    /// thousands of seeded patterns never held one.
    /// </summary>
    [SkippableFact]
    public void EveryConstructInsideEveryOther_AnswersAsDotNet()
    {
        var cases =
            (from outer in Holders
             from inner in Holders
             from held in Held
             let pattern = outer.Replace("{0}", inner.Replace("{0}", held))
             from framed in new[] { pattern + "c", "x" + pattern }
             select new Case(framed, 0, "abc aabc xab xb ac\nabbc xaabab", "[$1]")).ToList();

        var tally = Same(cases);

        tally.Matched.Should().BeGreaterThan(cases.Count / 3, "the constructs match often enough to compare");
    }

    /// <summary>
    /// Every class, alone and in brackets, under every set of options, over the letters a case folding moves: no seed
    /// met <c>\W</c> under ECMAScript and IgnoreCase over a <c>k</c>, which the Kelvin sign's lower case let in.
    /// </summary>
    [SkippableFact]
    public void EveryClassUnderEveryOption_HoldsWhatDotNetsHolds()
    {
        var text = string.Concat(Enumerable.Range(0x20, 0x160).Concat(Enumerable.Range(0x391, 0x39)).Concat([0x130, 0x131, 0x1e9e, 0x2126, 0x212a, 0x212b])
            .Select(unit => (char)unit));
        var cases =
            (from set in new[] { @"\w", @"\W", @"\d", @"\D", @"\s", @"\S", @"\p{L}", @"\P{L}", @"\p{Lu}", @"\P{Lu}", @"\p{Ll}", @"\p{Nd}", "k", "." }
             from frame in new[] { "{0}", "[{0}]", "[^{0}]", "[{0}-[k]]", "[å{0}]" }
             from options in OptionSets
             select new Case(frame.Replace("{0}", set), options, text, "")).ToList();

        var tally = Same(cases);

        tally.Compared.Should().Be(cases.Count, "a class is never refused");
    }

    [SkippableFact]
    public void SeededMalformedPatterns_AreTakenOrRefusedAsDotNetTakesThem()
    {
        var cases = Cases(1000, 2026_12_21, Malformed, MalformedOptionSets);

        var tally = Same(cases);

        tally.Errors.Should().BeGreaterThan(cases.Count / 3, "most of these patterns are malformed, each by its own error");
        tally.Matched.Should().BeGreaterThan(200, "and some of them .NET takes, however they look");
    }
}
