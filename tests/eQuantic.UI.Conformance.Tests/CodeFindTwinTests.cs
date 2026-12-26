using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The code editor's find and replace (#1120) finds the same matches and writes the same text on both sides: the C#
/// engine, and its twin in the bundle the Server serves, run by the SDK's embedded Bun. A page searches with the
/// runtime's translation of the pattern and an IDE on Photon with .NET's own engine, so a match one of them misses is
/// a line a "Replace all" leaves behind.
/// <para>
/// Compared over whole sessions over real source files with a few lines of other alphabets, tabs and surrogate pairs
/// in front. Seeded steps open and close the bar by its keys in the session's convention, look for texts and patterns
/// that match on one line, over several, at empty places or not at all, that do not parse, and with every choice on
/// and off, replace with groups, names and escapes, walk, replace one and all, select every match, edit in between,
/// undo and make the editor read-only. After every one the whole state is read: the search, its matches, the one the
/// selection is on, what is wrong with it, every caret and the text.
/// </para>
/// </summary>
public class CodeFindTwinTests
{
    /// <summary>One step: an operation and its arguments, as the program on the web reads them.</summary>
    private sealed record Step(string Op, string? Text, int A, int B);

    private sealed record Session(bool Apple, int File, List<Step> Steps);

    private const int Shift = (int)KeyModifiers.Shift;
    private const int Command = (int)KeyModifiers.Command;
    private const int Alt = (int)KeyModifiers.Alt;

    private const int MatchCase = 1;
    private const int WholeWord = 2;
    private const int IsRegex = 4;

    private const string OtherAlphabets =
        "// Ação, AÇÃO e ação: ÜBER über Straße STRASSE\n//\tİstanbul ıspanak K kelvin Σίσυφος ΣΊΣΥΦΟΣ\n"
        + "// 😀 𝒳x x𝒳 naïve_name a\u0301b  end \n\n";

    private static readonly string[] Texts =
    [
        "editor", "Editor", "the", "THE", "_", "i", "item", "ação", "über", "k", "x", "  ", "\n\n", ";\n    ", "nothing here",
        "a.b", "(", "\\n", "ΣΊΣΥΦΟΣ", "😀", "", "e e", "s s",
    ];

    private static readonly string[] Patterns =
    [
        "\\bpublic\\b", "(\\w+)\\.(\\w+)", "^\\s*$", "^", "$", "\\{\\s*\\n", "[A-Z]\\w+", "(?<name>\\w+)\\s*=", "\\W+",
        "(?<=_)\\w+", "x*", "\"[^\"]*\"", "\\d+", "return\\s+(?!false)\\w+", ";$\\n^\\s*\\}", "(a|b)?c", "(?i)TRUE|FALSE",
        "\\p{Lu}{2,}", "[^\\s\\w]", ".", "\\r?\\n", ";\\\n", "über|ação", "(?:if|while) \\(", "\\bx\\b",
        // What a whole word reads past the first match of.
        "e|editor", "\\w+? \\w+?", "(?x) editor # the name",
        // What does not parse, as a pattern being typed does not at nearly every keystroke.
        "(a", "[a", "a)", "*", "a{2,1}", "\\", "(?<n", "\\k<none>",
    ];

    private static readonly string[] Replacements =
        ["", "x", "$1", "$2.$1", "${name}", "[$&]", "$$", "$0$0", "\\n", "\\t$1", "\\\\n", "$9", "${none}", "$", "naïve 😀"];

    // ---- the state after a step -------------------------------------------------------------------------

    /// <summary>The rolling hash both sides fold a long text into, so a state stays a line.</summary>
    private static int Hash(string text)
    {
        var hash = 17;
        foreach (var unit in text) hash = unchecked(hash * 31 + unit);
        return hash;
    }

    private static string Describe(CodeRange range) =>
        $"{range.Anchor.Line}:{range.Anchor.Column}>{range.Focus.Line}:{range.Focus.Column}";

