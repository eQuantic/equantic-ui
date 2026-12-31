using System.Diagnostics;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The code editor offers the same actions, and formats to the same text with the carets on the same code, on both sides
/// (#1122): the C# engine, and its twin in the bundle the Server serves, run by the SDK's embedded Bun.
/// <para>
/// Compared over whole sessions over a real source file with problems in it. Two providers answer the actions: fixes of
/// the problems at the caret, one that cannot run, edits in another document, edits that overlap, one that is completed
/// when it is chosen and one that throws. Two answer the formatting: Roslyn's own of the whole file, which is one edit
/// over all of it, and one by the braces for any other text and for a selection. Seeded steps move the caret, select, add
/// carets, type, undo, fold, open the list by key and by the bulb, walk it, choose, and format. After every one the whole
/// state is read, what is folded included, which a formatting leaves folded.
/// </para>
/// </summary>
public class CodeActionTwinTests
{
    /// <summary>One step: an operation and its arguments, as the program on the web reads them.</summary>
    private sealed record Step(string Op, string? Text, int A, int B);

    private static readonly string Source = Read(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Folding", "CodeFolding.cs"));

    /// <summary>What Roslyn makes of the whole file.</summary>
    private static readonly string Formatted =
        CSharpSyntaxTree.ParseText(Source, new CSharpParseOptions(LanguageVersion.Preview)).GetRoot().NormalizeWhitespace("    ", "\n").ToFullString();

    private static string Read(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

    // ---- the services -----------------------------------------------------------------------------------

    private static string WordAt(CodeDocument document, CodePosition position) => document.TextIn(document.WordAt(position)).Trim();

    /// <summary>The fixes of the problems there, and what can be done to the word at the caret.</summary>
    private sealed class Fixes(Action ran) : ICodeActionProvider
    {
        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation)
        {
            var found = new List<CodeAction>();
            foreach (var problem in request.Problems)
                found.Add(new CodeAction("Fix " + problem.Message)
                {
                    Kind = CodeActionKind.QuickFix,
                    IsPreferred = problem.Message.Length % 2 == 0,
                    Edits = [new CodeDocumentEdit([new CodeTextEdit(problem.Range, "repaired")])],
                });
            var at = request.Range.Start;
            var word = WordAt(request.Document, at);
            if (word.Length > 0)
            {
                var range = request.Document.WordAt(at);
                found.Add(new CodeAction("Repeat " + word)
                {
                    Kind = CodeActionKind.Rewrite,
                    DisabledReason = request.Range.IsEmpty && at.Column % 3 == 0 ? "Not from here" : null,
                    Edits = [new CodeDocumentEdit([new CodeTextEdit(range, word + "\n" + word), new CodeTextEdit(new CodeRange(CodePosition.Start), "// ")])],
                });
                found.Add(new CodeAction("Move " + word)
                {
                    Kind = CodeActionKind.Move,
                    Edits = [new CodeDocumentEdit([new CodeTextEdit(range, "")]), new CodeDocumentEdit([new CodeTextEdit(range, word)]) { Document = "Other.cs" }],
                    Run = ran,
                });
                if (request.Trigger == CodeActionTrigger.Invoked)
                    found.Add(new CodeAction("Overlap") { Edits = [new CodeDocumentEdit([new CodeTextEdit(range, "a"), new CodeTextEdit(range, "b")])] });
            }
            return Task.FromResult<IReadOnlyList<CodeAction>>(found);
        }
    }

    /// <summary>An action whose edits come when it is chosen, and nothing but a failure on every seventh line.</summary>
    private sealed class Late : ICodeActionProvider
    {
        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation)
        {
            if (request.Range.Start.Line % 7 == 0) throw new InvalidOperationException("It fell over.");
            var word = WordAt(request.Document, request.Range.Start);
            return Task.FromResult<IReadOnlyList<CodeAction>>(word.Length == 0 ? []
                : [new CodeAction("Extract " + word) { Kind = CodeActionKind.Extract, Data = request.Range }]);
        }

        public Task<CodeAction> ResolveActionAsync(CodeAction action, CancellationToken cancellation) => Task.FromResult(action with
        {
            Edits = [new CodeDocumentEdit([new CodeTextEdit((CodeRange)action.Data!, "Taken()")])],
        });
    }

