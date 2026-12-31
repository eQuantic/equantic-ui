using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a language service says inside the lines stands in the same cells on both sides (#1124): the C# engine, and its twin
/// in the bundle the Server serves, run by the SDK's embedded Bun.
/// <para>
/// Compared over whole sessions over a real source file, whose hints are read off its text: a name before the first
/// argument of every call, and a type after every <c>var</c>'s name. Seeded steps scroll, type at and around the hints,
/// delete, edit at several carets, undo and redo, move the caret by keys and by presses, and hold the service's answer
/// while more is typed. After every one the questions asked and their lines, every hinted line's map, the widest line, the
/// carets and the selection's bands are compared.
/// </para>
/// </summary>
public class CodeInlayHintsTwinTests
{
    /// <summary>One step: an operation and its arguments, as the program on the web reads them.</summary>
    private sealed record Step(string Op, string? Text, int A, int B, int C, int D);

    private static readonly string Source = File.ReadAllText(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code",
        "Intelligence", "CodeCompletion.cs")).Replace("\r\n", "\n");

    private static readonly Regex Calls = new(@"([A-Za-z_]+)\((?=[A-Za-z0-9_""'(-])");

    private static readonly Regex Vars = new(@"var ([A-Za-z_]+)");

    // ---- the service ------------------------------------------------------------------------------------

    /// <summary>Answers the hints of the lines it is asked about. While held it answers nothing until it is let go.</summary>
    private sealed class Service : ICodeInlayHintProvider
    {
        private readonly List<(CodeDocument Document, CodeRange Range, TaskCompletionSource<IReadOnlyList<CodeInlayHint>?> Answer)> _asked = [];
        private bool _held;

        public string Asked = "";

        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation)
        {
            Asked += $"{range.Start.Line}-{range.End.Line} ";
            if (!_held) return Task.FromResult<IReadOnlyList<CodeInlayHint>?>(Answer(document, range));
            var answer = new TaskCompletionSource<IReadOnlyList<CodeInlayHint>?>();
            _asked.Add((document, range, answer));
            return answer.Task;
        }

        public void Hold() => _held = true;

        public void Release()
        {
            _held = false;
            var asked = _asked.ToList();
            _asked.Clear();
            foreach (var (document, range, answer) in asked) answer.SetResult(Answer(document, range));
        }

        private static List<CodeInlayHint> Answer(CodeDocument document, CodeRange range)
        {
            var hints = new List<CodeInlayHint>();
            for (var line = range.Start.Line; line <= range.End.Line; line++)
            {
                foreach (Match call in Calls.Matches(document.Line(line)))
                    hints.Add(new CodeInlayHint(new CodePosition(line, call.Index + call.Length), call.Groups[1].Value + ":", CodeInlayHintKind.Parameter)
                        { SpaceAfter = call.Index % 2 == 0 });
                foreach (Match name in Vars.Matches(document.Line(line)))
                    hints.Add(new CodeInlayHint(new CodePosition(line, name.Index + name.Length), ": " + name.Groups[1].Value)
                        { SpaceBefore = name.Index % 3 == 0 });
            }
            return hints;
        }
    }

    // ---- the state after a step -------------------------------------------------------------------------

    private static string State(CodeEditorController editor, Service service, int changes)
    {
        var hash = 17;
        void Add(int part) => hash = unchecked(hash * 31 + part);
        var last = -1;
        foreach (var hint in editor.InlayHints.Items)
        {
            Add(hint.Position.Line);
            Add(hint.Position.Column);
            Add(hint.Cells);
            if (hint.Position.Line == last) continue;
            last = hint.Position.Line;
            var cells = editor.CellsOf(last);
            for (var column = 0; column <= cells.Text.Length; column++)
            {
                Add(cells.CellOf(column));
                Add(cells.StartOf(column));
                Add(cells.EndOf(column));
            }
            for (var cell = 0; cell < cells.Width; cell++)
            {
                Add(cells.ColumnAt(cell + 0.75f));
                Add(cells.ColumnUnder(cell + 0.25f));
            }
        }
        var bands = editor.SelectionBandsIn(0, editor.Document.LineCount - 1).Select(band => $"{(int)band.X},{(int)band.Y},{(int)band.Width}");
        var caret = editor.CaretRect(editor.Caret);
        return $"{service.Asked}|{changes}|{editor.InlayHints.Items.Count}|{hash}|{editor.WidestLine}|{(int)caret.X},{(int)caret.Y}|{string.Join(" ", bands)}";
    }

    private static List<string> RunOnDotNet(IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(Source, CodeLanguages.CSharp) { Grid = new CodeGrid(Point.Zero, new Size(10, 20)) };
        var service = new Service();
        var changes = 0;
        editor.InlayHints.Delay = TimeSpan.Zero;
        editor.InlayHints.ViewDelay = TimeSpan.Zero;
        editor.InlayHints.Changed += () => changes++;
        editor.InlayHints.Providers.Add(service);
        editor.View = new Rect(0, 0, 400, 400);
        editor.InlayHints.Enabled = true;
        var states = new List<string>();
        foreach (var step in steps)
        {
            var range = new CodeRange(new CodePosition(step.A, step.B), new CodePosition(step.C, step.D));
            switch (step.Op)
            {
                case "write": editor.Apply(range, step.Text!); break;
                case "carets":
                    editor.Selections = [new CodeRange(range.Start), new CodeRange(range.End)];
                    editor.Insert(step.Text!);
                    break;
                case "undo": editor.Undo(); break;
                case "redo": editor.Redo(); break;
                case "view": editor.View = new Rect(0, step.A * 20, 400, step.B * 20); break;
                case "select": editor.Selection = range; break;
                case "key": editor.HandleKey(step.Text!, (KeyModifiers)step.A, KeyboardConvention.Standard, null); break;
                case "press": editor.Selection = new CodeRange(editor.PositionAt(new Point(step.B, step.A * 20 + 3))); break;
                case "hold": service.Hold(); break;
                case "release": service.Release(); break;
                default: throw new InvalidOperationException(step.Op);
            }
            states.Add(State(editor, service, changes));
        }
        return states;
    }

    // ---- the sessions -----------------------------------------------------------------------------------

    private static readonly string[] Written = ["x", "Name", "1", ".", " ", "(", "\n", "a\nb", "\n\n    var line = Next(at);\n", "é", "    ", "\t", "👍🏽"];
    private static readonly string[] Keys = ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown", "Home", "End", "Backspace", "Delete", "Tab", "Enter"];

    private static List<List<Step>> Seeded(int count, int seed)
    {
        var random = new Random(seed);
        var lines = Source.Split('\n');
        var places = Enumerable.Range(0, lines.Length).SelectMany(line => Calls.Matches(lines[line]).Concat(Vars.Matches(lines[line]))
            .Select(match => (Line: line, Column: match.Index + match.Length))).ToList();
        var sessions = new List<List<Step>>();
        for (var s = 0; s < count; s++)
        {
            var steps = new List<Step>();
            // A few hints of one session near each other, so its edits meet, and in view.
            var first = random.Next(places.Count - 8);
            (int Line, int Column) Place()
            {
                var place = places[first + random.Next(8)];
                return (place.Line, Math.Max(0, place.Column + random.Next(6) switch { < 3 => 0, 3 => -1, 4 => 1, _ => random.Next(-6, 7) }));
            }
            steps.Add(new Step("view", null, Math.Max(0, places[first].Line - 5), 20, 0, 0));
            for (var step = random.Next(6, 14); step > 0; step--)
            {
                var (line, column) = Place();
                switch (random.Next(24))
                {
                    case < 5: steps.Add(new Step("write", Written[random.Next(Written.Length)], line, column, line, column)); break;
                    case < 8:
                        steps.Add(new Step("write", random.Next(2) == 0 ? "" : Written[random.Next(Written.Length)], line, column, line + random.Next(4) / 3, column + random.Next(1, 9)));
                        break;
                    case < 10:
                        var (other, at) = Place();
                        steps.Add(new Step("carets", Written[random.Next(Written.Length)], line, column, other, at));
                        break;
                    case < 12: steps.Add(new Step(random.Next(3) == 0 ? "redo" : "undo", null, 0, 0, 0, 0)); break;
                    case < 14: steps.Add(new Step("view", null, random.Next(lines.Length), random.Next(3, 50), 0, 0)); break;
                    case < 16:
                        var (end, to) = Place();
                        steps.Add(new Step("select", null, line, column, end, to));
                        break;
                    case < 20:
                        steps.Add(new Step("select", null, line, column, line, column));
                        for (var pressed = random.Next(1, 5); pressed > 0; pressed--)
                            steps.Add(new Step("key", Keys[random.Next(Keys.Length)], random.Next(3) == 0 ? (int)KeyModifiers.Shift : 0, 0, 0, 0));
                        break;
                    case < 22: steps.Add(new Step("press", null, line, random.Next(0, 900), 0, 0)); break;
                    default:
                        steps.Add(new Step("hold", null, 0, 0, 0, 0));
                        for (var typed = random.Next(1, 5); typed > 0; typed--)
                        {
                            var (heldLine, heldColumn) = Place();
                            steps.Add(new Step("write", Written[random.Next(Written.Length)], heldLine, heldColumn, heldLine, heldColumn + random.Next(3)));
                        }
                        steps.Add(new Step("release", null, 0, 0, 0, 0));
                        break;
                }
            }
            sessions.Add(steps);
        }
        return sessions;
    }

    private static string SessionProgram(string runtime, IReadOnlyList<List<Step>> sessions) => $$"""
        import { $eq$time$timeSpan, CodeEditorController, CodeGrid, CodeInlayHint, CodeLanguages, CodePosition, CodeRange, Point, Rect, Size } from '{{runtime}}';
        const text = {{JsonSerializer.Serialize(Source)}};
        const sessions = {{JsonSerializer.Serialize(sessions.Select(steps => steps.Select(step => new object?[] { step.Op, step.Text, step.A, step.B, step.C, step.D })))}};
        // An answer arrives on a later turn on the web: every step waits for one.
        const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
        const hint = (line, column, label, kind, spaces) => Object.assign(new CodeInlayHint(new CodePosition(line, column), label, kind), spaces);
        const answer = (document, range) => {
          const hints = [];
          for (let line = range.start.line; line <= range.end.line; line++) {
            for (const call of document.line(line).matchAll(/([A-Za-z_]+)\((?=[A-Za-z0-9_"'(-])/g))
              hints.push(hint(line, call.index + call[0].length, call[1] + ':', 'parameter', { spaceAfter: call.index % 2 === 0 }));
            for (const name of document.line(line).matchAll(/var ([A-Za-z_]+)/g))
              hints.push(hint(line, name.index + name[0].length, ': ' + name[1], 'type', { spaceBefore: name.index % 3 === 0 }));
          }
          return hints;
        };
        const whole = Math.trunc;
        for (const steps of sessions) {
          const editor = new CodeEditorController(text, CodeLanguages.cSharp);
          editor.grid = new CodeGrid(Point.zero, new Size(10, 20));
          let held = false;
          let waiting = [];
          let asked = '';
          let changes = 0;
          const service = {
            hintsAsync(document, range) {
              asked += `${range.start.line}-${range.end.line} `;
              return held ? new Promise((resolve) => waiting.push(() => resolve(answer(document, range)))) : Promise.resolve(answer(document, range));
            },
          };
          editor.inlayHints.delay = $eq$time$timeSpan.zero;
          editor.inlayHints.viewDelay = $eq$time$timeSpan.zero;
          editor.inlayHints.changed = () => changes++;
          editor.inlayHints.providers.push(service);
          editor.view = new Rect(0, 0, 400, 400);
          editor.inlayHints.enabled = true;
          await settle();
          const states = [];
          for (const [op, typed, a, b, c, d] of steps) {
            const range = new CodeRange(new CodePosition(a, b), new CodePosition(c, d));
            switch (op) {
              case 'write': editor.apply(range, typed); break;
              case 'carets':
                editor.selections = [new CodeRange(range.start), new CodeRange(range.end)];
                editor.insert(typed);
                break;
              case 'undo': editor.undo(); break;
              case 'redo': editor.redo(); break;
              case 'view': editor.view = new Rect(0, a * 20, 400, b * 20); break;
              case 'select': editor.selection = range; break;
              case 'key': editor.handleKey(typed, a, 'standard', null); break;
              case 'press': editor.selection = new CodeRange(editor.positionAt(new Point(b, a * 20 + 3))); break;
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
            let hash = 17;
            const add = (part) => { hash = (Math.imul(hash, 31) + part) | 0; };
            let last = -1;
            for (const one of editor.inlayHints.items) {
              add(one.position.line);
              add(one.position.column);
              add(one.cells);
              if (one.position.line === last) continue;
              last = one.position.line;
              const cells = editor.cellsOf(last);
              for (let column = 0; column <= cells.text.length; column++) {
                add(cells.cellOf(column));
                add(cells.startOf(column));
                add(cells.endOf(column));
              }
              for (let cell = 0; cell < cells.width; cell++) {
                add(cells.columnAt(cell + 0.75));
                add(cells.columnUnder(cell + 0.25));
              }
            }
            const bands = editor.selectionBandsIn(0, editor.document.lineCount - 1).map((band) => `${whole(band.x)},${whole(band.y)},${whole(band.width)}`);
            const caret = editor.caretRect(editor.caret);
            states.push(`${asked}|${changes}|${editor.inlayHints.items.length}|${hash}|${editor.widestLine}|${whole(caret.x)},${whole(caret.y)}|${bands.join(' ')}`);
          }
          console.log('=' + JSON.stringify(states));
        }
        """;

    [SkippableFact]
    public void Sessions_OverARealFile_PutTheHintsInTheSameCells()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var sessions = Seeded(150, 2026_12_22);

        var web = JsExecutor.Run(SessionProgram(runtime, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        int count = 0, distinct = 0, hinted = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(sessions[i]);
            distinct += dotnet.Distinct().Count();
            hinted += dotnet.Count(state => state.Split('|')[2] != "0");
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

        count.Should().Be(0, $"a hint takes the same cells on both sides:{differences}");
        distinct.Should().BeGreaterThan(1_200, "most steps change what is drawn");
        hinted.Should().BeGreaterThan(1_500, "nearly every step is taken with hints in the lines");
    }
}
