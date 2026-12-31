using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The editor's commands follow the language of a place on both sides (#3085, #3086, #3090): the C# engine, and its twin in the bundle
/// the Server serves, run by the SDK's embedded Bun.
/// <para>
/// In a document of each language that holds another, the caret stands at EVERY place, and there the language is asked for, and Enter,
/// the comment command, a tag's slash and the quotes and brackets that pair are each run in an editor of its own. What the document and
/// the caret are after each is compared, and so are the folds and the colours of the brackets.
/// </para>
/// </summary>
public class CodeHeldLanguagesTwinTests
{
    private static readonly (string Language, string Text)[] Documents =
    [
        ("html", "<!DOCTYPE html>\n<style>\n  p { color: red }\n</style>\n<script>\n  if (a) { b(`${c}`); }\n</script>\n<ul>\n  <li>x</li><br>\n  </ul>"),
        ("markdown", "---\ntitle: a\n---\n# One\n- [x] a\n  2. **b**\n> c\n```cs\nif (a) { b(\"c\"); }\n```\n## Two\n~~~html\n<p>x</p>\n~~~\n- \nend"),
        ("php", "<div>\n<?php if ($a) { ?>\n  <b>(</b>\n<?php } ?>\n<script>let a = \"<?= $b ?>\";</script>\n</div>"),
        ("css", "@media (a: b) {\n  .c:hover { color: red; }\n  /* d */\n}"),
        ("xml", "<a>\n  <b c=\"d\"/>\n  <br>\n</a>"),
        ("typescript", "const a = `x ${b.map(c => {\n  return `${c}`;\n})} y`;"),
        ("sql", "CREATE FUNCTION f() AS $$\nBEGIN\n  SELECT a,\n    'b'\n  FROM t;\nEND\n$$;\nCASE WHEN x THEN 1\nEND"),
        ("sh", "if a; then\n  b \"${c}\"\nfi\ncase d in\n  e) f\n    ;;\nesac\ncat <<X\n  $g\nX"),
        ("powershell", "function A {\n  if ($b) { \"c $($d.E)\" }\n}\n$f = @'\ng\n'@"),
        ("dockerfile", "FROM a AS b\nRUN c && \\\n  d \"e\"\nCMD [\"f\"]"),
        ("toml", "[a]\nb = [\n  1,\n]\nc = \"\"\"d\ne\"\"\""),
        ("ini", "[a]\n; b\nc = \"d\""),
        ("yaml", "a:\n  - b: 1\n    c: |\n      d\n  -\ne: { f: 'g' }\n- h"),
    ];

    private const string Typed = "</{}('\"`>";

    private static string After(string language, string text, CodePosition at, Action<CodeEditorController> does)
    {
        var editor = new CodeEditorController(text, CodeLanguages.For(language));
        editor.Selection = new CodeRange(at);
        does(editor);
        return Said(editor);
    }

    private static string Said(CodeEditorController editor) =>
        $"{editor.Document.Text}|{editor.Selection.Anchor.Line}:{editor.Selection.Anchor.Column}-{editor.Selection.Focus.Line}:{editor.Selection.Focus.Column}";

    private static IEnumerable<string> OnDotNet(string language, string text)
    {
        var editor = new CodeEditorController(text, CodeLanguages.For(language));
        var document = editor.Document;
        for (var line = 0; line < document.LineCount; line++)
        {
            yield return $"brackets {line}: " + string.Join(" ", editor.Highlighter.TokensFor(document, line, true)
                .Select(token => $"{token.Start}+{token.Length}:{token.Kind.ToString().ToLowerInvariant()}"));
            yield return $"guide {line}: {editor.IndentGuides.LevelOf(line)}";
            for (var column = 0; column <= document.Line(line).Length; column++)
            {
                var at = new CodePosition(line, column);
                yield return $"{line}:{column} {editor.Highlighter.LanguageAt(document, at).Name}";
                yield return After(language, text, at, one => one.Execute(CodeCommand.NewLine));
                yield return After(language, text, at, one => one.Execute(CodeCommand.ToggleLineComment));
                yield return After(language, text, at, one =>
                {
                    one.Execute(CodeCommand.ToggleLineComment);
                    one.Execute(CodeCommand.ToggleLineComment);
                });
                yield return After(language, text, at, one => one.Execute(CodeCommand.Indent));
                yield return After(language, text, at, one => one.Execute(CodeCommand.DeleteLeft));
                foreach (var typed in Typed) yield return After(language, text, at, one => one.Type(typed));
            }
        }
    }

    [SkippableFact]
    public void AtEveryPlaceOfADocument_BothSidesDoTheSame()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var program = $$"""
            import { CodeEditorController, CodeLanguages, CodePosition, CodeRange } from '{{runtime}}';
            const typed = {{JsonSerializer.Serialize(Typed)}};
            const said = (editor) => {
              const { anchor, focus } = editor.selection;
              return `${editor.document.text}|${anchor.line}:${anchor.column}-${focus.line}:${focus.column}`;
            };
            for (const [language, text] of {{JsonSerializer.Serialize(Documents.Select(one => new[] { one.Language, one.Text }))}}) {
              const after = (at, does) => {
                const editor = new CodeEditorController(text, CodeLanguages.for(language));
                editor.select(new CodeRange(at));
                does(editor);
                return said(editor);
              };
              const editor = new CodeEditorController(text, CodeLanguages.for(language));
              const document = editor.document;
              const all = [];
              for (let line = 0; line < document.lineCount; line++) {
                all.push(`brackets ${line}: ` + editor.highlighter.tokensFor(document, line, true).map((t) => `${t.start}+${t.length}:${t.kind.toLowerCase()}`).join(' '));
                all.push(`guide ${line}: ${editor.indentGuides.levelOf(line)}`);
                for (let column = 0; column <= document.line(line).length; column++) {
                  const at = new CodePosition(line, column);
                  all.push(`${line}:${column} ${editor.highlighter.languageAt(document, at).name}`);
                  all.push(after(at, (one) => one.execute('newLine')));
                  all.push(after(at, (one) => one.execute('toggleLineComment')));
                  all.push(after(at, (one) => { one.execute('toggleLineComment'); one.execute('toggleLineComment'); }));
                  all.push(after(at, (one) => one.execute('indent')));
                  all.push(after(at, (one) => one.execute('deleteLeft')));
                  for (const c of typed) all.push(after(at, (one) => one.type(c)));
                }
              }
              console.log('=' + JSON.stringify(all));
            }
            """;
        var web = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n').Where(line => line.StartsWith('=')).ToList();

        web.Should().HaveCount(Documents.Length);
        for (var i = 0; i < Documents.Length; i++)
            JsonSerializer.Deserialize<List<string>>(web[i][1..])!.Should().Equal(OnDotNet(Documents[i].Language, Documents[i].Text), Documents[i].Language);
    }
}