    private static string State(CodeEditorController editor, bool claimed)
    {
        var find = editor.Find;
        var matches = find.Matches;
        var carets = editor.Selections;
        var search = find.Search;
        return $"{(claimed ? 1 : 0)}|{(find.IsOpen ? 1 : 0)}{(find.IsReplacing ? 1 : 0)}"
            + $"|{(search.MatchCase ? 1 : 0)}{(search.WholeWord ? 1 : 0)}{(search.IsRegex ? 1 : 0)}|{Hash(search.Text)}"
            + $"|{matches.Count}|{Hash(string.Join(";", matches.Select(Describe)))}|{find.Current}|{find.Error}"
            + $"|{carets.Count}|{Hash(string.Join(";", carets.Select(Describe)))}|{Describe(editor.Selection)}"
            + $"|{editor.Document.LineCount}|{Hash(editor.Document.Text)}";
    }

    private static bool Run(CodeEditorController editor, Step step, KeyboardConvention convention)
    {
        switch (step.Op)
        {
            case "key":
                return editor.HandleKey(step.Text!, (KeyModifiers)step.A, convention, null);
            case "search":
                editor.Find.Search = new CodeSearch(step.Text!, (step.A & MatchCase) != 0, (step.A & WholeWord) != 0,
                    (step.A & IsRegex) != 0);
                return true;
            case "replacement":
                editor.Find.Replacement = step.Text!;
                return true;
            case "open":
                editor.Find.Open(step.A == 1);
                return true;
            case "close":
                return editor.Find.Close();
            case "next":
                return editor.Find.Next();
            case "previous":
                return editor.Find.Previous();
            case "replace":
                return editor.Find.Replace();
            case "replaceAll":
                return editor.Find.ReplaceAll();
            case "selectAll":
                return editor.Find.SelectAll();
            case "select":
                var line = Math.Min(step.A, editor.Document.LineCount - 1);
                var length = editor.Document.Line(line).Length;
                editor.Selection = new CodeRange(new CodePosition(line, Math.Min(step.B, length)),
                    new CodePosition(line, Math.Min(step.B + 6, length)));
                return true;
            case "type":
                return editor.HandleText(step.Text!);
            case "undo":
                return editor.Undo();
            case "readOnly":
                editor.ReadOnly = step.A == 1;
                return true;
            default:
                throw new InvalidOperationException(step.Op);
        }
    }

