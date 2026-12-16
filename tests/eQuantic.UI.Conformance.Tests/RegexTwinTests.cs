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
/// Each case compares every match with its groups, a replacement and a split, or the refusal, type and message.
/// A pattern the twin refuses as the browser cannot match it as .NET does is counted, never compared: the twin
/// answers what .NET answers or says it cannot.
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
    private sealed record Case(string Pattern, int Options, string Text);

    private static readonly string[] Letters = ["a", "b", "x", "é", "K", "k", "ı", "İ", "i", "I", "1", "_", " ", "-", "\\.", "日"];

    private static readonly string[] Classes =
    [
        @"\w", @"\W", @"\d", @"\D", @"\s", @"\S", ".", "[a-c]", "[^a]", @"[\w-[aeiou]]", @"\p{L}", @"\p{Lu}", @"\p{Nd}",
        "[a-zA-Z]", @"[\s\d]", "[^\\n]",
    ];

    private static readonly string[] Anchors = ["^", "$", @"\b", @"\B", @"\A", @"\z", @"\Z"];

    private static readonly string[] Quantifiers = ["*", "+", "?", "{1,2}", "{2}", "*?", "+?", "??", "{0,3}?"];

    private static readonly int[] OptionSets =
    [
        0, (int)RegexOptions.IgnoreCase, (int)RegexOptions.Multiline, (int)RegexOptions.Singleline,
        (int)RegexOptions.ExplicitCapture, (int)(RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
        (int)(RegexOptions.IgnoreCase | RegexOptions.Multiline), (int)(RegexOptions.ECMAScript | RegexOptions.Multiline),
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
                    1 => $"(?<n{random.Next(3)}x>{Sequence(random, depth + 1, ref groups)})",
                    2 => $"(?>{Sequence(random, depth + 1, ref groups)})",
                    _ => $"(?i:{Sequence(random, depth + 1, ref groups)})",
                };
            case 8:
                return random.Next(4) switch
                {
                    0 => $"(?={Sequence(random, depth + 1, ref groups)})",
                    1 => $"(?!{Sequence(random, depth + 1, ref groups)})",
                    2 => $"(?<={Letters[random.Next(Letters.Length)]})",
                    _ => $"(?<!{Classes[random.Next(Classes.Length)]})",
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

    private static List<Case> Cases(int count, int seed)
    {
        var random = new Random(seed);
        var cases = new List<Case>();
        for (var i = 0; i < count; i++)
        {
            var groups = 0;
            var pattern = Sequence(random, 0, ref groups);
            if (random.Next(5) == 0) pattern += "|" + Sequence(random, 0, ref groups);
            var options = OptionSets[random.Next(OptionSets.Length)];
            for (var t = 0; t < 4; t++)
            {
                var text = new StringBuilder();
                for (var n = random.Next(12); n > 0; n--) text.Append(TextUnits[random.Next(TextUnits.Length)]);
                cases.Add(new Case(pattern, options, text.ToString()));
            }
        }
        return cases;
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

    /// <summary>What .NET answers: the matches with their groups, a replacement and a split, or what it threw.</summary>
    private static string OnDotNet(Case one) => Ascii(Answer(one, RegexOptions.None));

    /// <summary>What .NET's <c>NonBacktracking</c> engine answers, where it takes the pattern.</summary>
    private static string OnDotNetWithoutBacktracking(Case one) => Ascii(Answer(one, RegexOptions.NonBacktracking));

    private static string Answer(Case one, RegexOptions engine)
    {
        try
        {
            var regex = new Regex(one.Pattern, (RegexOptions)one.Options | engine);
            var matches = regex.Matches(one.Text).Select(match =>
                $"{match.Index}:{match.Length}({string.Join(",", match.Groups.Cast<Group>().Skip(1).Select(g => g.Success ? $"{g.Index}:{g.Length}" : "-"))})");
            return string.Join(" ", matches) + " | " + regex.Replace(one.Text, "<$&>") + " | " + string.Join("/", regex.Split(one.Text));
        }
        catch (Exception error)
        {
            return $"error: {error.GetType().Name}: {error.Message}";
        }
    }

    /// <summary>
    /// The shapes .NET's backtracking engine makes atomic ahead of a word boundary where its <c>NonBacktracking</c>
    /// engine does not, measured in #1131: a loop of <c>\W</c> before a <c>\B</c>, and a loop of a negated class
    /// before a <c>\b</c>. A pattern with a backreference has no <c>NonBacktracking</c> answer to compare, so the
    /// shape is read from the pattern.
    /// </summary>
    private static bool AtomicAheadOfABoundary(string pattern) =>
        Regex.IsMatch(pattern, @"\\W[+*{].*\\B") || Regex.IsMatch(pattern, @"\[\^[^\]]*\][+*{].*\\b");

    private static string Program(string runtime, IReadOnlyList<Case> cases) => $$"""
        import { $eq } from '{{runtime}}';
        const cases = {{JsonSerializer.Serialize(cases.Select(one => new object[] { one.Pattern, one.Options, one.Text }))}};
        const ascii = (text) => [...Array(text.length).keys()].map((i) => {
          const unit = text.charCodeAt(i);
          return unit >= 0x20 && unit <= 0x7e && unit !== 0x5c ? text[i] : '\\u' + unit.toString(16).padStart(4, '0');
        }).join('');
        const out = [];
        for (const [pattern, options, text] of cases) {
          try {
            const regex = $eq.regex.create(pattern, options);
            const matches = [...regex.matches(text)].map((match) =>
              `${match.index}:${match.length}(${match.groups.values.slice(1).map((g) => (g.success ? `${g.index}:${g.length}` : '-')).join(',')})`);
            out.push(ascii(matches.join(' ') + ' | ' + regex.replace(text, '<$&>') + ' | ' + regex.split(text).join('/')));
          } catch (error) {
            out.push(error.name === 'NotSupportedException' ? 'unsupported' : ascii(`error: ${error.name}: ${error.message}`));
          }
        }
        console.log('=' + JSON.stringify(out));
        """;

    [SkippableFact]
    public void SeededPatterns_OverSeededTexts_AnswerAsDotNet()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var cases = Cases(600, 2026_10_27);

        // The twin reads the app's culture, which is none here: the invariant one, on both sides.
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        List<string> dotnet;
        List<string> withoutBacktracking;
        try
        {
            dotnet = cases.Select(OnDotNet).ToList();
            withoutBacktracking = cases.Select(OnDotNetWithoutBacktracking).ToList();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
        var web = JsonSerializer.Deserialize<List<string>>(
            JsExecutor.Run(Program(runtime, cases), timeoutMs: 300_000).Split('\n').Single(line => line.StartsWith('='))[1..])!;

        var differences = new StringBuilder();
        var count = 0;
        var refused = 0;
        var matched = 0;
        var errors = 0;
        var disagreeing = 0;
        for (var i = 0; i < cases.Count; i++)
        {
            if (web[i] == "unsupported")
            {
                refused++;
                continue;
            }
            // .NET's own engine failing inside, which is no behaviour to carry.
            if (dotnet[i].StartsWith("error: IndexOutOfRangeException")) continue;
            if (dotnet[i].StartsWith("error:")) errors++;
            else if (!dotnet[i].StartsWith(" |")) matched++;
            if (dotnet[i] == web[i]) continue;
            if (withoutBacktracking[i] == web[i] || AtomicAheadOfABoundary(cases[i].Pattern))
            {
                // .NET's own engines disagree here, and the twin's answer is the documented one.
                disagreeing++;
                continue;
            }
            if (count++ < 5)
                differences.Append($"\n  {JsonSerializer.Serialize(cases[i].Pattern)} options {cases[i].Options} over {JsonSerializer.Serialize(cases[i].Text)}:"
                    + $"\n    .NET    {dotnet[i]}\n    the web {web[i]}");
        }

        count.Should().Be(0, $"the twin answers as .NET does ({errors} refusals compared, {refused} cases refused by the twin, "
            + $"{disagreeing} where .NET's two engines disagree):{differences}");
        matched.Should().BeGreaterThan(600, "the seeded patterns match often enough to compare");
        refused.Should().BeLessThan(cases.Count / 4, "the twin refuses only what the browser cannot match as .NET does");
    }
}
