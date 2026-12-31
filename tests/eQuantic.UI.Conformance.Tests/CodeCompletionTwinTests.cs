using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The completion of the code engine (<see cref="CodeCompletion"/>) answers the same on both sides:
/// the C# engine, and its twin in the bundle the Server serves, run by the SDK's embedded Bun. A page
/// draws the list the web filters and an IDE on Photon the list .NET filters, so two rankings of one
/// word would be two editors.
/// <para>
/// Compared two ways. The filter (<see cref="CodeFuzzyMatch"/>) over every label of a real language
/// service's answer, Roslyn's recorded one, against patterns cut from those labels. And whole
/// sessions: an editor over a real source file with the language's words and the document's as its
/// providers, driven by seeded random keystrokes (a word started, its letters, the list's keys, a
/// dot, a space, ⌃Space), its state read after every one: whether the list shows, what it shows
/// first, what is selected, and the line and the caret it leaves. On the web every answer arrives on
/// a later turn of the event loop, so each step there waits for one.
/// </para>
/// </summary>
public class CodeCompletionTwinTests
{
    // ---- the filter --------------------------------------------------------------------------------

    private static string Describe(CodeFuzzyMatch? match) =>
        match is null ? "-" : $"{match.Score}:{string.Join(",", match.Positions)}";

    [SkippableFact]
    public void TheFilter_ScoresAndMarksAsDotNetDoes_OverARealAnswer()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");

        var labels = RecordedLabels();
        var random = new Random(2026_10_05);
        var cases = new List<(string Pattern, string Word, bool Anywhere)>();
        for (var i = 0; i < 6000; i++)
        {
            var word = labels[random.Next(labels.Count)];
            var source = labels[random.Next(labels.Count)];
            // A pattern cut from a label (its start, a scatter of its letters, either case), or noise.
            var pattern = random.Next(4) switch
            {
                0 => source[..Math.Min(source.Length, random.Next(1, 5))],
                1 => new string(source.Where((_, at) => random.Next(3) == 0).Take(4).ToArray()),
                2 => source[..Math.Min(source.Length, random.Next(1, 4))].ToLowerInvariant(),
                _ => new string(Enumerable.Range(0, random.Next(1, 4)).Select(_ => (char)random.Next('a', 'z' + 1)).ToArray()),
            };
            cases.Add((pattern, word, random.Next(5) == 0));
        }

        var program = $$"""
            import { CodeFuzzyMatch } from '{{runtime}}';
            const cases = {{JsonSerializer.Serialize(cases.Select(c => new object[] { c.Pattern, c.Word, c.Anywhere }))}};
            const out = [];
            for (const [pattern, word, anywhere] of cases) {
              const match = CodeFuzzyMatch.of(pattern, word, anywhere);
              out.push(match == null ? '-' : `${match.score}:${match.positions.join(',')}`);
            }
            console.log('=' + out.join('\n='));
            """;
        var web = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n');

        var differences = new StringBuilder();
        var count = 0;
        for (var i = 0; i < cases.Count; i++)
        {
            var dotnet = Describe(CodeFuzzyMatch.Of(cases[i].Pattern, cases[i].Word, cases[i].Anywhere));
            var twin = i < web.Length && web[i].StartsWith('=') ? web[i].TrimEnd('\r')[1..] : "(no answer)";
            if (dotnet == twin) continue;
            if (count++ < 5)
                differences.Append($"\n  {cases[i].Pattern} over {cases[i].Word}:\n    .NET    {dotnet}\n    the web {twin}");
        }