    private static List<string> RunOnDotNet(string text, Session session)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Find.HasBar = true;
        var convention = session.Apple ? KeyboardConvention.Apple : KeyboardConvention.Standard;
        return session.Steps.Select(step => State(editor, Run(editor, step, convention))).ToList();
    }

    // ---- the sessions -----------------------------------------------------------------------------------

    /// <summary>A key of the find's in the session's convention, one of the other convention's now and then.</summary>
    private static Step Key(Random random, bool apple)
    {
        var mac = random.Next(6) == 0 ? !apple : apple;
        var choice = mac ? Alt | Command : Alt;
        return random.Next(12) switch
        {
            0 => new Step("key", "f", Command, 0),
            1 => mac ? new Step("key", "f", Alt | Command, 0) : new Step("key", "h", Command, 0),
            2 or 3 => mac ? new Step("key", "g", Command, 0) : new Step("key", "F3", 0, 0),
            4 => mac ? new Step("key", "g", Shift | Command, 0) : new Step("key", "F3", Shift, 0),
            5 => new Step("key", "c", choice, 0),
            6 => new Step("key", "w", choice, 0),
            7 => new Step("key", "r", choice, 0),
            8 or 9 => new Step("key", random.Next(2) == 0 ? "1" : "!", Shift | Command, 0),
            10 => new Step("key", "Enter", mac ? Command : Alt | Command, 0),
            _ => new Step("key", "Escape", 0, 0),
        };
    }

    private static List<Session> Sessions(IReadOnlyList<int> lineCounts, int count, int seed)
    {
        var random = new Random(seed);
        var sessions = new List<Session>();
        for (var s = 0; s < count; s++)
        {
            var apple = random.Next(2) == 0;
            // The long file, whose "Replace all" passes the count that is written as one edit, once in six.
            var file = random.Next(6) == 0 ? 1 : 0;
            var steps = new List<Step> { new("open", null, random.Next(3) == 0 ? 0 : 1, 0) };
            for (var step = random.Next(20, 36); step > 0; step--)
            {
                steps.Add(random.Next(40) switch
                {
                    < 9 => random.Next(5) < 3
                        ? new Step("search", Patterns[random.Next(Patterns.Length)], IsRegex | random.Next(4), 0)
                        : new Step("search", Texts[random.Next(Texts.Length)], random.Next(4), 0),
                    < 13 => new Step("replacement", Replacements[random.Next(Replacements.Length)], 0, 0),
                    < 19 => Key(random, apple),
                    < 22 => new Step("next", null, 0, 0),
                    < 24 => new Step("previous", null, 0, 0),
                    < 28 => new Step("replace", null, 0, 0),
                    < 30 => new Step("replaceAll", null, 0, 0),
                    < 31 => new Step("selectAll", null, 0, 0),
                    < 34 => new Step("select", null, random.Next(lineCounts[file]), random.Next(40)),
                    < 36 => new Step("type", random.Next(3) == 0 ? "\n" : "x", 0, 0),
                    < 38 => new Step("undo", null, 0, 0),
                    < 39 => new Step(random.Next(2) == 0 ? "open" : "close", null, random.Next(2), 0),
                    _ => new Step("readOnly", null, random.Next(3) == 0 ? 1 : 0, 0),
                });
            }
            sessions.Add(new Session(apple, file, steps));
        }
        return sessions;
    }

    private static string SessionProgram(string runtime, IReadOnlyList<string> files, IReadOnlyList<Session> sessions)
    {
        var encoded = JsonSerializer.Serialize(sessions.Select(session => new
        {
            apple = session.Apple,
            file = session.File,
            steps = session.Steps.Select(step => new object?[] { step.Op, step.Text, step.A, step.B }),
        }));
        return $$"""
            import { CodeEditorController, CodeLanguages, CodeRange, CodePosition, CodeSearch } from '{{runtime}}';
            const files = {{JsonSerializer.Serialize(files)}};
            const sessions = {{encoded}};
            const hash = (text) => {
              let value = 17;
              for (let i = 0; i < text.length; i++) value = (Math.imul(value, 31) + text.charCodeAt(i)) | 0;
              return value;
            };
            const bit = (value) => (value ? 1 : 0);
            const describe = (r) => `${r.anchor.line}:${r.anchor.column}>${r.focus.line}:${r.focus.column}`;
            const state = (editor, claimed) => {
              const find = editor.find;
              const matches = find.matches;
              const carets = editor.selections;
              const search = find.search;
              return `${bit(claimed)}|${bit(find.isOpen)}${bit(find.isReplacing)}`
                + `|${bit(search.matchCase)}${bit(search.wholeWord)}${bit(search.isRegex)}|${hash(search.text)}`
                + `|${matches.length}|${hash(matches.map(describe).join(';'))}|${find.current}|${find.error ?? ''}`
                + `|${carets.length}|${hash(carets.map(describe).join(';'))}|${describe(editor.selection)}`
                + `|${editor.document.lineCount}|${hash(editor.document.text)}`;
            };
            const run = (editor, [op, text, a, b], convention) => {
              switch (op) {
                case 'key': return editor.handleKey(text, a, convention, null);
                case 'search': editor.find.search = new CodeSearch(text, (a & 1) !== 0, (a & 2) !== 0, (a & 4) !== 0); return true;
                case 'replacement': editor.find.replacement = text; return true;
                case 'open': editor.find.open(a === 1); return true;
                case 'close': return editor.find.close();
                case 'next': return editor.find.next();
                case 'previous': return editor.find.previous();
                case 'replace': return editor.find.replace();
                case 'replaceAll': return editor.find.replaceAll();
                case 'selectAll': return editor.find.selectAll();
                case 'select': {
                  const line = Math.min(a, editor.document.lineCount - 1);
                  const length = editor.document.line(line).length;
                  editor.selection = new CodeRange(new CodePosition(line, Math.min(b, length)), new CodePosition(line, Math.min(b + 6, length)));
                  return true;
                }
                case 'type': return editor.handleText(text);
                case 'undo': return editor.undo();
                case 'readOnly': editor.readOnly = a === 1; return true;
                default: throw new Error(op);
              }
            };
            for (const session of sessions) {
              const editor = new CodeEditorController(files[session.file], CodeLanguages.cSharp);
              editor.find.hasBar = true;
              const convention = session.apple ? 'apple' : 'standard';
              console.log('=' + JSON.stringify(session.steps.map((step) => state(editor, run(editor, step, convention)))));
            }
            """;
    }

    /// <summary>
    /// The one kind of pattern the find reads differently on the two sides, held apart from the sessions: a
    /// backreference with the case ignored, which the browser's engine cannot match as .NET does (#1131). The find says
    /// so and marks nothing, where a guess would mark other text than .NET does, and with the case matched both agree.
    /// </summary>
    [SkippableFact]
    public void ABackreference_FindsTheSameWithTheCaseMatched_AndSaysWhyItCannotWithout()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        const string Text = "aa bB cc\nletter Aa";
        List<Step> Steps(int options) => [new("search", "(\\w)\\1", options | IsRegex, 0), new("replacement", "<$1>", 0, 0), new("replaceAll", null, 0, 0)];
        var sessions = new List<Session> { new(false, 0, Steps(MatchCase)), new(false, 0, Steps(0)) };

        var web = JsExecutor.Run(SessionProgram(runtime, [Text], sessions))
            .Split('\n').Where(line => line.StartsWith('=')).Select(line => JsonSerializer.Deserialize<List<string>>(line.TrimEnd('\r')[1..])!).ToList();

        web[0].Should().Equal(RunOnDotNet(Text, sessions[0]));
        web[0][^1].Split('|')[12].Should().Be(Hash("<a> bB <c>\nle<t>er Aa").ToString());
        web[1].Should().AllSatisfy(state => state.Split('|')[4].Should().Be("0"));
        web[1].Should().AllSatisfy(state => state.Split('|')[7].Should().StartWith("A backreference under IgnoreCase"));
        web[1][^1].Split('|')[12].Should().Be(Hash(Text).ToString(), "a replacement writes nothing over what it cannot find");
    }

    [SkippableFact]
    public void Sessions_OverRealFiles_FindTheSameMatchesAndWriteTheSameText()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var code = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code");
        var files = new[] { Path.Combine("Find", "CodeFind.cs"), Path.Combine("Editing", "CodeEditorController.cs") }
            .Select(file => OtherAlphabets + File.ReadAllText(Path.Combine(code, file)).Replace("\r\n", "\n")).ToList();
        var sessions = Sessions(files.Select(text => CodeDocument.FromText(text).LineCount).ToList(), 150, 2026_12_22);

        var web = JsExecutor.Run(SessionProgram(runtime, files, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        var count = 0;
        var states = new List<string[]>();
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(files[sessions[i].File], sessions[i]);
            states.AddRange(dotnet.Select(state => state.Split('|')));
            var twin = i < web.Count ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])! : [];
            var at = Enumerable.Range(0, dotnet.Count)
                .FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
            {
                var done = string.Join(" ", sessions[i].Steps.Take(at + 1).Select(step => $"[{step.Op} {step.Text} {step.A} {step.B}]"));
                differences.Append($"\n  session {i} ({(sessions[i].Apple ? "apple" : "standard")}, file {sessions[i].File}),"
                    + $" step {at} after {done}:\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
            }
        }

        states.Should().HaveCountGreaterThan(3000, "the sessions are what is compared");
        states.Count(state => int.Parse(state[4]) > 0).Should().BeGreaterThan(1000, "most searches match something");
        states.Count(state => int.Parse(state[4]) > 1000).Should().BeGreaterThan(50, "some match more than is written one by one");
        states.Count(state => state[7].Length > 0).Should().BeGreaterThan(200, "a pattern that does not parse says why");
        states.Count(state => int.Parse(state[8]) > 1).Should().BeGreaterThan(50, "every match is selected often enough");
        count.Should().Be(0, $"find and replace behave the same on both sides:{differences}");
    }
}
