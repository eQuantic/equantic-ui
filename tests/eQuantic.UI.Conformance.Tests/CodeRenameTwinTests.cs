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
/// The code editor washes the same places of a name and renames it to the same text on both sides (#1121): the C#
/// engine, and its twin in the bundle the Server serves, run by the SDK's embedded Bun. An edit written a column off
/// on one of them is a file that no longer compiles.
/// <para>
/// Compared over whole sessions over a real source file, answered by what Roslyn's semantic model binds in the whole
/// project it belongs to: every place of a symbol, read or written, those in the project's other files too, and a
/// refusal for a name the project does not declare. Seeded steps move the caret from name to name, type, undo, rename
/// from the key to Enter or Escape, press outside, and turn the washes, the field and the writing off and on. After
/// every one the whole state is read: the caret, the places and their kinds, the field and what it holds, what was
/// refused, the edits handed to the app and the text.
/// </para>
/// </summary>
public class CodeRenameTwinTests
{
    /// <summary>One step: an operation and its arguments, as the program on the web reads them.</summary>
    private sealed record Step(string Op, string? Text, int A, int B);

    /// <summary>One place of a symbol: the file it is in, and none for the editor's own.</summary>
    private sealed record Place(string? File, int Line, int Start, int End, CodeOccurrenceKind Kind);

    /// <summary>What Roslyn says of the names of one file: the symbol under each, by where it stands, and the places of
    /// each symbol the project declares.</summary>
    private sealed record Bound(List<(int Line, int Start, int End, int Symbol)> Names, List<List<Place>> Symbols);

    private const string Refusal = "The project does not declare it.";
    private const string Taken = "The name is taken.";

    // ---- Roslyn's answers -------------------------------------------------------------------------------

    private static readonly string Project = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code");
    private static readonly string Edited = Path.Combine(Project, "Editing", "CodeEditorController.cs");

    private static string Read(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

    private static Bound Bind()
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
            .Select(path => TestReferences.Of(path));
        // The project's own name, so what the vocabulary shows it alone binds too.
        var compilation = CSharpCompilation.Create("eQuantic.UI.Code",
            trees.Append(CSharpSyntaxTree.ParseText(usings, options)), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var numbers = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        var symbols = new List<List<Place>>();
        var names = new List<(int, int, int, int)>();
        // The edited file first, so its symbols are the ones numbered.
        foreach (var tree in trees.OrderByDescending(tree => tree.FilePath == Edited))
        {
            var here = tree.FilePath == Edited;
            var model = compilation.GetSemanticModel(tree);
            foreach (var token in tree.GetRoot().DescendantTokens())
            {
                if (!token.IsKind(SyntaxKind.IdentifierToken) || SymbolOf(model, token) is not { } symbol) continue;
                var span = tree.GetLineSpan(token.Span);
                var (line, start, end) = (span.StartLinePosition.Line, span.StartLinePosition.Character, span.EndLinePosition.Character);
                if (!symbol.Locations.Any(location => location.IsInSource))
                {
                    if (here) names.Add((line, start, end, -1));
                    continue;
                }
                if (!numbers.TryGetValue(symbol, out var number))
                {
                    if (!here) continue;
                    numbers.Add(symbol, number = symbols.Count);
                    symbols.Add([]);
                }
                if (here) names.Add((line, start, end, number));
                symbols[number].Add(new Place(here ? null : Path.GetFileName(tree.FilePath), line, start, end, KindOf(model, token)));
            }
        }
        return new Bound(names, symbols);
    }

    private static ISymbol? SymbolOf(SemanticModel model, SyntaxToken token)
    {
        var symbol = token.Parent is SimpleNameSyntax name ? model.GetSymbolInfo(name).Symbol : model.GetDeclaredSymbol(token.Parent!);
        // A constructor is renamed as its type is, and a generic's use as its declaration.
        if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor) symbol = constructor.ContainingType;
        return symbol?.OriginalDefinition;
    }