    /// <summary>Roslyn's, of the one text it formatted, and null of any other.</summary>
    private sealed class Whole : ICodeFormattingProvider
    {
        public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeTextEdit>?>(request.Range is null && request.Document.Text == Source
                ? [new CodeTextEdit(new CodeRange(CodePosition.Start, request.Document.End), Formatted)]
                : null);
    }

    /// <summary>Indents by the braces over each line, whole lines answered in one edit.</summary>
    private sealed class Braces : ICodeFormattingProvider
    {
        public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation)
        {
            var document = request.Document;
            var first = request.Range is { } range ? range.Start.Line : 0;
            var last = request.Range is { } until ? until.End.Line : document.LineCount - 1;
            var depth = 0;
            var lines = new List<string>();
            for (var i = 0; i <= last; i++)
            {
                var text = document.Line(i).Trim(' ');
                if (text.StartsWith('}')) depth--;
                if (i >= first) lines.Add(text.Length == 0 ? "" : new string(' ', Math.Max(0, depth) * request.IndentWidth) + text);
                if (text.EndsWith('{')) depth++;
            }
            return Task.FromResult<IReadOnlyList<CodeTextEdit>?>([new CodeTextEdit(
                new CodeRange(new CodePosition(first, 0), new CodePosition(last, document.Line(last).Length)), string.Join("\n", lines))]);
        }
    }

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

    private static string State(CodeEditorController editor, bool claimed, List<string> asked, int ran, int failed)
    {
        var actions = editor.Actions;
        var items = string.Join(";", actions.Items.Select(item => $"{item.Title}{item.Kind}{(item.IsPreferred ? 1 : 0)}{item.DisabledReason ?? "-"}"));
        return $"{(claimed ? 1 : 0)}|{string.Join(",", editor.Selections.Select(Describe))}"
            + $"|{(actions.IsOffering ? 1 : 0)}|{(actions.IsOpen ? 1 : 0)}|{actions.Selected}|{actions.Items.Count}|{Hash(items.ToLowerInvariant())}"
            + $"|{(actions.NothingAt is { } at ? $"{at.Line}:{at.Column}" : "-")}|{(editor.Formatting.IsFormatting ? 1 : 0)}"
            + $"|{Hash(string.Join(";", asked))}|{ran}|{failed}"
            + $"|{string.Join(",", editor.Folding.Collapses.Select(fold => $"{fold.FirstLine}-{fold.LastLine}"))}|{editor.Document.LineCount}|{Hash(editor.Document.Text)}";
    }

    private static List<string> RunOnDotNet(IReadOnlyList<(int Line, int From, int To)> problems, IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(Source, CodeLanguages.CSharp);
        int ran = 0, failed = 0;
        var asked = new List<string>();
        editor.Diagnostics.Report(problems.Select((at, i) => new CodeDiagnostic(
            new CodeRange(new CodePosition(at.Line, at.From), new CodePosition(at.Line, at.To)), $"problem {i}")));
        editor.Actions.Providers.Add(new Late());
        editor.Actions.Providers.Add(new Fixes(() => ran++));
        editor.Actions.Delay = TimeSpan.Zero;
        editor.Actions.Enabled = true;
        editor.Folding.Delay = TimeSpan.Zero;
        editor.Actions.Failed += _ => failed++;
        editor.Formatting.Providers.Add(new Whole());
        editor.Formatting.Providers.Add(new Braces());
        editor.EditRequested += documents =>
        {
            foreach (var document in documents)
                asked.Add($"{document.Document}:{string.Join(",", document.Edits.Select(edit => $"{Describe(edit.Range)}{edit.Text}"))}");
        };
        var keyboard = TestKeyboard.On(editor.FocusNode);
        bool Run(Step step)
        {
            switch (step.Op)
            {
                case "caret": editor.Selection = new CodeRange(new CodePosition(step.A, step.B)); return true;
                case "select": editor.Selection = new CodeRange(new CodePosition(step.A, step.B), new CodePosition(step.A + 6, 4)); return true;
                case "key": return editor.HandleKey(step.Text!, (KeyModifiers)step.A, KeyboardConvention.Standard, null);
                case "type": return editor.HandleText(step.Text!);
                case "bulb": return editor.Actions.Open();
                case "pick": return editor.Actions.Select(step.A) && editor.Actions.Accept();
                case "focus":
                    if (step.A == 1) keyboard.MovesTo(editor.FocusNode);
                    else keyboard.Leaves();
                    return true;
                case "readOnly": editor.ReadOnly = step.A == 1; return true;
                case "fold": return editor.Folding.Fold(step.A);
                default: throw new InvalidOperationException(step.Op);
            }
        }
        var states = new List<string>();
        foreach (var step in steps)
        {
            var claimed = Run(step);
            states.Add(State(editor, claimed, asked, ran, failed));
        }
        return states;
    }

    // ---- the sessions -----------------------------------------------------------------------------------

    private static readonly Step ShowList = new("key", ".", (int)KeyModifiers.Command, 0);
    private static readonly Step Undo = new("key", "z", (int)KeyModifiers.Command, 0);

    private static (List<(int Line, int From, int To)> Problems, List<List<Step>> Sessions) Seeded(int count, int seed)
    {
        var random = new Random(seed);
        var document = CodeDocument.FromText(Source);
        CodeRange Name()
        {
            while (true)
            {
                var line = random.Next(document.LineCount);
                if (document.Line(line).Length == 0) continue;
                var word = document.WordAt(new CodePosition(line, random.Next(document.Line(line).Length)));
                if (document.TextIn(word).Trim().Length > 0) return word;
            }
        }
        var problems = Enumerable.Range(0, 60).Select(_ => Name()).Select(word => (word.Start.Line, word.Start.Column, word.End.Column)).ToList();
        Step Caret()
        {
            if (random.Next(6) == 0) return new Step("caret", null, random.Next(document.LineCount), random.Next(60));
            if (random.Next(2) == 0)
            {
                var (line, from, to) = problems[random.Next(problems.Count)];
                return new Step("caret", null, line, random.Next(from, to + 1));
            }
            var word = Name();
            return new Step(random.Next(6) == 0 ? "select" : "caret", null, word.Start.Line, random.Next(word.Start.Column, word.End.Column + 1));
        }
        var sessions = new List<List<Step>>();
        for (var s = 0; s < count; s++)
        {
            var steps = new List<Step>();
            for (var step = random.Next(6, 16); step > 0; step--)
            {
                switch (random.Next(20))
                {
                    case < 4: steps.Add(Caret()); break;
                    case < 11:
                        steps.Add(Caret());
                        steps.Add(random.Next(3) == 0 ? new Step("bulb", null, 0, 0) : ShowList);
                        for (var move = random.Next(4); move > 0; move--)
                            steps.Add(new Step("key", random.Next(4) == 0 ? "ArrowUp" : "ArrowDown", 0, 0));
                        steps.Add(random.Next(6) switch
                        {
                            0 => new Step("key", "Escape", 0, 0),
                            1 => new Step("key", "ArrowRight", 0, 0),
                            2 => new Step("pick", null, random.Next(5), 0),
                            _ => new Step("key", "Enter", 0, 0),
                        });
                        if (random.Next(3) > 0) steps.Add(Undo);
                        break;
                    case < 15:
                        // The whole file is Roslyn's while the text is the one it formatted.
                        if (random.Next(3) == 0) steps.Add(new Step("key", "d", (int)KeyModifiers.Command, 0));
                        for (var fold = random.Next(4); fold > 0; fold--) steps.Add(new Step("fold", null, random.Next(document.LineCount), 0));
                        if (random.Next(2) == 0) steps.Add(new Step("key", "F", (int)(KeyModifiers.Shift | KeyModifiers.Alt), 0));
                        else
                        {
                            steps.Add(new Step("key", "k", (int)KeyModifiers.Command, 0));
                            steps.Add(new Step("key", "f", (int)KeyModifiers.Command, 0));
                        }
                        if (random.Next(4) > 0) steps.Add(Undo);
                        break;
                    case < 17: steps.Add(Undo); break;
                    case < 18: steps.Add(new Step("type", random.Next(3) == 0 ? "\n" : "x", 0, 0)); break;
                    case < 19:
                        steps.Add(new Step("focus", null, 0, 0));
                        steps.Add(Caret());
                        steps.Add(new Step("focus", null, 1, 0));
                        break;
                    default:
                        steps.Add(new Step("readOnly", null, 1, 0));
                        steps.Add(ShowList);
                        steps.Add(new Step("readOnly", null, 0, 0));
                        break;
                }
            }
            sessions.Add(steps);
        }
        return (problems, sessions);
    }

    private static string SessionProgram(string runtime, IReadOnlyList<(int Line, int From, int To)> problems,
        IReadOnlyList<List<Step>> sessions) => $$"""
        import { $eq$time$timeSpan, CodeAction, CodeDiagnostic, CodeDocumentEdit, CodeEditorController, CodeLanguages, CodePosition, CodeRange,
          CodeTextEdit, FocusAttachment, FocusManager, Rect, TraversalStop } from '{{runtime}}';
        const text = {{JsonSerializer.Serialize(Source)}};
        const formatted = {{JsonSerializer.Serialize(Formatted)}};
        const problems = {{JsonSerializer.Serialize(problems.Select(at => new[] { at.Line, at.From, at.To }))}};
        const sessions = {{JsonSerializer.Serialize(sessions.Select(steps => steps.Select(step => new object?[] { step.Op, step.Text, step.A, step.B })))}};
        const hash = (text) => {
          let hash = 17;
          for (let i = 0; i < text.length; i++) hash = (Math.imul(hash, 31) + text.charCodeAt(i)) | 0;
          return hash;
        };
        // An answer arrives on a later turn on the web: every step waits for one.
        const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
        const describe = (r) => `${r.anchor.line}:${r.anchor.column}>${r.focus.line}:${r.focus.column}`;
        const wordAt = (document, position) => document.textIn(document.wordAt(position)).trim();
        const action = (title, kind, more = {}) => Object.assign(new CodeAction(title), { kind, ...more });
        const here = (...edits) => new CodeDocumentEdit(edits);
        const late = {
          actionsAsync(request) {
            if (request.range.start.line % 7 === 0) throw new Error('It fell over.');
            const word = wordAt(request.document, request.range.start);
            return Promise.resolve(word.length === 0 ? [] : [action('Extract ' + word, 'extract', { data: request.range })]);
          },
          resolveActionAsync: async (chosen) => chosen.with({ edits: [here(new CodeTextEdit(chosen.data, 'Taken()'))] }),
        };
        const fixes = (ran) => ({
          async actionsAsync(request) {
            const found = request.problems.map((problem) => action('Fix ' + problem.message, 'quickFix', {
              isPreferred: problem.message.length % 2 === 0,
              edits: [here(new CodeTextEdit(problem.range, 'repaired'))],
            }));
            const at = request.range.start;
            const word = wordAt(request.document, at);
            if (word.length > 0) {
              const range = request.document.wordAt(at);
              found.push(action('Repeat ' + word, 'rewrite', {
                disabledReason: request.range.isEmpty && at.column % 3 === 0 ? 'Not from here' : null,
                edits: [here(new CodeTextEdit(range, word + '\n' + word), new CodeTextEdit(new CodeRange(CodePosition.start), '// '))],
              }));
              const other = here(new CodeTextEdit(range, word));
              other.document = 'Other.cs';
              found.push(action('Move ' + word, 'move', { edits: [here(new CodeTextEdit(range, '')), other], run: ran }));
              if (request.trigger === 'invoked')
                found.push(action('Overlap', 'other', { edits: [here(new CodeTextEdit(range, 'a'), new CodeTextEdit(range, 'b'))] }));
            }
            return found;
          },
          resolveActionAsync: async (chosen) => chosen,
        });
        const whole = {
          formatAsync: async (request) => request.range == null && request.document.text === text
            ? [new CodeTextEdit(new CodeRange(CodePosition.start, request.document.end), formatted)] : null,
        };
        const braces = {
          async formatAsync(request) {
            const { document } = request;
            const first = request.range ? request.range.start.line : 0;
            const last = request.range ? request.range.end.line : document.lineCount - 1;
            let depth = 0;
            const lines = [];
            for (let i = 0; i <= last; i++) {
              const line = document.line(i).replace(/^ +| +$/g, '');
              if (line.startsWith('}')) depth--;
              if (i >= first) lines.push(line.length === 0 ? '' : ' '.repeat(Math.max(0, depth) * request.indentWidth) + line);
              if (line.endsWith('{')) depth++;
            }
            return [new CodeTextEdit(new CodeRange(new CodePosition(first, 0), new CodePosition(last, document.line(last).length)), lines.join('\n'))];
          },
        };
        for (const steps of sessions) {
          const editor = new CodeEditorController(text, CodeLanguages.cSharp);
          let ran = 0;
          let failed = 0;
          const asked = [];
          editor.diagnostics.report(problems.map(([line, from, to], i) =>
            new CodeDiagnostic(new CodeRange(new CodePosition(line, from), new CodePosition(line, to)), `problem ${i}`)));
          editor.actions.providers.push(late, fixes(() => ran++));
          editor.actions.delay = $eq$time$timeSpan.zero;
          editor.actions.enabled = true;
          editor.folding.delay = $eq$time$timeSpan.zero;
          editor.actions.failed = () => failed++;
          editor.formatting.providers.push(whole, braces);
          editor.editRequested = (documents) => {
            for (const one of documents)
              asked.push(`${one.document}:${one.edits.map((edit) => `${describe(edit.range)}${edit.text}`).join(',')}`);
          };
          const keyboard = new FocusManager(false, () => new Rect(0, 0, 0, 0));
          keyboard.attach([new TraversalStop(editor.focusNode, [new FocusAttachment(editor.focusNode, null, false)], true)]);
          keyboard.focused(editor.focusNode);
          await settle();
          const states = [];
          for (const [op, typed, a, b] of steps) {
            let claimed = true;
            switch (op) {
              case 'caret': editor.selection = new CodeRange(new CodePosition(a, b)); break;
              case 'select': editor.selection = new CodeRange(new CodePosition(a, b), new CodePosition(a + 6, 4)); break;
              case 'key': claimed = editor.handleKey(typed, a, 'standard', null); break;
              case 'type': claimed = editor.handleText(typed); break;
              case 'bulb': claimed = editor.actions.open(); break;
              case 'pick': claimed = editor.actions.select(a) && editor.actions.accept(); break;
              case 'focus': keyboard.focused(a === 1 ? editor.focusNode : null); break;
              case 'readOnly': editor.readOnly = a === 1; break;
              case 'fold': claimed = editor.folding.fold(a); break;
            }
            await settle();
            const { actions } = editor;
            const items = actions.items.map((item) => `${item.title}${item.kind}${item.isPreferred ? 1 : 0}${item.disabledReason ?? '-'}`).join(';');
            const at = actions.nothingAt;
            states.push(`${claimed ? 1 : 0}|${editor.selections.map(describe).join(',')}`
              + `|${actions.isOffering ? 1 : 0}|${actions.isOpen ? 1 : 0}|${actions.selected}|${actions.items.length}|${hash(items.toLowerCase())}`
              + `|${at ? `${at.line}:${at.column}` : '-'}|${editor.formatting.isFormatting ? 1 : 0}`
              + `|${hash(asked.join(';'))}|${ran}|${failed}`
              + `|${editor.folding.collapses.map((fold) => `${fold.firstLine}-${fold.lastLine}`).join(',')}|${editor.document.lineCount}|${hash(editor.document.text)}`);
          }
          console.log('=' + JSON.stringify(states));
        }
        """;

    [SkippableFact]
    public void Sessions_OfferTheSameActions_AndFormatToTheSameText()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var (problems, sessions) = Seeded(150, 2026_12_23);

        var web = JsExecutor.Run(SessionProgram(runtime, problems, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        int count = 0, written = 0, nothing = 0, formatted = 0, folds = 0, elsewhere = 0, failures = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(problems, sessions[i]);
            for (var step = 1; step < dotnet.Count; step++)
            {
                var (before, after) = (dotnet[step - 1].Split('|'), dotnet[step].Split('|'));
                var edited = before[^1] != after[^1];
                if (after[7] != "-" && before[7] == "-") nothing++;
                if (after[10] != before[10]) elsewhere++;
                if (after[11] != before[11]) failures++;
                if (edited && before[3] == "1") written++;
                if (!edited || sessions[i][step].Text is not ("F" or "f")) continue;
                formatted++;
                if (after[12].Length > 0) folds++;
            }
            var twin = i < web.Count ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])! : [];
            var at = Enumerable.Range(0, dotnet.Count).FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
            {
                var done = string.Join(" ", sessions[i].Take(at + 1).Select(step => $"[{step.Op} {step.Text} {step.A} {step.B}]"));
                differences.Append($"\n  session {i}, step {at} after {done}:"
                    + $"\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
            }
        }

        count.Should().Be(0, $"an action and a formatting are the same on both sides:{differences}");
        written.Should().BeGreaterThan(150, "actions are chosen often enough to compare");
        elsewhere.Should().BeGreaterThan(20, "some of them edit another document and run something");
        nothing.Should().BeGreaterThan(5, "nothing is offered at some places");
        failures.Should().BeGreaterThan(50, "a provider throws on some lines, and some edits overlap");
        formatted.Should().BeGreaterThan(80, "the code is formatted often enough to compare");
        folds.Should().BeGreaterThan(30, "some of it with code folded, which stays so");
    }
}