        count.Should().Be(0, $"the filter scores the same on both sides:{differences}");
    }

    private static List<string> RecordedLabels()
    {
        var path = Path.Combine(RepoRoot.Find()!, "tests", "eQuantic.UI.Native.Engine.Tests", "Fixtures",
            "roslyn-completions.fixture.json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        return json.RootElement.GetProperty("answers").EnumerateArray()
            .SelectMany(answer => answer.GetProperty("items").EnumerateArray())
            .Select(item => item.GetProperty("label").GetString()!)
            .Distinct()
            .ToList();
    }

    // ---- the document's words ----------------------------------------------------------------------

    [SkippableFact]
    public async Task TheDocumentsWords_AreTheSameOnBothSides_PastWhatOneAnswerReads()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");

        // Seeded lines of seeded words, some long enough that what one answer reads ends inside them,
        // inside a word or between two: the budget's arithmetic is the twin's as much as the scan.
        var random = new Random(2026_10_06);
        var lines = new List<string>();
        for (var i = 0; i < 3000; i++)
        {
            var line = new StringBuilder();
            var length = random.Next(8) == 0 ? random.Next(200, 900) : random.Next(0, 80);
            while (line.Length < length)
            {
                line.Append(random.Next(5) switch { 0 => " ", 1 => ".", 2 => "(", _ => "" });
                if (random.Next(10) == 0) line.Append(random.Next(1000));
                else
                {
                    for (var c = random.Next(1, 10); c > 0; c--)
                        line.Append("abcdeABCé_ç"[random.Next(11)]);
                }
            }
            lines.Add(line.ToString());
        }
        // And one line longer than an answer reads, as a minified file has, read around the caret.
        var minified = string.Join(".", Enumerable.Range(0, 20000).Select(n => $"m{n}"));
        lines.Insert(1500, minified);
        var text = string.Join("\n", lines);
        var carets = Enumerable.Range(0, 24).Select(_ =>
        {
            var line = random.Next(lines.Count);
            return new CodePosition(line, random.Next(lines[line].Length + 1));
        }).Concat(Enumerable.Range(0, 4).Select(_ => new CodePosition(1500, random.Next(minified.Length + 1))))
            .ToList();

        var program = $$"""
            import { CodeDocument, CodeWordCompletionProvider, CodePosition, CancellationToken } from '{{runtime}}';
            const document = CodeDocument.fromText({{JsonSerializer.Serialize(text)}});
            const carets = {{JsonSerializer.Serialize(carets.Select(caret => new[] { caret.Line, caret.Column }))}};
            const provider = new CodeWordCompletionProvider();
            for (const [line, column] of carets) {
              const list = await provider.completeAsync(document, new CodePosition(line, column), null, CancellationToken.none);
              console.log('=' + list.items.map((item) => item.label).join(','));
            }
            """;
        var web = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n');

        // One answer reads a quarter of the document at most, so every caret meets the budget's end.
        var budget = (int)typeof(CodeWordCompletionProvider)
            .GetField("Budget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetRawConstantValue()!;
        text.Length.Should().BeGreaterThan(4 * budget);

        var document = CodeDocument.FromText(text);
        var context = new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.PlainText);
        var differences = new StringBuilder();
        var count = 0;
        for (var i = 0; i < carets.Count; i++)
        {
            var words = (await new CodeWordCompletionProvider()
                .CompleteAsync(document, carets[i], context, CancellationToken.None)).Items;
            var dotnet = string.Join(",", words.Select(item => item.Label));
            var twin = i < web.Length && web[i].StartsWith('=') ? web[i].TrimEnd('\r')[1..] : "(no answer)";
            if (dotnet == twin) continue;
            if (count++ < 3)
                differences.Append($"\n  caret {carets[i]}:\n    .NET    {dotnet[..Math.Min(200, dotnet.Length)]}\n    the web {twin[..Math.Min(200, twin.Length)]}");
        }

        count.Should().Be(0, $"the document's words are the same on both sides:{differences}");
    }

    // ---- whole sessions ----------------------------------------------------------------------------

    /// <summary>One keystroke: text typed, or a key with its modifiers.</summary>
    private sealed record Step(string? Text, string? Key, int Modifiers);

    /// <summary>What the list and the editor show after a step, as one line.</summary>
    private static string State(CodeEditorController editor)
    {
        var completion = editor.Completion;
        var first = string.Join(",", completion.Items.Take(6).Select(match => match.Item.Label));
        var line = editor.Document.Line(editor.Caret.Line);
        return $"{(completion.IsOpen ? "open" : "shut")}|{completion.Selected}|{first}|{editor.Caret.Line}:{editor.Caret.Column}|{line}";
    }

    private static CodeEditorController Editor(string text, CodePosition caret)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(new CodeKeywordCompletionProvider());
        editor.Completion.Providers.Add(new CodeWordCompletionProvider());
        editor.Selection = new CodeRange(caret, caret);
        return editor;
    }

    private static List<string> RunOnDotNet(string text, CodePosition caret, IReadOnlyList<Step> steps)
    {
        var editor = Editor(text, caret);
        var states = new List<string>();
        foreach (var step in steps)
        {
            if (step.Text is { } typed) editor.HandleText(typed);
            else editor.HandleKey(step.Key!, (KeyModifiers)step.Modifiers, KeyboardConvention.Standard, null);
            states.Add(State(editor));
        }
        return states;
    }

    /// <summary>
    /// Seeded sessions over <paramref name="text"/>: from the end of a random line, a new line, then
    /// rounds of a word started from the document's own words, its letters typed one at a time, and
    /// what a person does with a list (walk it, take it, leave it, go on typing past it).
    /// </summary>
    private static List<(CodePosition Caret, List<Step> Steps)> Sessions(string text, int count, int seed)
    {
        var random = new Random(seed);
        var document = CodeDocument.FromText(text);
        var words = text.Split(text.Where(c => !CodeDocument.IsWordChar(c)).Distinct().ToArray(),
                StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length >= 3 && !char.IsDigit(word[0]))
            .Distinct()
            .OrderBy(word => word, StringComparer.Ordinal)
            .ToList();
        var sessions = new List<(CodePosition, List<Step>)>();
        for (var s = 0; s < count; s++)
        {
            var line = random.Next(document.LineCount);
            var caret = new CodePosition(line, document.Line(line).Length);
            var steps = new List<Step> { new(null, "Enter", 0) };
            for (var round = random.Next(1, 4); round > 0; round--)
            {
                var word = words[random.Next(words.Count)];
                var typed = random.Next(1, Math.Min(word.Length, 5));
                foreach (var c in word[..typed]) steps.Add(new Step(c.ToString(), null, 0));
                for (var walk = random.Next(0, 3); walk > 0; walk--)
                    steps.Add(new Step(null, random.Next(3) switch { 0 => "ArrowUp", 1 => "PageDown", _ => "ArrowDown" }, 0));
                steps.Add(random.Next(9) switch
                {
                    0 => new Step(null, "Enter", 0),
                    1 => new Step(null, "Tab", 0),
                    2 => new Step(null, "Escape", 0),
                    3 => new Step(null, "Backspace", 0),
                    4 => new Step(".", null, 0),
                    5 => new Step(" ", null, 0),
                    6 => new Step(null, " ", (int)KeyModifiers.Command),
                    7 => new Step(word[typed].ToString(), null, 0),
                    _ => new Step("(", null, 0),
                });
            }
            sessions.Add((caret, steps));
        }
        return sessions;
    }

    private static string SessionProgram(string runtime, string text, IReadOnlyList<(CodePosition Caret, List<Step> Steps)> sessions)
    {
        var encoded = JsonSerializer.Serialize(sessions.Select(session => new
        {
            line = session.Caret.Line,
            column = session.Caret.Column,
            steps = session.Steps.Select(step => new object?[] { step.Text, step.Key, step.Modifiers }),
        }));
        return $$"""
            import { CodeEditorController, CodeLanguages, CodeKeywordCompletionProvider, CodeWordCompletionProvider,
              CodeRange, CodePosition } from '{{runtime}}';
            const text = {{JsonSerializer.Serialize(text)}};
            const sessions = {{encoded}};
            // An answer arrives on a later turn on the web: every step waits for one.
            const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
            const state = (editor) => {
              const completion = editor.completion;
              const first = completion.items.slice(0, 6).map((match) => match.item.label).join(',');
              const line = editor.document.line(editor.caret.line);
              return `${completion.isOpen ? 'open' : 'shut'}|${completion.selected}|${first}|${editor.caret.line}:${editor.caret.column}|${line}`;
            };
            for (const session of sessions) {
              const editor = new CodeEditorController(text, CodeLanguages.cSharp);
              editor.completion.providers.push(new CodeKeywordCompletionProvider());
              editor.completion.providers.push(new CodeWordCompletionProvider());
              const caret = new CodePosition(session.line, session.column);
              editor.selection = new CodeRange(caret, caret);
              const states = [];
              for (const [typed, key, modifiers] of session.steps) {
                if (typed != null) editor.handleText(typed);
                else editor.handleKey(key, modifiers, 'standard', null);
                await settle();
                states.push(state(editor));
              }
              console.log('=' + JSON.stringify(states));
            }
            """;
    }

    [SkippableFact]
    public void Sessions_OverARealFile_ShowTheSameListAfterEveryKey()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Intelligence", "CodeCompletion.cs"))
            .Replace("\r\n", "\n");
        var sessions = Sessions(text, 60, 2026_10_05);

        var web = JsExecutor.Run(SessionProgram(runtime, text, sessions), timeoutMs: 300_000).Split('\n');

        var differences = new StringBuilder();
        var count = 0;
        var steps = 0;
        var open = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(text, sessions[i].Caret, sessions[i].Steps);
            steps += dotnet.Count;
            open += dotnet.Count(state => state.StartsWith("open|", StringComparison.Ordinal));
            var twin = i < web.Length && web[i].StartsWith('=')
                ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])!
                : [];
            var at = Enumerable.Range(0, dotnet.Count).FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
            {
                var keys = string.Join(" ", sessions[i].Steps.Take(at + 1).Select(step => step.Text is { } t ? JsonSerializer.Serialize(t) : $"[{step.Key}+{step.Modifiers}]"));
                differences.Append($"\n  session {i}, step {at} after {keys}:\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
            }
        }

        steps.Should().BeGreaterThan(300, "the sessions are what is compared");
        open.Should().BeGreaterThan(steps / 3, "a list shows for most of the steps, or there is little to compare");
        count.Should().Be(0, $"the completion behaves the same on both sides:{differences}");
    }

    // ---- what an entry writes away from the caret (#2947) ----------------------------------------------

    /// <summary>Offers, for every word, one it writes with a line above it, one it writes as a snippet with a line above it, and one
    /// name twice, as a language service lists what a file does not import. The last word's line goes where the line asked about
    /// begins. Written once here and once in the program the twin runs.</summary>
    private sealed class Importing(IReadOnlyList<string> words) : ICodeCompletionProvider
    {
        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
            CancellationToken cancellation)
        {
            var items = new List<CodeCompletionItem>();
            for (var i = 0; i < words.Count; i++)
            {
                var item = new CodeCompletionItem(words[i])
                {
                    SortText = "\0",
                    Detail = $"N{i}",
                    AdditionalEdits = [new CodeTextEdit(new CodeRange(new CodePosition(i == words.Count - 1 ? position.Line : i % 7, 0)), $"using N{i};\n")],
                };
                items.Add(i % 3 == 1 ? item with { Snippet = CodeSnippet.Parse(words[i] + "(${1:a}, $2)$0") } : item);
                if (i % 3 == 2) items.Add(item with { Detail = "Twice" });
            }
            return Task.FromResult(new CodeCompletionList(items));
        }
    }

    /// <summary>The state after a step, with every caret, the namespace of the entries first in the list, how far the view went and all
    /// the text, by its length and the lines an import goes on.</summary>
    private static string ImportState(CodeEditorController editor) =>
        State(editor) + "|" + string.Join(",", editor.Selections.Select(selection => $"{selection.Focus.Line}:{selection.Focus.Column}"))
        + "|" + string.Join(",", editor.Completion.Items.Take(4).Select(match => match.Item.Detail ?? "-"))
        + $"|{editor.VerticalScroll?.Offset ?? -1:0}|{editor.Snippet.IsActive}|{editor.Document.LineCount}|{editor.Document.Text.Length}|"
        + string.Join("/", Enumerable.Range(0, 8).Select(editor.Document.Line));

    private static List<string> RunImportingOnDotNet(string text, IReadOnlyList<string> words, CodePosition caret, CodePosition other, IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(new Importing(words));
        editor.Completion.Providers.Add(new CodeWordCompletionProvider());
        editor.Selections = [new CodeRange(caret), new CodeRange(other)];
        editor.View = new Rect(0, 200, 400, 300);
        var states = new List<string>();
        foreach (var step in steps)
        {
            if (step.Text is { } typed) editor.HandleText(typed);
            else editor.HandleKey(step.Key!, (KeyModifiers)step.Modifiers, KeyboardConvention.Standard, null);
            states.Add(ImportState(editor));
        }
        return states;
    }

    /// <summary>Sessions of two carets in which an entry is taken at the end of most words, and undone from time to time. The list opens
    /// before the word in some, on an empty line in some of those, and in others both carets are in one word.</summary>
    private static List<(CodePosition Caret, CodePosition Other, List<Step> Steps)> ImportSessions(string text, IReadOnlyList<string> words, int count, int seed)
    {
        var random = new Random(seed);
        var document = CodeDocument.FromText(text);
        var sessions = new List<(CodePosition, CodePosition, List<Step>)>();
        var opens = new Step(null, " ", (int)KeyModifiers.Control);
        var empty = Enumerable.Range(8, document.LineCount - 9).Where(at => document.Line(at).Length == 0).ToList();
        var returning = Enumerable.Range(8, document.LineCount - 9).Where(at => document.Line(at).Contains(" return ", StringComparison.Ordinal)).ToList();
        for (var s = 0; s < count; s++)
        {
            if (s % 8 == 7)
            {
                // `re|turn` and `r|eturn`: the entry at the first takes the text of the other.
                var at = returning[random.Next(returning.Count)];
                var word = document.Line(at).IndexOf(" return ", StringComparison.Ordinal) + 1;
                sessions.Add((new CodePosition(at, word + 2), new CodePosition(at, word + 1), [opens, new Step(null, "Enter", 0), new Step("x", null, 0)]));
                continue;
            }
            var line = s % 8 == 3 ? empty[random.Next(empty.Count)] : random.Next(8, document.LineCount - 1);
            var steps = new List<Step>();
            for (var round = random.Next(2, 5); round > 0; round--)
            {
                var word = s % 8 == 3 ? words[^1] : words[random.Next(words.Count)];
                steps.Add(s % 4 == 3 ? opens : new Step(" ", null, 0));
                foreach (var c in word[..random.Next(1, word.Length + 1)]) steps.Add(new Step(c.ToString(), null, 0));
                if (random.Next(3) == 0) steps.Add(new Step(null, "ArrowDown", 0));
                steps.Add(new Step(null, random.Next(5) switch { 0 => "Escape", 1 => "Tab", _ => "Enter" }, 0));
                if (random.Next(2) == 0) steps.Add(new Step("x", null, 0));
                if (random.Next(3) == 0) steps.Add(new Step(null, "z", (int)KeyModifiers.Command));
                if (random.Next(3) == 0) steps.Add(new Step(null, "Escape", 0));
            }
            sessions.Add((new CodePosition(line, document.Line(line).Length), new CodePosition(line + 1, document.Line(line + 1).Length), steps));
        }
        return sessions;
    }

    private static string ImportProgram(string runtime, string text, IReadOnlyList<string> words,
        IReadOnlyList<(CodePosition Caret, CodePosition Other, List<Step> Steps)> sessions)
    {
        var encoded = JsonSerializer.Serialize(sessions.Select(session => new
        {
            line = session.Caret.Line,
            column = session.Caret.Column,
            otherLine = session.Other.Line,
            otherColumn = session.Other.Column,
            steps = session.Steps.Select(step => new object?[] { step.Text, step.Key, step.Modifiers }),
        }));
        return $$"""
            import { CodeEditorController, CodeLanguages, CodeWordCompletionProvider, CodeCompletionItem, CodeCompletionList, CodeSnippet,
              CodeTextEdit, CodeRange, CodePosition, Rect } from '{{runtime}}';
            const text = {{JsonSerializer.Serialize(text)}};
            const words = {{JsonSerializer.Serialize(words)}};
            const sessions = {{encoded}};
            const importing = {
              triggerCharacters: [],
              completeAsync: async (document, position) => {
                const items = [];
                words.forEach((word, i) => {
                  const at = new CodePosition(i === words.length - 1 ? position.line : i % 7, 0);
                  const item = new CodeCompletionItem(word).with({
                    sortText: '\0',
                    detail: `N${i}`,
                    additionalEdits: [new CodeTextEdit(new CodeRange(at, at), `using N${i};\n`)],
                  });
                  items.push(i % 3 === 1 ? item.with({ snippet: CodeSnippet.parse(word + '(${1:a}, $2)$0') }) : item);
                  if (i % 3 === 2) items.push(item.with({ detail: 'Twice' }));
                });
                return new CodeCompletionList(items);
              },
              resolveAsync: async (item) => item,
            };
            const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
            const state = (editor) => {
              const completion = editor.completion;
              const first = completion.items.slice(0, 6).map((match) => match.item.label).join(',');
              const line = editor.document.line(editor.caret.line);
              const carets = editor.selections.map((selection) => `${selection.focus.line}:${selection.focus.column}`).join(',');
              const details = completion.items.slice(0, 4).map((match) => match.item.detail ?? '-').join(',');
              const top = Array.from({ length: 8 }, (_, at) => editor.document.line(at)).join('/');
              return `${completion.isOpen ? 'open' : 'shut'}|${completion.selected}|${first}|${editor.caret.line}:${editor.caret.column}|${line}`
                + `|${carets}|${details}|${Math.round(editor.verticalScroll?.offset ?? -1)}|${editor.snippet.isActive ? 'True' : 'False'}`
                + `|${editor.document.lineCount}|${editor.document.text.length}|${top}`;
            };
            for (const session of sessions) {
              const editor = new CodeEditorController(text, CodeLanguages.cSharp);
              editor.completion.providers.push(importing);
              editor.completion.providers.push(new CodeWordCompletionProvider());
              const caret = new CodePosition(session.line, session.column);
              const other = new CodePosition(session.otherLine, session.otherColumn);
              editor.selections = [new CodeRange(caret, caret), new CodeRange(other, other)];
              editor.view = new Rect(0, 200, 400, 300);
              const states = [];
              for (const [typed, key, modifiers] of session.steps) {
                if (typed != null) editor.handleText(typed);
                else editor.handleKey(key, modifiers, 'standard', null);
                await settle();
                states.push(state(editor));
              }
              console.log('=' + JSON.stringify(states));
            }
            """;
    }

    [SkippableFact]
    public void Sessions_WhoseEntriesWriteAboveThem_LeaveTheSameTextCaretsAndView()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Document", "CodeShift.cs")).Replace("\r\n", "\n");
        string[] words = ["Regex", "Timer", "Encoding", "Socket", "Process", "Channel", "Timeout", "Rect"];
        var sessions = ImportSessions(text, words, 80, 2026_12_29);

        var web = JsExecutor.Run(ImportProgram(runtime, text, words, sessions), timeoutMs: 300_000).Split('\n');

        var imported = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunImportingOnDotNet(text, words, sessions[i].Caret, sessions[i].Other, sessions[i].Steps);
            imported += dotnet.Count(state => state.Contains("using N", StringComparison.Ordinal));
            JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])!.Should().Equal(dotnet, $"session {i} is the same on both sides");
        }
        imported.Should().BeGreaterThan(200, "the lines written above are what is compared");
    }

    // ---- a complete answer the word went back past (#1016) ----------------------------------------

    /// <summary>A language server's shape, written once here and once in the program the twin runs: a
    /// COMPLETE answer of its words that begin with the word asked, and what it was asked, with which trigger.</summary>
    private sealed class Prefix(IReadOnlyList<string> words) : ICodeCompletionProvider
    {
        public List<string> Asked { get; } = [];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation)
        {
            var line = document.Line(position.Line);
            var start = position.Column;
            while (start > 0 && CodeDocument.IsWordChar(line[start - 1])) start--;
            var word = line[start..position.Column];
            var trigger = context.Trigger.ToString();
            Asked.Add($"{word}/{char.ToLowerInvariant(trigger[0])}{trigger[1..]}");
            return Task.FromResult(new CodeCompletionList([.. words
                .Where(candidate => candidate.StartsWith(word, StringComparison.Ordinal))
                .Select(candidate => new CodeCompletionItem(candidate))]));
        }
    }

    private static readonly string[] PrefixWords = ["Cobalt", "Code", "Colossus", "Column", "Count", "Counter"];

    /// <summary>The steps: ⌃Space at the end of <c>Col</c>, back past the word and forward again, and a word
    /// typed from nothing, so a list a word opened goes back too.</summary>
    private static readonly string[] PrefixSteps = ["$invoke", "Backspace", "Backspace", "o", "u", "Backspace",
        "Backspace", "Backspace", "C", "o", "l", "Backspace"];

    private static List<string> RunPrefixOnDotNet()
    {
        var editor = new CodeEditorController("Col", CodeLanguages.CSharp);
        var prefix = new Prefix(PrefixWords);
        editor.Completion.Providers.Add(prefix);
        editor.Selection = new CodeRange(editor.Document.End);
        var states = new List<string>();
        foreach (var step in PrefixSteps)
        {
            if (step == "$invoke") editor.Completion.Invoke();
            else if (step.Length == 1) editor.HandleText(step);
            else editor.HandleKey(step, KeyModifiers.None, KeyboardConvention.Standard, null);
            var labels = string.Join(",", editor.Completion.Items.Select(match => match.Item.Label));
            states.Add($"{string.Join(";", prefix.Asked)}|{(editor.Completion.IsOpen ? "open" : "shut")}|{labels}");
        }
        return states;
    }

    /// <summary>
    /// A provider whose complete answer the word went back past is asked again, as the list opened, and the
    /// same on both sides (#1016): what each provider was asked, with which trigger, and the list after
    /// every step.
    /// </summary>
    [SkippableFact]
    public void GoingBackPastTheWordOfACompleteAnswer_AsksAgainAlikeOnBothSides()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var program = $$"""
            import { CodeEditorController, CodeLanguages, CodeCompletionList, CodeCompletionItem, CodeDocument,
              CodeRange } from '{{runtime}}';
            const words = {{JsonSerializer.Serialize(PrefixWords)}};
            const steps = {{JsonSerializer.Serialize(PrefixSteps)}};
            // The program's copy of Prefix, line for line.
            class Prefix {
              constructor() { this.asked = []; this.triggerCharacters = []; }
              completeAsync(document, position, context) {
                const line = document.line(position.line);
                let start = position.column;
                while (start > 0 && CodeDocument.isWordChar(line[start - 1])) start--;
                const word = line.slice(start, position.column);
                this.asked.push(`${word}/${context.trigger}`);
                return Promise.resolve(new CodeCompletionList(words.filter((candidate) => candidate.startsWith(word))
                  .map((candidate) => new CodeCompletionItem(candidate))));
              }
              resolveAsync(item) { return Promise.resolve(item); }
            }
            const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
            const editor = new CodeEditorController('Col', CodeLanguages.cSharp);
            const prefix = new Prefix();
            editor.completion.providers.push(prefix);
            editor.selection = new CodeRange(editor.document.end);
            const states = [];
            for (const step of steps) {
              if (step === '$invoke') editor.completion.invoke();
              else if (step.length === 1) editor.handleText(step);
              else editor.handleKey(step, 0, 'standard', null);
              await settle();
              const labels = editor.completion.items.map((match) => match.item.label).join(',');
              states.push(`${prefix.asked.join(';')}|${editor.completion.isOpen ? 'open' : 'shut'}|${labels}`);
            }
            console.log('=' + JSON.stringify(states));
            """;
        var line = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n').Single(output => output.StartsWith('='));
        var web = JsonSerializer.Deserialize<List<string>>(line.TrimEnd('\r')[1..])!;

        var dotnet = RunPrefixOnDotNet();
        dotnet.Should().Contain(state => state.Contains("Co/invoked", StringComparison.Ordinal),
            "the provider is asked again once the caret goes back past Col");
        web.Should().Equal(dotnet);
    }

    // ---- a provider that answers late (#620) -------------------------------------------------------

    /// <summary>The pseudo-key of a step that has the late provider answer its oldest request.</summary>
    private const string AnswerKey = "$answer";

    /// <summary>
    /// A provider that answers when a step says so, its oldest request first, with the same entries every
    /// time but every third, which offers none: written once here and once in the program the twin runs.
    /// It calls every answer incomplete, so it is asked again as the word changes, each answer for the word
    /// IT was asked for, and an answer of none withdraws what it offered before. It comes FIRST in the
    /// providers, so its entries list before the document's words whenever its answer lands.
    /// </summary>
    private sealed class Late(IReadOnlyList<string> words) : ICodeCompletionProvider
    {
        private readonly List<TaskCompletionSource<CodeCompletionList>> _pending = [];
        private int _answered;

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation)
        {
            var answer = new TaskCompletionSource<CodeCompletionList>();
            _pending.Add(answer);
            return answer.Task;
        }

        /// <summary>Answers the oldest request still owed, when there is one.</summary>
        public void AnswerOldest()
        {
            if (_pending.Count == 0) return;
            var answer = _pending[0];
            _pending.RemoveAt(0);
            IReadOnlyList<string> offered = _answered++ % 3 == 2 ? [] : words;
            answer.SetResult(new CodeCompletionList([.. offered.Select(word => new CodeCompletionItem(word))], true));
        }
    }

    /// <summary>What the list shows after a step, as one line, whether a provider is still out included.</summary>
    private static string LateState(CodeEditorController editor) =>
        $"{(editor.Completion.IsLoading ? "loading" : "idle")}|{State(editor)}";

    /// <summary>The late provider's entries: the document's words, each with a suffix of its own, so none
    /// is one of the word provider's and a word typed matches both.</summary>
    private static List<string> LateWords(string text) =>
    [
        .. text.Split(text.Where(c => !CodeDocument.IsWordChar(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length >= 3 && !char.IsDigit(word[0]))
            .Distinct()
            .OrderBy(word => word, StringComparer.Ordinal)
            .Select(word => word + "Late"),
    ];

    private static List<string> RunLateOnDotNet(string text, IReadOnlyList<string> words, CodePosition caret,
        IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        var late = new Late(words);
        editor.Completion.Providers.Add(late);
        editor.Completion.Providers.Add(new CodeWordCompletionProvider());
        editor.Selection = new CodeRange(caret, caret);
        var states = new List<string>();
        foreach (var step in steps)
        {
            if (step.Key == AnswerKey) late.AnswerOldest();
            else if (step.Text is { } typed) editor.HandleText(typed);
            else editor.HandleKey(step.Key!, (KeyModifiers)step.Modifiers, KeyboardConvention.Standard, null);
            states.Add(LateState(editor));
        }
        return states;
    }

    /// <summary>The sessions of <see cref="Sessions"/>, with the late provider answering at seeded steps.</summary>
    private static List<(CodePosition Caret, List<Step> Steps)> LateSessions(string text, int count, int seed)
    {
        var random = new Random(seed);
        var sessions = new List<(CodePosition, List<Step>)>();
        foreach (var (caret, steps) in Sessions(text, count, seed))
        {
            var answered = new List<Step>();
            foreach (var step in steps)
            {
                answered.Add(step);
                if (random.Next(4) == 0) answered.Add(new Step(null, AnswerKey, 0));
            }
            sessions.Add((caret, answered));
        }
        return sessions;
    }

    private static string LateProgram(string runtime, string text, IReadOnlyList<string> words,
        IReadOnlyList<(CodePosition Caret, List<Step> Steps)> sessions)
    {
        var encoded = JsonSerializer.Serialize(sessions.Select(session => new
        {
            line = session.Caret.Line,
            column = session.Caret.Column,
            steps = session.Steps.Select(step => new object?[] { step.Text, step.Key, step.Modifiers }),
        }));
        return $$"""
            import { CodeEditorController, CodeLanguages, CodeWordCompletionProvider, CodeCompletionList,
              CodeCompletionItem, CodeRange, CodePosition } from '{{runtime}}';
            const text = {{JsonSerializer.Serialize(text)}};
            const words = {{JsonSerializer.Serialize(words)}};
            const sessions = {{encoded}};
            // The program's copy of Late, line for line.
            class Late {
              constructor() { this.pending = []; this.answered = 0; this.triggerCharacters = []; }
              completeAsync() { return new Promise((resolve) => this.pending.push(resolve)); }
              resolveAsync(item) { return Promise.resolve(item); }
              answerOldest() {
                const resolve = this.pending.shift();
                if (resolve === undefined) return;
                const offered = this.answered++ % 3 === 2 ? [] : words;
                resolve(new CodeCompletionList(offered.map((word) => new CodeCompletionItem(word)), true));
              }
            }
            const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
            const state = (editor) => {
              const completion = editor.completion;
              const first = completion.items.slice(0, 6).map((match) => match.item.label).join(',');
              const line = editor.document.line(editor.caret.line);
              return `${completion.isLoading ? 'loading' : 'idle'}|${completion.isOpen ? 'open' : 'shut'}|${completion.selected}|${first}|${editor.caret.line}:${editor.caret.column}|${line}`;
            };
            for (const session of sessions) {
              const editor = new CodeEditorController(text, CodeLanguages.cSharp);
              const late = new Late();
              editor.completion.providers.push(late);
              editor.completion.providers.push(new CodeWordCompletionProvider());
              const caret = new CodePosition(session.line, session.column);
              editor.selection = new CodeRange(caret, caret);
              const states = [];
              for (const [typed, key, modifiers] of session.steps) {
                if (key === '{{AnswerKey}}') late.answerOldest();
                else if (typed != null) editor.handleText(typed);
                else editor.handleKey(key, modifiers, 'standard', null);
                await settle();
                states.push(state(editor));
              }
              console.log('=' + JSON.stringify(states));
            }
            """;
    }

    /// <summary>
    /// The answers one by one (#620) behave the same on both sides: a provider that answers late beside one
    /// that answers at once, its answer landing at seeded steps, after the word it was asked for has been
    /// left as often as while it shows. Read after every step: whether a provider is still out, the list,
    /// what is selected, the caret and the line.
    /// </summary>
    [SkippableFact]
    public void Sessions_WithAProviderThatAnswersLate_ShowTheSameListAfterEveryStep()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Intelligence", "CodeCompletion.cs"))
            .Replace("\r\n", "\n");
        var words = LateWords(text);
        var sessions = LateSessions(text, 60, 2026_10_19);

        var web = JsExecutor.Run(LateProgram(runtime, text, words, sessions), timeoutMs: 300_000).Split('\n');

        var differences = new StringBuilder();
        var count = 0;
        var steps = 0;
        var loading = 0;
        var landed = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunLateOnDotNet(text, words, sessions[i].Caret, sessions[i].Steps);
            steps += dotnet.Count;
            loading += dotnet.Count(state => state.StartsWith("loading|open|", StringComparison.Ordinal));
            landed += dotnet.Count(state => state.Contains("Late,", StringComparison.Ordinal) || state.Contains("Late|", StringComparison.Ordinal));
            var twin = i < web.Length && web[i].StartsWith('=')
                ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])!
                : [];
            var at = Enumerable.Range(0, dotnet.Count).FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
            {
                var keys = string.Join(" ", sessions[i].Steps.Take(at + 1).Select(step => step.Text is { } t ? JsonSerializer.Serialize(t) : $"[{step.Key}+{step.Modifiers}]"));
                differences.Append($"\n  session {i}, step {at} after {keys}:\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
            }
        }

        steps.Should().BeGreaterThan(300, "the sessions are what is compared");
        loading.Should().BeGreaterThan(20, "a list shows the document's words while the late provider is still out");
        landed.Should().BeGreaterThan(20, "the late provider's entries land in a list often enough to compare");
        count.Should().Be(0, $"the answers one by one behave the same on both sides:{differences}");
    }
}