    private static CodeOccurrenceKind KindOf(SemanticModel model, SyntaxToken token)
    {
        if (token.Parent is not SimpleNameSyntax name) return CodeOccurrenceKind.Write;
        ExpressionSyntax used = name.Parent is MemberAccessExpressionSyntax member && member.Name == name ? member : name;
        return used.Parent switch
        {
            AssignmentExpressionSyntax assignment when assignment.Left == used => CodeOccurrenceKind.Write,
            PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression } =>
                CodeOccurrenceKind.Write,
            PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression } =>
                CodeOccurrenceKind.Write,
            _ => model.GetSymbolInfo(name).Symbol is INamedTypeSymbol ? CodeOccurrenceKind.Text : CodeOccurrenceKind.Read,
        };
    }

    /// <summary>
    /// Answers from what Roslyn bound, about the text it bound: a text edited since is one it knows nothing of, and says
    /// so with null, which leaves the name to the words of the text. It takes no name that starts with a digit.
    /// </summary>
    private sealed class Service(string text, Bound bound) : ICodeOccurrenceProvider, ICodeRenameProvider
    {
        private int? At(CodeDocument document, CodePosition position)
        {
            if (document.Text != text) return null;
            foreach (var (line, start, end, symbol) in bound.Names)
                if (line == position.Line && start <= position.Column && position.Column <= end) return symbol;
            return null;
        }

        public Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
            CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeOccurrence>?>(At(document, position) is { } symbol and >= 0
                ? [.. bound.Symbols[symbol].Where(place => place.File is null).Select(place => new CodeOccurrence(RangeOf(place), place.Kind))]
                : null);

        public Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult(At(document, position) switch
            {
                null => null,
                < 0 => CodeRenameTarget.Refused(Refusal),
                _ => new CodeRenameTarget(document.WordAt(position)),
            });

        public Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
            CancellationToken cancellation)
        {
            if (At(document, position) is not { } symbol || symbol < 0) return Task.FromResult<CodeRenameEdits?>(null);
            if (char.IsAsciiDigit(newName[0])) return Task.FromResult<CodeRenameEdits?>(CodeRenameEdits.Refused(Taken));
            return Task.FromResult<CodeRenameEdits?>(new CodeRenameEdits([.. bound.Symbols[symbol].GroupBy(place => place.File)
                .Select(file => new CodeDocumentEdit([.. file.Select(place => new CodeTextEdit(RangeOf(place), newName))]) { Document = file.Key })]));
        }

        private static CodeRange RangeOf(Place place) =>
            new(new CodePosition(place.Line, place.Start), new CodePosition(place.Line, place.End));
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

    private static string State(CodeEditorController editor, bool claimed, List<string> asked)
    {
        var rename = editor.Rename;
        var items = editor.Occurrences.Items;
        return $"{(claimed ? 1 : 0)}|{Describe(editor.Selection)}"
            + $"|{items.Count}|{Hash(string.Join(";", items.Select(item => $"{Describe(item.Range)}{item.Kind.ToString().ToLowerInvariant()}")))}"
            + $"|{(rename.IsOpen ? 1 : 0)}|{(rename.Range is { } range ? Describe(range) : "-")}|{rename.Name}|{rename.Text}"
            + $"|{(rename.Refusal is { } refusal ? $"{refusal.At.Line}:{refusal.At.Column} {refusal.Reason ?? "-"}" : "-")}"
            + $"|{asked.Count}|{Hash(string.Join(";", asked))}|{editor.Document.LineCount}|{Hash(editor.Document.Text)}";
    }

    private static List<string> RunOnDotNet(string text, Bound bound, IReadOnlyList<Step> steps)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        var service = new Service(text, bound);
        editor.Occurrences.Providers.Add(service);
        editor.Occurrences.Delay = TimeSpan.Zero;
        editor.Occurrences.Enabled = true;
        editor.Rename.Providers.Add(service);
        editor.Rename.HasField = true;
        var keyboard = new TestKeyboard(editor.FocusNode);
        var asked = new List<string>();
        editor.EditRequested += documents =>
        {
            foreach (var document in documents)
                asked.Add($"{document.Document}:{string.Join(",", document.Edits.Select(edit => $"{Describe(edit.Range)}{edit.Text}"))}");
        };
        bool Run(Step step)
        {
            switch (step.Op)
            {
                case "caret": editor.Selection = new CodeRange(new CodePosition(step.A, step.B)); return true;
                case "select": editor.Selection = new CodeRange(new CodePosition(step.A, step.B), new CodePosition(step.A, step.B + 3)); return true;
                case "key": return editor.HandleKey(step.Text!, (KeyModifiers)step.A, KeyboardConvention.Standard, null);
                case "type": return editor.HandleText(step.Text!);
                case "name": editor.Rename.Text = step.Text!; return editor.Rename.IsOpen;
                case "accept": return editor.Rename.Accept();
                case "close": return editor.Rename.Close();
                case "focus":
                    if (step.A == 1) keyboard.MovesTo(editor.FocusNode);
                    else keyboard.Leaves();
                    return true;
                case "inField": editor.Rename.FieldFocusChanged(step.A == 1); return true;
                case "field": editor.Rename.HasField = step.A == 1; return true;
                case "wash": editor.Occurrences.Enabled = step.A == 1; return true;
                case "readOnly": editor.ReadOnly = step.A == 1; return true;
                default: throw new InvalidOperationException(step.Op);
            }
        }
        return steps.Select(step => State(editor, Run(step), asked)).ToList();
    }

    // ---- the sessions -----------------------------------------------------------------------------------

    private static readonly string[] NewNames = ["renamed", "x", "_longerThanItWas", "ação", "", "  ", "1st", "Name"];

    private static List<List<Step>> Sessions(string text, Bound bound, int count, int seed)
    {
        var random = new Random(seed);
        var document = CodeDocument.FromText(text);
        Step Caret()
        {
            if (random.Next(5) == 0) return new Step("caret", null, random.Next(document.LineCount), random.Next(60));
            var (line, start, end, _) = bound.Names[random.Next(bound.Names.Count)];
            return new Step(random.Next(8) == 0 ? "select" : "caret", null, line, random.Next(start, end + 1));
        }
        var sessions = new List<List<Step>>();
        for (var s = 0; s < count; s++)
        {
            var steps = new List<Step>();
            for (var step = random.Next(8, 20); step > 0; step--)
            {
                switch (random.Next(20))
                {
                    case < 6: steps.Add(Caret()); break;
                    case < 13:
                        // A whole rename, or one left at any of its steps.
                        steps.Add(Caret());
                        steps.Add(new Step("key", "F2", 0, 0));
                        // The keyboard goes to the field, mostly, and now and then on to somewhere else.
                        if (random.Next(5) > 0) steps.Add(new Step("inField", null, 1, 0));
                        if (random.Next(5) == 0) steps.Add(new Step("inField", null, 0, 0));
                        steps.Add(new Step("name", NewNames[random.Next(NewNames.Length)], 0, 0));
                        steps.Add(random.Next(6) switch
                        {
                            0 => new Step("close", null, 0, 0),
                            1 => Caret(),
                            2 => new Step("focus", null, random.Next(2), 0),
                            _ => new Step("accept", null, 0, 0),
                        });
                        // Mostly back to the text Roslyn bound, which is the one it answers about.
                        if (random.Next(5) > 0) steps.Add(new Step("key", "z", (int)KeyModifiers.Command, 0));
                        break;
                    case < 16: steps.Add(new Step("key", "z", (int)KeyModifiers.Command, 0)); break;
                    case < 17: steps.Add(new Step("type", random.Next(3) == 0 ? "\n" : "x", 0, 0)); break;
                    case < 18: steps.Add(new Step("key", random.Next(2) == 0 ? "ArrowRight" : "Escape", 0, 0)); break;
                    default:
                        // Off for a step or two, and on again.
                        var op = new[] { "field", "wash", "readOnly" }[random.Next(3)];
                        steps.Add(new Step(op, null, op == "readOnly" ? 1 : 0, 0));
                        steps.Add(Caret());
                        steps.Add(new Step("key", "F2", 0, 0));
                        steps.Add(new Step(op, null, op == "readOnly" ? 0 : 1, 0));
                        break;
                }
            }
            sessions.Add(steps);
        }
        return sessions;
    }

    private static string SessionProgram(string runtime, string text, Bound bound, IReadOnlyList<List<Step>> sessions) => $$"""
        import { $eq$time$timeSpan, CodeDocumentEdit, CodeEditorController, CodeLanguages, CodeOccurrence, CodePosition, CodeRange, CodeRenameEdits,
          CodeRenameTarget, CodeTextEdit, FocusAttachment, FocusManager, Rect, TraversalStop } from '{{runtime}}';
        const text = {{JsonSerializer.Serialize(text)}};
        const names = {{JsonSerializer.Serialize(bound.Names.Select(name => new[] { name.Line, name.Start, name.End, name.Symbol }))}};
        const symbols = {{JsonSerializer.Serialize(bound.Symbols.Select(places => places.Select(place =>
            new object?[] { place.File, place.Line, place.Start, place.End, place.Kind.ToString().ToLowerInvariant() })))}};
        const sessions = {{JsonSerializer.Serialize(sessions.Select(steps => steps.Select(step => new object?[] { step.Op, step.Text, step.A, step.B })))}};
        const range = (line, start, end) => new CodeRange(new CodePosition(line, start), new CodePosition(line, end));
        const at = (document, position) => {
          if (document.text !== text) return null;
          const found = names.find(([line, start, end]) => line === position.line && start <= position.column && position.column <= end);
          return found ? found[3] : null;
        };
        const service = {
          occurrencesAsync: async (document, position) => {
            const symbol = at(document, position);
            return symbol === null || symbol < 0 ? null
              : symbols[symbol].filter(([file]) => file === null).map(([, line, start, end, kind]) => new CodeOccurrence(range(line, start, end), kind));
          },
          prepareAsync: async (document, position) => {
            const symbol = at(document, position);
            if (symbol === null) return null;
            return symbol < 0 ? CodeRenameTarget.refused({{JsonSerializer.Serialize(Refusal)}}) : new CodeRenameTarget(document.wordAt(position));
          },
          renameAsync: async (document, position, newName) => {
            const symbol = at(document, position);
            if (symbol === null || symbol < 0) return null;
            if (/^[0-9]/.test(newName)) return CodeRenameEdits.refused({{JsonSerializer.Serialize(Taken)}});
            const files = new Map();
            for (const [file, line, start, end] of symbols[symbol]) {
              if (!files.has(file)) files.set(file, []);
              files.get(file).push(new CodeTextEdit(range(line, start, end), newName));
            }
            return new CodeRenameEdits([...files].map(([file, edits]) => {
              const document = new CodeDocumentEdit(edits);
              document.document = file;
              return document;
            }));
          },
        };
        const hash = (text) => {
          let hash = 17;
          for (let i = 0; i < text.length; i++) hash = (Math.imul(hash, 31) + text.charCodeAt(i)) | 0;
          return hash;
        };
        // An answer arrives on a later turn on the web: every step waits for one.
        const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
        const describe = (r) => `${r.anchor.line}:${r.anchor.column}>${r.focus.line}:${r.focus.column}`;
        const state = (editor, claimed, asked) => {
          const { rename } = editor;
          const { items } = editor.occurrences;
          const refusal = rename.refusal;
          return `${claimed ? 1 : 0}|${describe(editor.selection)}`
            + `|${items.length}|${hash(items.map((item) => `${describe(item.range)}${item.kind}`).join(';'))}`
            + `|${rename.isOpen ? 1 : 0}|${rename.range ? describe(rename.range) : '-'}|${rename.name}|${rename.text}`
            + `|${refusal ? `${refusal.at.line}:${refusal.at.column} ${refusal.reason ?? '-'}` : '-'}`
            + `|${asked.length}|${hash(asked.join(';'))}|${editor.document.lineCount}|${hash(editor.document.text)}`;
        };
        for (const steps of sessions) {
          const editor = new CodeEditorController(text, CodeLanguages.cSharp);
          editor.occurrences.providers.push(service);
          editor.occurrences.delay = $eq$time$timeSpan.zero;
          editor.occurrences.enabled = true;
          editor.rename.providers.push(service);
          editor.rename.hasField = true;
          const keyboard = new FocusManager(false, () => new Rect(0, 0, 0, 0));
          keyboard.attach([new TraversalStop(editor.focusNode, [new FocusAttachment(editor.focusNode, null, false)], true)]);
          const asked = [];
          editor.editRequested = (documents) => {
            for (const one of documents)
              asked.push(`${one.document}:${one.edits.map((edit) => `${describe(edit.range)}${edit.text}`).join(',')}`);
          };
          const states = [];
          for (const [op, typed, a, b] of steps) {
            let claimed = true;
            switch (op) {
              case 'caret': editor.selection = new CodeRange(new CodePosition(a, b)); break;
              case 'select': editor.selection = new CodeRange(new CodePosition(a, b), new CodePosition(a, b + 3)); break;
              case 'key': claimed = editor.handleKey(typed, a, 'standard', null); break;
              case 'type': claimed = editor.handleText(typed); break;
              case 'name': editor.rename.text = typed; claimed = editor.rename.isOpen; break;
              case 'accept': claimed = editor.rename.accept(); break;
              case 'close': claimed = editor.rename.close(); break;
              case 'focus': keyboard.focused(a === 1 ? editor.focusNode : null); break;
              case 'inField': editor.rename.fieldFocusChanged(a === 1); break;
              case 'field': editor.rename.hasField = a === 1; break;
              case 'wash': editor.occurrences.enabled = a === 1; break;
              case 'readOnly': editor.readOnly = a === 1; break;
            }
            await settle();
            states.push(state(editor, claimed, asked));
          }
          console.log('=' + JSON.stringify(states));
        }
        """;

    [SkippableFact]
    public void Sessions_OverRoslynsAnswers_WashTheSamePlacesAndWriteTheSameText()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var text = Read(Edited);
        var bound = Bind();
        var sessions = Sessions(text, bound, 100, 2026_12_22);

        var web = JsExecutor.Run(SessionProgram(runtime, text, bound, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        int count = 0, washed = 0, renamed = 0, refused = 0, elsewhere = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(text, bound, sessions[i]);
            var asked = 0;
            for (var step = 0; step < dotnet.Count; step++)
            {
                var fields = dotnet[step].Split('|');
                if (int.Parse(fields[2]) > 1) washed++;
                if (fields[8] != "-") refused++;
                if (int.Parse(fields[9]) > asked) (asked, elsewhere) = (int.Parse(fields[9]), elsewhere + 1);
                if (sessions[i][step].Op == "accept" && step > 0 && fields[^1] != dotnet[step - 1].Split('|')[^1]) renamed++;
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

        bound.Names.Count.Should().BeGreaterThan(3000, "Roslyn binds the file's names");
        washed.Should().BeGreaterThan(300, "names are washed often enough to compare");
        renamed.Should().BeGreaterThan(60, "names are renamed often enough to compare");
        elsewhere.Should().BeGreaterThan(10, "the project's other files use some of them");
        refused.Should().BeGreaterThan(20, "names of the framework are refused");
        count.Should().Be(0, $"a rename is the same on both sides:{differences}");
    }
}
