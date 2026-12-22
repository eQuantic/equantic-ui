using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The code editor gives the names of a file the same colours on both sides (#1123): the C# engine, and its twin in the
/// bundle the Server serves, run by the SDK's embedded Bun.
/// <para>
/// Compared over whole sessions over a real source file, whose names are what Roslyn's semantic model binds in the whole
/// project it belongs to. Seeded steps type in and around names, delete, paste lines, take lines out, edit at several
/// carets, undo and redo, and hold the service's answer while more is typed. A text edited since is answered by what
/// Roslyn called each word. After every one, every colour of every line is compared.
/// </para>
/// </summary>
public class CodeSemanticTokensTwinTests
{
    /// <summary>One step: an operation and its arguments, as the program on the web reads them.</summary>
    private sealed record Step(string Op, string? Text, int A, int B, int C, int D);

    private sealed record Name(int Line, int Start, int End, int Kind);

    // ---- Roslyn's classification ------------------------------------------------------------------------

    private static readonly string Project = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code");
    private static readonly string Edited = Path.Combine(Project, "Intelligence", "CodeCompletion.cs");
    private static readonly string Source = Read(Edited);

    private static string Read(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

    private static List<Name> Classified()
    {
        const string usings = "global using System; global using System.Collections.Generic; global using System.IO; "
            + "global using System.Linq; global using System.Threading; global using System.Threading.Tasks;";
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = Directory.EnumerateFiles(Project, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Order(StringComparer.Ordinal)
            .Select(path => CSharpSyntaxTree.ParseText(Read(path), options, path)).ToList();
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal))
            .Append(typeof(object).Assembly.Location).Append(typeof(Rect).Assembly.Location).Distinct()
            .Select(path => MetadataReference.CreateFromFile(path));
        // The project's own name, so what the vocabulary shows it alone binds too.
        var compilation = CSharpCompilation.Create("eQuantic.UI.Code",
            trees.Append(CSharpSyntaxTree.ParseText(usings, options)), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var edited = trees.Single(tree => tree.FilePath == Edited);
        var model = compilation.GetSemanticModel(edited);
        var names = new List<Name>();
        foreach (var token in edited.GetRoot().DescendantTokens())
        {
            if (!token.IsKind(SyntaxKind.IdentifierToken)) continue;
            var symbol = token.Parent is SimpleNameSyntax name ? model.GetSymbolInfo(name).Symbol : model.GetDeclaredSymbol(token.Parent!);
            if (symbol is null) continue;
            var span = edited.GetLineSpan(token.Span);
            names.Add(new Name(span.StartLinePosition.Line, span.StartLinePosition.Character, span.EndLinePosition.Character, (int)KindOf(symbol)));
        }
        return names;
    }

    private static CodeTokenKind KindOf(ISymbol symbol) => symbol switch
    {
        ITypeSymbol or IMethodSymbol { MethodKind: MethodKind.Constructor } => CodeTokenKind.Type,
        IMethodSymbol => CodeTokenKind.Function,
        IParameterSymbol => CodeTokenKind.Parameter,
        IFieldSymbol { IsConst: true } => CodeTokenKind.Constant,
        IPropertySymbol or IFieldSymbol or IEventSymbol => CodeTokenKind.Property,
        _ => CodeTokenKind.Plain,
    };

    // ---- the service ------------------------------------------------------------------------------------

    /// <summary>
    /// Answers Roslyn's names of the text it classified, and of a text edited since the words Roslyn named, each as it
    /// was first. While held it answers nothing until it is let go.
    /// </summary>
    private sealed class Service(IReadOnlyList<Name> names) : ICodeSemanticTokenProvider
    {
        private readonly Dictionary<string, int> _words = Words(names);
        private readonly List<(CodeDocument Document, TaskCompletionSource<IReadOnlyList<CodeSemanticToken>?> Answer)> _asked = [];
        private bool _held;

        public int Asked;

        private static Dictionary<string, int> Words(IReadOnlyList<Name> names)
        {
            var document = CodeDocument.FromText(Source);
            var words = new Dictionary<string, int>();
            foreach (var name in names) words.TryAdd(document.Line(name.Line)[name.Start..name.End], name.Kind);
            return words;
        }

        public Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation)
        {
            Asked++;
            if (!_held) return Task.FromResult<IReadOnlyList<CodeSemanticToken>?>(Answer(document));
            var answer = new TaskCompletionSource<IReadOnlyList<CodeSemanticToken>?>();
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

        private List<CodeSemanticToken> Answer(CodeDocument document)
        {
            if (document.Text == Source) return [.. names.Select(name => Token(name.Line, name.Start, name.End, name.Kind))];
            var tokens = new List<CodeSemanticToken>();
            for (var line = 0; line < document.LineCount; line++)
            {
                var text = document.Line(line);
                for (var at = 0; at < text.Length; at++)
                {
                    if (!Ascii(text[at])) continue;
                    var end = at;
                    while (end < text.Length && Ascii(text[end])) end++;
                    if (_words.TryGetValue(text[at..end], out var kind)) tokens.Add(Token(line, at, end, kind));
                    at = end;
                }
            }
            return tokens;
        }

        private static bool Ascii(char c) => char.IsAsciiLetterOrDigit(c) || c == '_';

        private static CodeSemanticToken Token(int line, int start, int end, int kind) =>
            new(new CodeRange(new CodePosition(line, start), new CodePosition(line, end)), (CodeTokenKind)kind);
    }

    // ---- the state after a step -------------------------------------------------------------------------

    private static string State(CodeEditorController editor, Service service, int changes)
    {
        var hash = 17;
        var parameters = 0;
        for (var line = 0; line < editor.Document.LineCount; line++)
        {
            foreach (var token in editor.Highlighter.TokensFor(editor.Document, line))
            {
                hash = unchecked((((hash * 31 + token.Start) * 31) + token.Length) * 31 + (int)token.Kind);
                if (token.Kind == CodeTokenKind.Parameter) parameters++;
            }
            hash = unchecked(hash * 31 + 7);
        }
        return $"{editor.Document.LineCount}|{hash}|{parameters}|{service.Asked}|{changes}";
    }

    private static List<string> RunOnDotNet(IReadOnlyList<Name> names, IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(Source, CodeLanguages.CSharp);
        var service = new Service(names);
        var changes = 0;
        editor.SemanticTokens.Delay = TimeSpan.Zero;
        editor.SemanticTokens.Changed += () => changes++;
        editor.SemanticTokens.Providers.Add(service);
        editor.SemanticTokens.Check();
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
                case "hold": service.Hold(); break;
                case "release": service.Release(); break;
                case "open": editor.Document = CodeDocument.FromText(Source); break;
                default: throw new InvalidOperationException(step.Op);
            }
            states.Add(State(editor, service, changes));
        }
        return states;
    }

    // ---- the sessions -----------------------------------------------------------------------------------

    private static readonly string[] Written = ["x", "Name", "_1", ".", " ", "(", "\n", "a\nb", "\n\n    caret = line;\n", "é", "// ", "\""];

    private static List<List<Step>> Seeded(IReadOnlyList<Name> names, int count, int seed)
    {
        var random = new Random(seed);
        var sessions = new List<List<Step>>();
        for (var s = 0; s < count; s++)
        {
            var steps = new List<Step>();
            // A few names of one session, so its edits meet.
            var near = Enumerable.Range(0, 4).Select(_ => names[random.Next(names.Count)]).ToList();
            (int Line, int Column) Place()
            {
                var name = near[random.Next(near.Count)];
                return (name.Line, random.Next(4) switch { 0 => name.Start, 1 => name.End, 2 => random.Next(name.Start, name.End + 1), _ => random.Next(0, 60) });
            }
            for (var step = random.Next(6, 14); step > 0; step--)
            {
                var (line, column) = Place();
                switch (random.Next(20))
                {
                    case < 6: steps.Add(new Step("write", Written[random.Next(Written.Length)], line, column, line, column)); break;
                    case < 10:
                        steps.Add(new Step("write", random.Next(2) == 0 ? "" : Written[random.Next(Written.Length)], line, column, line, column + random.Next(1, 9)));
                        break;
                    case < 12:
                        steps.Add(new Step("write", random.Next(2) == 0 ? "" : Written[random.Next(Written.Length)], line, column, line + random.Next(1, 4), random.Next(0, 30)));
                        break;
                    case < 14:
                        var (other, at) = Place();
                        steps.Add(new Step("carets", Written[random.Next(Written.Length)], line, column, other, at));
                        break;
                    case < 16: steps.Add(new Step("undo", null, 0, 0, 0, 0)); break;
                    case < 17: steps.Add(new Step("redo", null, 0, 0, 0, 0)); break;
                    case < 18 when random.Next(3) == 0: steps.Add(new Step("open", null, 0, 0, 0, 0)); break;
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

    private static string SessionProgram(string runtime, IReadOnlyList<Name> names, IReadOnlyList<List<Step>> sessions) => $$"""
        import { $eq, CodeDocument, CodeEditorController, CodeLanguages, CodePosition, CodeRange, CodeSemanticToken } from '{{runtime}}';
        const text = {{JsonSerializer.Serialize(Source)}};
        const kinds = {{JsonSerializer.Serialize(Enum.GetNames<CodeTokenKind>().Select(name => char.ToLowerInvariant(name[0]) + name[1..]))}};
        const names = {{JsonSerializer.Serialize(names.Select(name => new[] { name.Line, name.Start, name.End, name.Kind }))}};
        const sessions = {{JsonSerializer.Serialize(sessions.Select(steps => steps.Select(step => new object?[] { step.Op, step.Text, step.A, step.B, step.C, step.D })))}};
        // An answer arrives on a later turn on the web: every step waits for one.
        const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
        const token = (line, start, end, kind) =>
          new CodeSemanticToken(new CodeRange(new CodePosition(line, start), new CodePosition(line, end)), kinds[kind]);
        const words = new Map();
        const lines = text.split('\n');
        for (const [line, start, end, kind] of names) {
          const word = lines[line].slice(start, end);
          if (!words.has(word)) words.set(word, kind);
        }
        const answer = (document) => {
          if (document.text === text) return names.map((name) => token(...name));
          const tokens = [];
          for (let line = 0; line < document.lineCount; line++)
            for (const found of document.line(line).matchAll(/[A-Za-z0-9_]+/g))
              if (words.has(found[0])) tokens.push(token(line, found.index, found.index + found[0].length, words.get(found[0])));
          return tokens;
        };
        for (const steps of sessions) {
          const editor = new CodeEditorController(text, CodeLanguages.cSharp);
          let held = false;
          let waiting = [];
          let asked = 0;
          let changes = 0;
          const service = {
            tokensAsync(document) {
              asked++;
              return held ? new Promise((resolve) => waiting.push(() => resolve(answer(document)))) : Promise.resolve(answer(document));
            },
          };
          editor.semanticTokens.delay = $eq.time.timeSpan.zero;
          editor.semanticTokens.changed = () => changes++;
          editor.semanticTokens.providers.push(service);
          editor.semanticTokens.check();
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
              case 'hold': held = true; break;
              case 'release': {
                held = false;
                const all = waiting;
                waiting = [];
                for (const one of all) one();
                break;
              }
              case 'open': editor.document = CodeDocument.fromText(text); break;
            }
            await settle();
            let hash = 17;
            let parameters = 0;
            for (let line = 0; line < editor.document.lineCount; line++) {
              for (const drawn of editor.highlighter.tokensFor(editor.document, line)) {
                for (const part of [drawn.start, drawn.length, kinds.indexOf(drawn.kind)]) hash = (Math.imul(hash, 31) + part) | 0;
                if (drawn.kind === 'parameter') parameters++;
              }
              hash = (Math.imul(hash, 31) + 7) | 0;
            }
            states.push(`${editor.document.lineCount}|${hash}|${parameters}|${asked}|${changes}`);
          }
          console.log('=' + JSON.stringify(states));
        }
        """;

    [SkippableFact]
    public void Sessions_OverRoslynsNames_DrawTheSameColours()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var names = Classified();
        names.Should().HaveCountGreaterThan(1_000, "Roslyn names what the file uses");
        names.Select(name => name.Kind).Distinct().Should().HaveCountGreaterThanOrEqualTo(5, "of every kind there is a colour for");
        var sessions = Seeded(names, 120, 2026_12_22);

        var web = JsExecutor.Run(SessionProgram(runtime, names, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        int count = 0, drawn = 0, whileHeld = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(names, sessions[i]);
            drawn += dotnet.Distinct().Count();
            var held = false;
            foreach (var step in sessions[i])
            {
                if (step.Op is "hold" or "release") held = step.Op == "hold";
                else if (held) whileHeld++;
            }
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

        count.Should().Be(0, $"a name has the same colour on both sides:{differences}");
        drawn.Should().BeGreaterThan(800, "most steps change what is drawn");
        whileHeld.Should().BeGreaterThan(150, "and many of them while an answer is out");
    }
}
