using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A page holds a script and a README the code of a fence (#3085, #3090): which language is in force at a place, and what the
/// editor's commands do there. A <c>|</c> in a text is the caret, and two are the ends of a selection.
/// </summary>
public class CodeHeldLanguagesTests
{
    private const string Page = "<!DOCTYPE html>\n<style>\n  p { color: red }\n</style>\n<script>\n  let a = 1;\n</script>\n<p>x</p>";

    private static CodeEditorController Editor(string language, string text)
    {
        var first = text.IndexOf('|');
        var plain = text.Remove(first, 1);
        var second = plain.IndexOf('|');
        if (second >= 0) plain = plain.Remove(second, 1);
        var editor = new CodeEditorController(plain, CodeLanguages.For(language));
        editor.Selection = second < 0 ? new CodeRange(At(plain, first)) : new CodeRange(At(plain, first), At(plain, second));
        return editor;
    }

    private static CodePosition At(string text, int offset)
    {
        var before = text[..offset];
        return new CodePosition(before.Count(c => c == '\n'), offset - before.LastIndexOf('\n') - 1);
    }

    /// <summary>The text, a <c>|</c> at each end of the selection.</summary>
    private static string Said(CodeEditorController editor)
    {
        var lines = editor.Document.Text.Split('\n');
        var (start, end) = (editor.Selection.Start, editor.Selection.End);
        if (end != start) lines[end.Line] = lines[end.Line].Insert(end.Column, "|");
        lines[start.Line] = lines[start.Line].Insert(start.Column, "|");
        return string.Join("\n", lines);
    }

    private static string LanguageAt(string language, string text)
    {
        var editor = Editor(language, text);
        return editor.Highlighter.LanguageAt(editor.Document, editor.Caret).Name;
    }

    [Theory]
    [InlineData("html", "<p>|x</p>", "HTML")]
    [InlineData("html", "<style>|p{}</style>", "CSS")]
    [InlineData("html", "<style>p{}</sty|le>", "HTML")]
    [InlineData("html", "<scr|ipt>a</script>", "HTML")]
    [InlineData("html", "<script>\n  a|\n</script>", "TypeScript")]
    [InlineData("html", "<script>\n  a\n</script>|", "HTML")]
    [InlineData("html", "<script type=\"application/json\">\n|", "JSON")]
    [InlineData("html", "<script type=text/x-template>\n|", "Text")]
    [InlineData("markdown", "```cs|", "Markdown")]
    [InlineData("markdown", "```cs\n|", "C#")]
    [InlineData("markdown", "```cs\na|\n```", "C#")]
    [InlineData("markdown", "```cs\na\n```|", "Markdown")]
    [InlineData("markdown", "1. ```cs\n   a|\n   ```", "C#")]
    [InlineData("markdown", "- [ ] a\n  - ```cs\n    a\n    ```\n|", "Markdown")]
    [InlineData("html", "<script type=text/javascript>|", "TypeScript")]
    [InlineData("html", "<script type=application/json async>|", "JSON")]
    [InlineData("html", "<script type=text/x-template>|", "Text")]
    [InlineData("markdown", "```html\n<script>|", "TypeScript")]
    [InlineData("markdown", "```md\n```cs\na|", "C#")]
    [InlineData("markdown", "```md\n```md\na|", "Text")]
    [InlineData("html", "<style>a{co|lor:red}</style>", "CSS")]
    [InlineData("php", "<di|v>", "HTML")]
    [InlineData("php", "<p>\n|", "HTML")]
    [InlineData("php", "<?php |", "PHP")]
    [InlineData("php", "<script>\n<?php a ?>|", "TypeScript")]
    [InlineData("csharp", "a|", "C#")]
    public void TheLanguageOfAPlace_IsTheInnermostHeldThere(string language, string text, string held) =>
        LanguageAt(language, text).Should().Be(held);

    /// <summary>What is asked again after an edit is not the answer from before it.</summary>
    [Fact]
    public void TheLanguageOfAPlace_FollowsAnEdit()
    {
        var editor = Editor("html", "\n|");
        editor.Highlighter.LanguageAt(editor.Document, editor.Caret).Name.Should().Be("HTML");
        editor.Selection = new CodeRange(CodePosition.Start);
        editor.Insert("<script>");
        editor.Highlighter.LanguageAt(editor.Document, new CodePosition(1, 0)).Name.Should().Be("TypeScript");
        editor.Undo();
        editor.Highlighter.LanguageAt(editor.Document, new CodePosition(1, 0)).Name.Should().Be("HTML");
    }

    [Fact]
    public void AnEditInAScript_IsReadToTheEndOfWhatItOpened_AndNoFurther()
    {
        var editor = new CodeEditorController("<script>\na\nb /* c */\nd\n</script>\n<p>\n</p>", CodeLanguages.Html);
        editor.Highlighter.TokensFor(editor.Document, 6);
        var text = CodeDocument.FromText("<script>\n/* a\nb /* c */\nd\n</script>\n<p>\n</p>");
        editor.Highlighter.LineChanged(text, 1).Should().Be(2);
        editor.Highlighter.TokensFor(text, 2)[0].Should().Be(new CodeToken(0, 9, CodeTokenKind.Comment));
    }

    // ---- the comment ----------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("html", "<script>\n  |a();\n</script>", "<script>\n  |// a();\n</script>")]
    [InlineData("html", "<style>\n  |p {}\n</style>", "<style>\n  /* |p {} */\n</style>")]
    [InlineData("html", "<p>|x</p>", "<!-- <p>|x</p> -->")]
    [InlineData("html", "|<script>\n</script>", "<!-- |<script> -->\n</script>")]
    [InlineData("html", "<script>\n|</script>", "<script>\n<!-- |</script> -->")]
    [InlineData("css", "  |a {\n    b: c;|\n  }", "  /* |a {\n    b: c;| */\n  }")]
    [InlineData("css", "|", "/* | */")]
    [InlineData("css", "a| {}", "/* a| {} */")]
    [InlineData("css", "|/* a */\n.x { }\n/* b */|", "/* |/* a */\n.x { }\n/* b */| */")]
    [InlineData("css", "/* a */ x| /* b */", "/* /* a */ x| /* b */ */")]
    [InlineData("html", "<!-- a -->|<!-- b -->", "<!-- <!-- a -->|<!-- b --> -->")]
    [InlineData("xml", "<a>\n  <b/>|\n</a>", "<a>\n  <!-- <b/>| -->\n</a>")]
    [InlineData("markdown", "one |two", "<!-- one |two -->")]
    [InlineData("markdown", "```cs\n|a();\n```", "```cs\n|// a();\n```")]
    [InlineData("php", "<p>\n|<b>", "<p>\n<!-- |<b> -->")]
    [InlineData("php", "<?php\n|a();", "<?php\n|// a();")]
    [InlineData("php", "|<b>", "<!-- |<b> -->")]
    [InlineData("php", "|a();", "|// a();")]
    public void TheCommentCommand_FollowsTheLanguageOfTheLine_AndTakesItsOwnBackOff(string language, string before, string after)
    {
        var editor = Editor(language, before);
        editor.CanExecute(CodeCommand.ToggleLineComment).Should().BeTrue();

        editor.Execute(CodeCommand.ToggleLineComment).Should().BeTrue();
        Said(editor).Should().Be(after);

        editor.Execute(CodeCommand.ToggleLineComment).Should().BeTrue();
        Said(editor).Should().Be(before);

        editor.Undo();
        editor.Undo();
        editor.Document.Text.Should().Be(before.Replace("|", ""));
    }

    [Theory]
    [InlineData("/*a*/|", "a|")]
    [InlineData("/**/|", "|")]
    [InlineData("/* */|", "|")]
    [InlineData("/*/|", "/* /*/| */")]
    [InlineData("/* a /* b| */", "a /* b|")]
    [InlineData("  /* |a\n  b| */", "  |a\n  b|")]
    public void ACommentWrittenByHand_ComesOffToo(string before, string after)
    {
        var editor = Editor("css", before);
        editor.Execute(CodeCommand.ToggleLineComment);
        Said(editor).Should().Be(after);
    }

    [Theory]
    [InlineData("json")]
    [InlineData("text")]
    public void ALanguageWithNoComment_ClaimsNothing(string language) =>
        Editor(language, "a|").CanExecute(CodeCommand.ToggleLineComment).Should().BeFalse();

    // ---- enter ----------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("markdown", "```cs\nif (a) {|", "```cs\nif (a) {\n    |")]
    [InlineData("markdown", "```cs\nif (a) {|}", "```cs\nif (a) {\n    |\n}")]
    [InlineData("html", "<div>|</div>", "<div>\n  |\n</div>")]
    [InlineData("html", "<div>|", "<div>\n  |")]
    [InlineData("html", "  <br>|", "  <br>\n  |")]
    [InlineData("html", "  <IMG src=\"a\">|", "  <IMG src=\"a\">\n  |")]
    [InlineData("html", "  <b/>|", "  <b/>\n  |")]
    [InlineData("html", "  </b>|", "  </b>\n  |")]
    [InlineData("html", "<script>|</script>", "<script>\n  |\n</script>")]
    [InlineData("html", "<script>\nif (a) {|\n</script>", "<script>\nif (a) {\n  |\n</script>")]
    [InlineData("xml", "<a>|", "<a>\n  |")]
    [InlineData("xml", "<br>|", "<br>\n  |")]
    [InlineData("xml", "  </a>|", "  </a>\n  |")]
    [InlineData("xml", "<?xml version=\"1.0\"?>|", "<?xml version=\"1.0\"?>\n|")]
    [InlineData("xml", "a > b >|", "a > b >\n|")]
    [InlineData("css", "a {|}", "a {\n  |\n}")]
    [InlineData("markdown", "(|", "(\n|")]
    [InlineData("markdown", "- a|", "- a\n- |")]
    [InlineData("markdown", "  * a|b", "  * a\n  * |b")]
    [InlineData("markdown", "- |a", "- \n- |a")]
    [InlineData("markdown", "9. a|", "9. a\n10. |")]
    [InlineData("markdown", "1)  a|", "1)  a\n2)  |")]
    [InlineData("markdown", "- [x] a|", "- [x] a\n- [ ] |")]
    [InlineData("markdown", "> a|", "> a\n> |")]
    [InlineData("markdown", "> - a|", "> - a\n> - |")]
    [InlineData("markdown", "a\n- |", "a\n|")]
    [InlineData("markdown", "- [ ] |", "|")]
    [InlineData("markdown", "  - |", "  |")]
    [InlineData("markdown", "> |", "|")]
    [InlineData("markdown", "a|", "a\n|")]
    [InlineData("markdown", "-a|", "-a\n|")]
    [InlineData("markdown", "**a**|", "**a**\n|")]
    [InlineData("markdown", "* * *|", "* * *\n|")]
    [InlineData("markdown", "- - -|", "- - -\n|")]
    [InlineData("markdown", "> - - -|", "> - - -\n> |")]
    [InlineData("markdown", "1. ```sh|", "1. ```sh\n   |")]
    [InlineData("markdown", "- ```a``` b|", "- ```a``` b\n- |")]
    [InlineData("markdown", "```\n- a|", "```\n- a\n|")]
    [InlineData("php", "<div>|</div>", "<div>\n  |\n</div>")]
    [InlineData("php", "<p>\n<?php if (a) {|", "<p>\n<?php if (a) {\n    |")]
    public void Enter_FollowsTheLanguageOfTheLine(string language, string before, string after)
    {
        var editor = Editor(language, before);
        editor.Execute(CodeCommand.NewLine).Should().BeTrue();
        Said(editor).Should().Be(after);
    }

    // ---- typing ---------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("html", "<p>\n  <|", '/', "<p>\n</|")]
    [InlineData("html", "<p>\n  a <|", '/', "<p>\n  a </|")]
    [InlineData("html", "<p>\n  |", '<', "<p>\n  <|>")]
    [InlineData("html", "<script>\n  <|", '/', "<script>\n</|")]
    [InlineData("html", "<script>\n  |", '}', "<script>\n|}")]
    [InlineData("html", "<p>\n  |", '}', "<p>\n  }|")]
    [InlineData("html", "<script>\n|", '{', "<script>\n{|}")]
    [InlineData("html", "<p>\n|", '{', "<p>\n{|")]
    [InlineData("markdown", "|", '\'', "'|")]
    [InlineData("markdown", "|", '`', "`|`")]
    [InlineData("markdown", "`|`", '`', "``|")]
    [InlineData("markdown", "``|", '`', "```|")]
    [InlineData("csharp", "a = \"\"|", '"', "a = \"\"\"|")]
    [InlineData("markdown", "```cs\n|", '\'', "```cs\n'|'")]
    [InlineData("xml", "  <a>\n    <|", '/', "  <a>\n  </|")]
    public void WhatIsTyped_FollowsTheLanguageAtTheCaret(string language, string before, char typed, string after)
    {
        var editor = Editor(language, before);
        editor.Type(typed).Should().BeTrue();
        var said = Said(editor);
        // The bracket that closes a script's block goes where it closes, before the caret.
        said.Should().Be(typed == '}' && after.EndsWith("|}") ? after.Replace("|}", "}|") : after);
    }

    [Fact]
    public void ABracket_FindsItsPairByTheLanguageItIsIn()
    {
        var editor = new CodeEditorController("<script>\nif (a) { b(); }\n</script>\n{ }", CodeLanguages.Html);
        editor.MatchingBracket(new CodePosition(1, 7)).Should().Be(new CodePosition(1, 14));
        editor.MatchingBracket(new CodePosition(3, 0)).Should().BeNull();
        editor.MatchingBracket(new CodePosition(0, 0)).Should().Be(new CodePosition(0, 7));
    }

    // ---- brackets -------------------------------------------------------------------------------------------------------

    private static string Depths(string language, string text)
    {
        var document = CodeDocument.FromText(text);
        var highlighter = new CodeHighlighter(CodeLanguages.For(language));
        return string.Join("/", Enumerable.Range(0, document.LineCount).Select(line => string.Concat(highlighter.TokensFor(document, line, true)
            .Where(token => token.Kind is >= CodeTokenKind.BracketFirst and <= CodeTokenKind.BracketUnpaired)
            .Select(token => document.Line(line)[token.Start] + (token.Kind == CodeTokenKind.BracketUnpaired ? "!" : $"{token.Kind - CodeTokenKind.BracketFirst}")))));
    }

    [Theory]
    [InlineData("php", "<?php if (a) { ?>\n<b>(</b>\n<?php b(); } ?>", "(0)0{0//(1)1}0")]
    [InlineData("markdown", "```cs\n{ (\n```\n(\n```cs\n{ }\n```", "/{0(1////{0}0/")]
    [InlineData("html", "<script>\n{\n}\n</script>\n<style>\n}\n</style>", "/{0/}0///}!/")]
    [InlineData("csharp", "f($\"{a[0]} {{ (\");", "(0{1[2]2}1)0")]
    [InlineData("typescript", "f(`${a(", "(0{1(2")]
    public void TheBracketsOfALine_AreCountedInItsLanguage(string language, string text, string depths) =>
        Depths(language, text).Should().Be(depths);

    // ---- folding --------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("# A\ntext\n## B\ntext\n# C", "0-3 2-3")]
    [InlineData("# A\n\n## B\ntext\n\n\n# C\nx", "0-3 2-3 6-7")]
    [InlineData("```sh\n# no\nx\n```", "0-3")]
    [InlineData("#A\nx", "")]
    [InlineData("---\n# a: b\n---\n# A\nx", "3-4")]
    [InlineData("<!--\n```\n-->\n# A\nx", "3-4")]
    [InlineData("# A\n<!--\n# old\n-->\nx", "0-4")]
    [InlineData("# A\n`<!--`\n## B\nx", "0-3 2-3")]
    [InlineData("1. ```sh\n   # no\n   ```\n# A\nx", "0-2 3-4")]
    [InlineData("text\n  more", "")]
    public async Task Markdown_FoldsByItsHeadingsAndItsFences(string text, string folds)
    {
        var found = await CodeLanguages.Markdown.Folds!.FoldsAsync(CodeDocument.FromText(text), default);
        string.Join(" ", found.OrderBy(fold => fold.StartLine).Select(fold => $"{fold.StartLine}-{fold.EndLine}")).Should().Be(folds);
    }

    // ---- a language of an app's own -------------------------------------------------------------------------------------

    /// <summary>A line <c>%% sql</c> starts a cell in the language it names: the wiki's example.</summary>
    private sealed class NotebookLanguage : ICodeLanguage
    {
        public string Name => "Notebook";

        public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
        {
            if (line.StartsWith("%%"))
            {
                into.Add(new CodeToken(0, line.Length, CodeTokenKind.Attribute));
                return CodeState.Start with { Inside = CodeLanguages.For(line[2..].Trim()) };
            }
            return state.Inside is { } cell
                ? state with { Inner = cell.Tokenize(line, state.Inner ?? CodeState.Start, into) }
                : CodeState.Start;
        }
    }

    /// <summary>What an app's language says it holds is all it writes: the colours, the comment command and Enter follow the cell.</summary>
    [Fact]
    public void ALanguageOfAnApp_HoldsAnother_AndTheCommandsFollowIt()
    {
        var editor = new CodeEditorController("%% cs\nif (a) {}\n%% py\nb = 1", new NotebookLanguage());
        editor.Highlighter.TokensFor(editor.Document, 1, true)[0].Kind.Should().Be(CodeTokenKind.Keyword);

        editor.Selection = new CodeRange(new CodePosition(1, 8));
        editor.Execute(CodeCommand.NewLine);
        editor.Document.Text.Should().Be("%% cs\nif (a) {\n    \n}\n%% py\nb = 1");

        editor.Selection = new CodeRange(new CodePosition(5, 0));
        editor.Execute(CodeCommand.ToggleLineComment);
        editor.Document.Line(5).Should().Be("# b = 1");
        editor.Selection = new CodeRange(new CodePosition(4, 0));
        editor.Execute(CodeCommand.ToggleLineComment);
        editor.Document.Line(4).Should().Be("%% py", "the line that opens a cell is the notebook's, which has no comment");
    }

    // ---- what a line costs ----------------------------------------------------------------------------------------------

    /// <summary>What is held inside what is held has an end, so a line hands the next one no more than that.</summary>
    [Fact]
    public void ExpressionsInExpressions_AreReadSixteenDeep()
    {
        var line = string.Concat(Enumerable.Repeat("`${", 2_000));
        var state = CodeLanguages.TypeScript.Tokenize(line, CodeState.Start, []);
        var deep = 0;
        for (var around = state.Around; around is not null; around = around.Around) deep++;
        deep.Should().Be(16);
        state.Should().Be(CodeLanguages.TypeScript.Tokenize(line, CodeState.Start, []));
    }
}
