using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The brackets of a file have the same colours and its lines the same indentation guides on both sides (#1125): the C#
/// engine, and its twin in the bundle the Server serves, run by the SDK's embedded Bun.
/// <para>
/// Compared over whole sessions of edits over a real source file, in each language that nests brackets its own way.
/// Seeded steps write brackets, quotes, comments and white space, delete, paste lines, take lines out, undo and redo.
/// After every one, the colour of every bracket of every line, the guides of every line and of a run of lines, and the
/// block around the edit are compared.
/// </para>
/// </summary>
public class CodeStructureTwinTests
{
    private sealed record Step(string Op, string Text, int A, int B, int C, int D);

    private sealed record Session(string Language, List<Step> Steps);

    private static readonly string Source = File.ReadAllText(
        Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Languages", "CurlyBraceLanguage.cs")).Replace("\r\n", "\n");

    private static readonly string[] Languages = ["csharp", "typescript", "python", "json", "xml", "text"];

    private static string State(CodeEditorController editor, int at)
    {
        var hash = 17;
        int brackets = 0, unpaired = 0;
        void Add(int part) => hash = unchecked(hash * 31 + part);
        var document = editor.Document;
        var language = editor.Highlighter.Language;
        // One read from the caret's line out, and the editor's own, read line by line.
        var some = new CodeIndentGuides(document, language);
        var near = Said(some.Around(at, at - 5, at + 5));
        var kept = editor.IndentGuides;
        for (var line = 0; line < document.LineCount; line++)
        {
            foreach (var token in editor.Highlighter.TokensFor(document, line, true))
            {
                Add(token.Start);
                Add(token.Length);
                Add((int)token.Kind);
                if (token.Kind is >= CodeTokenKind.BracketFirst and <= CodeTokenKind.BracketUnpaired) brackets++;
                if (token.Kind == CodeTokenKind.BracketUnpaired) unpaired++;
            }
            Add(kept.LevelOf(line));
            Add(some.LevelOf(line));
        }
        string Said(CodeIndentGuide? guide) => guide is { } g ? $"{g.Level}:{g.FirstLine}-{g.LastLine}" : "none";
        return $"{document.LineCount}|{hash}|{brackets}|{unpaired}|{Said(kept.Around(at, 0, document.LineCount - 1))}|{near}";
    }

    private static List<string> RunOnDotNet(Session session)
    {
        var editor = new CodeEditorController(Source, CodeLanguages.For(session.Language));
        var states = new List<string> { State(editor, 0) };
        foreach (var step in session.Steps)
        {
            switch (step.Op)
            {
                case "write": editor.Apply(new CodeRange(new CodePosition(step.A, step.B), new CodePosition(step.C, step.D)), step.Text); break;
                case "undo": editor.Undo(); break;
                case "redo": editor.Redo(); break;
                default: throw new InvalidOperationException(step.Op);
            }
            states.Add(State(editor, step.A));
        }
        return states;
    }

    private static readonly string[] Written =
        ["(", ")", "[", "]", "{", "}", "([", "\"", "'", "// ", "/*", "*/", "\n", "\n\n", "    ", "\t", "  ", "x", "\n        {\n            a(b[c]);\n\n        }\n", "é", "[A(\"(\")] ", "[A(')', @\"]\")] ", " = /[(/]\\)/g; ", "\"a)\": "];

    private static List<Session> Seeded(int count, int seed)
    {
        var random = new Random(seed);
        var lines = Source.Split('\n').Length;
        var sessions = new List<Session>();
        for (var s = 0; s < count; s++)
        {
            var steps = new List<Step>();
            var near = random.Next(lines);
            for (var step = random.Next(5, 12); step > 0; step--)
            {
                var line = Math.Clamp(near + random.Next(-6, 7), 0, lines - 1);
                var column = random.Next(3) == 0 ? 0 : random.Next(0, 70);
                var text = Written[random.Next(Written.Length)];
                steps.Add(random.Next(10) switch
                {
                    < 5 => new Step("write", text, line, column, line, column),
                    5 => new Step("write", "", line, column, line, column + random.Next(1, 9)),
                    6 => new Step("write", text, line, column, line + random.Next(1, 5), random.Next(0, 40)),
                    7 => new Step("write", "", line, 0, line + random.Next(1, 4), 0),
                    8 => new Step("undo", "", line, 0, 0, 0),
                    _ => new Step("redo", "", line, 0, 0, 0),
                });
            }
            sessions.Add(new Session(Languages[s % Languages.Length], steps));
        }
        return sessions;
    }

    private static string Program(string runtime, IReadOnlyList<Session> sessions) => $$"""
        import { CodeEditorController, CodeIndentGuides, CodeLanguages, CodePosition, CodeRange } from '{{runtime}}';
        const text = {{JsonSerializer.Serialize(Source)}};
        const kinds = {{JsonSerializer.Serialize(Enum.GetNames<CodeTokenKind>().Select(name => char.ToLowerInvariant(name[0]) + name[1..]))}};
        const sessions = {{JsonSerializer.Serialize(sessions.Select(session => new object[]
        {
            session.Language, session.Steps.Select(step => new object[] { step.Op, step.Text, step.A, step.B, step.C, step.D }),
        }))}};
        const state = (editor, at) => {
          let hash = 17;
          let brackets = 0;
          let unpaired = 0;
          const add = (part) => (hash = (Math.imul(hash, 31) + part) | 0);
          const document = editor.document;
          const language = editor.highlighter.language;
          const said = (guide) => (guide ? `${guide.level}:${guide.firstLine}-${guide.lastLine}` : 'none');
          const some = new CodeIndentGuides(document, language);
          const near = said(some.around(at, at - 5, at + 5));
          const kept = editor.indentGuides;
          for (let line = 0; line < document.lineCount; line++) {
            for (const token of editor.highlighter.tokensFor(document, line, true)) {
              add(token.start);
              add(token.length);
              add(kinds.indexOf(token.kind));
              if (token.kind.startsWith('bracket')) brackets++;
              if (token.kind === 'bracketUnpaired') unpaired++;
            }
            add(kept.levelOf(line));
            add(some.levelOf(line));
          }
          return `${document.lineCount}|${hash}|${brackets}|${unpaired}|${said(kept.around(at, 0, document.lineCount - 1))}|${near}`;
        };
        for (const [language, steps] of sessions) {
          const editor = new CodeEditorController(text, CodeLanguages.for(language));
          const states = [state(editor, 0)];
          for (const [op, typed, a, b, c, d] of steps) {
            if (op === 'write') editor.apply(new CodeRange(new CodePosition(a, b), new CodePosition(c, d)), typed);
            else if (op === 'undo') editor.undo();
            else editor.redo();
            states.push(state(editor, a));
          }
          console.log('=' + JSON.stringify(states));
        }
        """;

    [SkippableFact]
    public void Sessions_OverARealFile_ColourTheSameBrackets_AndDrawTheSameGuides()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var sessions = Seeded(200, 2026_12_23);

        var web = JsExecutor.Run(Program(runtime, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        int count = 0, mistaken = 0, inABlock = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(sessions[i]);
            mistaken += dotnet.Count(state => state.Split('|')[3] != "0");
            inABlock += dotnet.Count(state => state.Split('|')[4] != "none");
            var twin = i < web.Count ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])! : [];
            var at = Enumerable.Range(0, dotnet.Count).FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
                differences.Append($"\n  session {i} ({sessions[i].Language}), after {string.Join(" ", sessions[i].Steps.Take(at))}:"
                    + $"\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
        }

        count.Should().Be(0, $"both sides read the same structure:{differences}");
        mistaken.Should().BeGreaterThan(200, "many sessions leave a bracket that closes nothing");
        inABlock.Should().BeGreaterThan(800, "and most edits are in a block");
    }
}
