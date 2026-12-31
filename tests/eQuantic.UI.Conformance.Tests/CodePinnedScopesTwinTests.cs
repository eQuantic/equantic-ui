using System.Globalization;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The same lines are pinned over the code, at the same place, on both sides (#1126): the C# engine, and its twin in the
/// bundle the Server serves, run by the SDK's embedded Bun.
/// <para>
/// Compared over whole sessions over a real source file, whose declarations each side reads from the braces of the text there
/// is. Seeded steps scroll by a fraction of a line, make the view taller and shorter, fold, write and delete, undo and redo,
/// go to a scope, and leave the symbols unanswered while the text changes. After every one, the lines pinned and where,
/// what covers a line, the caret and where the view was brought to are compared.
/// </para>
/// </summary>
public class CodePinnedScopesTwinTests
{
    private sealed record Step(string Op, string? Text, int A, int B, int C, int D);

    private static readonly string Source = File.ReadAllText(
        Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Folding", "CodeFolding.cs")).Replace("\r\n", "\n");

    /// <summary>Declares a scope for each brace that opens a line, named by the line over it and ending where a brace
    /// closes at the same column, in a flat list.</summary>
    private sealed class Service : ICodeSymbolProvider
    {
        private readonly List<(CodeDocument Document, TaskCompletionSource<IReadOnlyList<CodeSymbol>> Answer)> _asked = [];
        private bool _held;

        public int Asked;

        public Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation)
        {
            Asked++;
            if (!_held) return Task.FromResult<IReadOnlyList<CodeSymbol>>(Answer(document));
            var answer = new TaskCompletionSource<IReadOnlyList<CodeSymbol>>();
            _asked.Add((document, answer));
            return answer.Task;
        }

        public void Hold() => _held = true;

        public void Release()
        {
            _held = false;
            var asked = _asked.ToList();
            _asked.Clear();
            foreach (var (document, answer) in asked) answer.SetResult(Answer(document));
        }

        private static List<CodeSymbol> Answer(CodeDocument document)
        {
            var symbols = new List<CodeSymbol>();
            for (var line = 1; line < document.LineCount; line++)
            {
                var column = document.Line(line).IndexOf('{');
                if (column < 0 || document.Line(line).Trim(' ') != "{") continue;
                var end = line + 1;
                while (end < document.LineCount && document.Line(end).IndexOf('}') != column) end++;
                var name = new CodePosition(line - 1, Math.Min(column + 2, document.Line(line - 1).Length));
                symbols.Add(new CodeSymbol("s" + line, CodeSymbolKind.Method,
                    new CodeRange(new CodePosition(line - 1, 0), new CodePosition(end, line % 3 == 0 ? 0 : column + 1)), new CodeRange(name)));
            }
            return symbols;
        }
    }

    private static string State(CodeEditorController editor, Service service, int changes)
    {
        string Said(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
        var lines = string.Join(" ", editor.PinnedScopes.Lines.Select(line => $"{line.Line}@{Said(line.Top)}"));
        var top = editor.Grid.LineAt(editor.View.Y);
        var over = string.Join(",", Enumerable.Range(top, 6).Select(line => Said(editor.PinnedScopes.HeightOver(line))));
        return $"{lines}|{over}|{service.Asked}|{changes}|{editor.Caret.Line}:{editor.Caret.Column}|{Said(editor.View.Y)}|{editor.Grid.Rows?.RowCount ?? -1}";
    }

    private static List<string> RunOnDotNet(IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(Source, CodeLanguages.CSharp) { Grid = new CodeGrid(new Point(4, 8), new Size(10, 20)) };
        var service = new Service();
        var changes = 0;
        editor.PinnedScopes.Delay = TimeSpan.Zero;
        editor.Folding.Delay = TimeSpan.Zero;
        editor.PinnedScopes.Changed += () => changes++;
        editor.Symbols.Providers.Add(service);
        editor.View = new Rect(0, 0, 400, 400);
        editor.PinnedScopes.Enabled = true;
        var states = new List<string>();
        foreach (var step in steps)
        {
            var range = new CodeRange(new CodePosition(step.A, step.B), new CodePosition(step.C, step.D));
            switch (step.Op)
            {
                case "write": editor.Apply(range, step.Text!); break;
                case "undo": editor.Undo(); break;
                case "redo": editor.Redo(); break;
                case "view": editor.View = new Rect(0, step.A * 0.25f, 400, step.B * 20); break;
                case "go": editor.PinnedScopes.GoTo(step.A); break;
                case "fold": editor.Folding.Toggle(step.A); break;
                case "most": editor.PinnedScopes.Most = step.A; break;
                case "hold": service.Hold(); break;
                case "release": service.Release(); break;
                default: throw new InvalidOperationException(step.Op);
            }
            states.Add(State(editor, service, changes));
        }
        return states;
    }

    private static readonly string[] Written = ["x", "\n", "a\nb", "\n        {\n            Next(at);\n            Next(at);\n        }\n", "    ", "{", "}", "é"];

    private static List<List<Step>> Seeded(int count, int seed)
    {
        var random = new Random(seed);
        var lines = Source.Split('\n');
        var scopes = Enumerable.Range(1, lines.Length - 1).Where(line => lines[line].Trim(' ') == "{").ToList();
        var sessions = new List<List<Step>>();
        for (var s = 0; s < count; s++)
        {
            var steps = new List<Step>();
            var first = random.Next(scopes.Count - 6);
            int Line() => Math.Clamp(scopes[first + random.Next(6)] + random.Next(-3, 9), 0, lines.Length - 2);
            // In quarters of a dp, so the view starts inside a line as often as on one.
            Step View() => new("view", null, Line() * 80 + 32 + random.Next(0, 5) * 17, random.Next(4) == 0 ? random.Next(0, 9) : random.Next(12, 50), 0, 0);
            steps.Add(View());
            for (var step = random.Next(8, 18); step > 0; step--)
            {
                var line = Line();
                switch (random.Next(20))
                {
                    case < 8: steps.Add(View()); break;
                    case < 11: steps.Add(new Step("write", Written[random.Next(Written.Length)], line, random.Next(12), line, random.Next(12))); break;
                    case < 12: steps.Add(new Step("write", "", line, 0, line + random.Next(1, 5), 0)); break;
                    case < 13: steps.Add(new Step(random.Next(3) == 0 ? "redo" : "undo", null, 0, 0, 0, 0)); break;
                    case < 15: steps.Add(new Step("go", null, scopes[first + random.Next(6)] - 1, 0, 0, 0)); break;
                    case < 17: steps.Add(new Step("fold", null, scopes[first + random.Next(6)], 0, 0, 0)); break;
                    case < 18: steps.Add(new Step("most", null, random.Next(0, 7), 0, 0, 0)); break;
                    default:
                        steps.Add(new Step("hold", null, 0, 0, 0, 0));
                        for (var typed = random.Next(1, 4); typed > 0; typed--)
                        {
                            var at = Line();
                            steps.Add(new Step("write", Written[random.Next(Written.Length)], at, random.Next(8), at, random.Next(8)));
                            steps.Add(View());
                        }
                        steps.Add(new Step("release", null, 0, 0, 0, 0));
                        break;
                }
            }
            sessions.Add(steps);
        }
        return sessions;
    }

    private static string Program(string runtime, IReadOnlyList<List<Step>> sessions) => $$"""
        import { $eq, CodeEditorController, CodeGrid, CodeLanguages, CodePosition, CodeRange, CodeSymbol, Point, Rect, Size } from '{{runtime}}';
        const text = {{JsonSerializer.Serialize(Source)}};
        const sessions = {{JsonSerializer.Serialize(sessions.Select(steps => steps.Select(step => new object?[] { step.Op, step.Text, step.A, step.B, step.C, step.D })))}};
        // An answer arrives on a later turn on the web: every step waits for one.
        const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
        const answer = (document) => {
          const symbols = [];
          for (let line = 1; line < document.lineCount; line++) {
            const column = document.line(line).indexOf('{');
            if (column < 0 || document.line(line).replace(/^ +| +$/g, '') !== '{') continue;
            let end = line + 1;
            while (end < document.lineCount && document.line(end).indexOf('}') !== column) end++;
            const name = new CodePosition(line - 1, Math.min(column + 2, document.line(line - 1).length));
            symbols.push(new CodeSymbol('s' + line, 'method',
              new CodeRange(new CodePosition(line - 1, 0), new CodePosition(end, line % 3 === 0 ? 0 : column + 1)), new CodeRange(name)));
          }
          return symbols;
        };
        const said = (value) => String(Math.round(value * 1000) / 1000);
        for (const steps of sessions) {
          const editor = new CodeEditorController(text, CodeLanguages.cSharp);
          editor.grid = new CodeGrid(new Point(4, 8), new Size(10, 20));
          let held = false;
          let waiting = [];
          let asked = 0;
          let changes = 0;
          editor.pinnedScopes.delay = $eq.time.timeSpan.zero;
          editor.folding.delay = $eq.time.timeSpan.zero;
          editor.pinnedScopes.changed = () => changes++;
          editor.symbols.providers.push({
            symbolsAsync(document) {
              asked++;
              return held ? new Promise((resolve) => waiting.push(() => resolve(answer(document)))) : Promise.resolve(answer(document));
            },
          });
          editor.view = new Rect(0, 0, 400, 400);
          editor.pinnedScopes.enabled = true;
          await settle();
          const states = [];
          for (const [op, typed, a, b, c, d] of steps) {
            switch (op) {
              case 'write': editor.apply(new CodeRange(new CodePosition(a, b), new CodePosition(c, d)), typed); break;
              case 'undo': editor.undo(); break;
              case 'redo': editor.redo(); break;
              case 'view': editor.view = new Rect(0, a * 0.25, 400, b * 20); break;
              case 'go': editor.pinnedScopes.goTo(a); break;
              case 'fold': editor.folding.toggle(a); break;
              case 'most': editor.pinnedScopes.most = a; break;
              case 'hold': held = true; break;
              case 'release': {
                held = false;
                const all = waiting;
                waiting = [];
                for (const one of all) one();
                break;
              }
            }
            await settle();
            const lines = editor.pinnedScopes.lines.map((line) => `${line.line}@${said(line.top)}`).join(' ');
            const top = editor.grid.lineAt(editor.view.y);
            const over = [0, 1, 2, 3, 4, 5].map((at) => said(editor.pinnedScopes.heightOver(top + at))).join(',');
            states.push(`${lines}|${over}|${asked}|${changes}|${editor.caret.line}:${editor.caret.column}|${said(editor.view.y)}|${editor.grid.rows?.rowCount ?? -1}`);
          }
          console.log('=' + JSON.stringify(states));
        }
        """;

    [SkippableFact]
    public void Sessions_OverARealFile_PinTheSameLinesInTheSamePlaces()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var sessions = Seeded(200, 2026_12_22);

        var web = JsExecutor.Run(Program(runtime, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        int count = 0, pinned = 0, pushed = 0, distinct = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(sessions[i]);
            distinct += dotnet.Distinct().Count();
            pinned += dotnet.Count(state => state.Split('|')[0].Contains(' '));
            pushed += dotnet.Count(state => state.Split('|')[0].Split(' ').Any(line => line.Contains('.')));
            var twin = i < web.Count ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])! : [];
            var at = Enumerable.Range(0, dotnet.Count).FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
            {
                var done = string.Join(" ", sessions[i].Take(at + 1).Select(step => $"[{step.Op} {step.Text} {step.A}:{step.B} {step.C}:{step.D}]"));
                differences.Append($"\n  session {i}, step {at} after {done}:"
                    + $"\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
            }
        }

        count.Should().Be(0, $"both sides pin the same lines:{differences}");
        pinned.Should().BeGreaterThan(1_000, "most of the views are two scopes deep or more");
        pushed.Should().BeGreaterThan(60, "and some have a scope's end pushing its line away");
        distinct.Should().BeGreaterThan(2_000, "the sessions reach many states");
    }
}
