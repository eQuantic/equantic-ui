using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>What the languages of queries, scripts and settings do in the editor: where Enter puts the next line, what they fold by, and
/// that a line costs its length. What each one colours is <c>CodeLanguageColoursTests</c>', under .NET and in the browser.</summary>
public class CodeScriptLanguagesTests
{
    /// <summary>Types <paramref name="keys"/> where the <c>^</c> of <paramref name="text"/> stands, a line break being Enter.</summary>
    private static string Typed(string language, string text, string keys)
    {
        var before = text[..text.IndexOf('^')];
        var editor = new CodeEditorController(text.Remove(before.Length, 1), CodeLanguages.For(language))
        {
            Selection = new CodeRange(new CodePosition(before.Count(c => c == '\n'), before.Length - before.LastIndexOf('\n') - 1)),
        };
        foreach (var key in keys)
        {
            if (key == '\n') editor.Execute(CodeCommand.NewLine);
            else editor.Type(key);
        }
        var lines = editor.Document.Text.Split('\n');
        lines[editor.Caret.Line] = lines[editor.Caret.Line].Insert(editor.Caret.Column, "^");
        return string.Join("\n", lines);
    }

    [Theory]
    [InlineData("sh", "if a; then^", "\nb\nfi\n", "if a; then\n  b\nfi\n^")]
    [InlineData("sh", "for f in *; do # each^", "\ncat $f\ndone\n", "for f in *; do # each\n  cat $f\ndone\n^")]
    [InlineData("sh", "case $1 in^", "\na) b ;;\n*)\nc\n;;\nesac\n", "case $1 in\n  a) b ;;\n  *)\n    c\n    ;;\nesac\n^")]
    [InlineData("sh", "  a) b \"$(c)\" ;; # d^", "\n", "  a) b \"$(c)\" ;; # d\n  ^")]
    [InlineData("sh", "    b $(c) ;; # d^", "\n", "    b $(c) ;; # d\n  ^")]
    [InlineData("sh", "    b ';;'^", "\n", "    b ';;'\n    ^")]
    [InlineData("sh", "while true; do \\^", "\n", "while true; do \\\n  ^")]
    [InlineData("sh", "names=(^", "\na\n)\n", "names=(\n  a\n)\n^")]
    [InlineData("sh", "x=$(find . |\n  sort -u)^", "\n", "x=$(find . |\n  sort -u)\n  ^")]
    [InlineData("sh", "(\n  a\n)^", "\n", "(\n  a\n)\n^")]
    [InlineData("sh", "case $1 in\n  a) b=(\n    c\n  )^", "\n", "case $1 in\n  a) b=(\n    c\n  )\n  ^")]
    [InlineData("sh", "case $1 in\n  (start) run ;;^", "\n", "case $1 in\n  (start) run ;;\n  ^")]
    [InlineData("sh", "case $1 in\n  (start)^", "\nrun\n;;\n", "case $1 in\n  (start)\n    run\n    ;;\n  ^")]
    [InlineData("sql", "select^", "\na\nfrom\nb", "select\n  a\nfrom\n  b^")]
    [InlineData("dockerfile", "RUN a \\ ^", "\nb", "RUN a \\ \n    b^")]
    [InlineData("sql", "BEGIN^", "\nx;\nEND\n", "BEGIN\n  x;\nEND\n^")]
    [InlineData("sql", "  (\n    select^", "\nb", "  (\n    select\n      b^")]
    [InlineData("sql", "case when a then^", "\nb\nelse\nc\nend\n", "case when a then\n  b\nelse\n  c\nend\n^")]
    [InlineData("dockerfile", "RUN a \\^", "\nb \\\nc", "RUN a \\\n    b \\\n    c^")]
    [InlineData("yaml", "a: # b^", "\nc: 1\n", "a: # b\n  c: 1\n  ^")]
    [InlineData("yaml", "run: |^", "\na: b", "run: |\n  a: b^")]
    [InlineData("toml", "a = [^", "\n1,\n]", "a = [\n  1,\n]^")]
    [InlineData("powershell", "if ($a) {^", "\n$b\n}\n", "if ($a) {\n    $b\n}\n^")]
    [InlineData("ini", "[a]^", "\nb = 1", "[a]\nb = 1^")]
    public void Enter_FollowsTheWordsThatOpenAndCloseABlock(string language, string text, string keys, string said) =>
        Typed(language, text, keys).Should().Be(said);

    /// <summary>A word that closes a block may be the start of another one until Enter leaves it, and one that stands where it
    /// belongs stays there, as one with more of its line after the caret does.</summary>
    [Theory]
    [InlineData("sh", "  if a; then\n    ^\n", "file=1\n", "  if a; then\n    file=1\n    ^\n")]
    [InlineData("sh", "  if a; then\n    b\n  fi^", "\n", "  if a; then\n    b\n  fi\n  ^")]
    [InlineData("sh", "if a; then\n  b\n  fi^", "\n", "if a; then\n  b\nfi\n^")]
    [InlineData("sh", "if a; then\n  if b; then\n    c\n  fi\n  else^", "\n", "if a; then\n  if b; then\n    c\n  fi\nelse\n  ^")]
    [InlineData("sh", "  if a; then b\n  fi^", "\n", "  if a; then b\n  fi\n  ^")]
    [InlineData("sh", "  a\n  fi^", "\n", "  a\n  fi\n  ^")]
    [InlineData("sh", "while a; do\n  read x\n  done=1^", "\n", "while a; do\n  read x\n  done=1\n  ^")]
    [InlineData("sh", "while a; do\n  b\n  done<c^", "\n", "while a; do\n  b\ndone<c\n^")]
    [InlineData("sql", "(\n  select a\n  from t\n  where^", "\n", "(\n  select a\n  from t\n  where\n    ^")]
    [InlineData("sql", "  CASE WHEN a THEN b\n  END^", "\n", "  CASE WHEN a THEN b\n  END\n  ^")]
    [InlineData("sql", "begin\n  case a\n    when b then c\n    end^", "\n", "begin\n  case a\n    when b then c\n  end\n  ^")]
    [InlineData("sql", "begin\n  if a then\n    b;\n  end if;\n  end^", "\n", "begin\n  if a then\n    b;\n  end if;\nend\n^")]
    [InlineData("sh", "  if a; then\n    fi^ # b", "\n", "  if a; then\n    fi\n    ^ # b")]
    public void AWordThatClosesABlock_StepsBackWhenEnterLeavesIt(string language, string text, string keys, string said) =>
        Typed(language, text, keys).Should().Be(said);

    /// <summary>One undo takes the line and its step back.</summary>
    [Fact]
    public void TheStepBack_IsUndoneWithItsLine()
    {
        var editor = new CodeEditorController("if a; then\n  b\n  fi", CodeLanguages.Shell) { Selection = new CodeRange(new CodePosition(2, 4)) };
        editor.Execute(CodeCommand.NewLine);
        editor.Document.Text.Should().Be("if a; then\n  b\nfi\n");
        editor.Execute(CodeCommand.Undo);
        editor.Document.Text.Should().Be("if a; then\n  b\n  fi");
        editor.Caret.Should().Be(new CodePosition(2, 4));
    }

    [Theory]
    [InlineData("- a^", "\nb\n\n", "- a\n- b\n^")]
    [InlineData("steps:\n  - uses: x^", "\nwith:\nk: v", "steps:\n  - uses: x\n    with:\n      k: v^")]
    [InlineData("- - 1^", "\n2", "- - 1\n  - 2^")]
    [InlineData("- run: |^", "\na", "- run: |\n    a^")]
    [InlineData("- [a, b]^", "\n", "- [a, b]\n- ^")]
    [InlineData("- [a,^ b]", "\n", "- [a,\n  ^ b]")]
    [InlineData("- \"a^ b\"", "\n", "- \"a\n  ^ b\"")]
    public void AListOfYaml_GoesOnAfterEnter(string text, string keys, string said) => Typed("yaml", text, keys).Should().Be(said);

    [Theory]
    [InlineData("yaml", "on:\n- push\n- pull\njobs:\n  a:\n  - b: 1\n    c: 2\n  - d", "0-2 3-7 4-7 5-6")]
    [InlineData("toml", "a = 1\n[b]\nc = [\n  1,\n]\n\n# d\n[e]\n[f]\ng = 1\n\n", "1-6 2-3 8-9")]
    [InlineData("toml", "[a]\n  b = 1\n[c]", "0-1")]
    [InlineData("ini", "[a]\nb = 1\n  c = 2\n\n[d]\n[e]\nf = 1", "0-2 5-6")]
    public async Task WhatALanguageFoldsBy_IsItsOwn(string language, string text, string regions)
    {
        var provider = CodeLanguages.For(language).Folds;
        provider.Should().NotBeNull();
        var folds = await provider!.FoldsAsync(CodeDocument.FromText(text), CancellationToken.None);
        string.Join(" ", folds.OrderBy(fold => fold.StartLine).Select(fold => $"{fold.StartLine}-{fold.EndLine}")).Should().Be(regions);
    }

    /// <summary>An instruction of a Dockerfile that goes on holds the shell, so the lines after its first are edited as a script.</summary>
    [Fact]
    public void AnInstructionThatGoesOn_HoldsTheShell()
    {
        var editor = new CodeEditorController("RUN a \\\n  if b; then \\\n  c; fi\nUSER d", CodeLanguages.Dockerfile);
        string.Join(" ", Enumerable.Range(0, 4).Select(line => editor.Highlighter.LanguageAt(editor.Document, new CodePosition(line, 0)).Name))
            .Should().Be("Dockerfile Shell Shell Dockerfile");
    }

    /// <summary>What a line opens and nobody closes ends where the language says it must, so half a line typed does not colour the rest of
    /// the file.</summary>
    [Theory]
    [InlineData("yaml", "a: \"b")]
    [InlineData("yaml", "a: [b, {c")]
    [InlineData("toml", "a = [1,")]
    [InlineData("toml", "a = \"b")]
    [InlineData("ini", "a = \"b")]
    public void WhatNobodyCloses_EndsAtTheNextKey(string language, string line)
    {
        var highlighter = new CodeHighlighter(CodeLanguages.For(language));
        var alone = language == "yaml" ? "next: 1" : "next = 1";
        highlighter.TokensFor(CodeDocument.FromText(line + "\n" + alone), 1).Should()
            .Equal(new CodeHighlighter(CodeLanguages.For(language)).TokensFor(CodeDocument.FromText(alone), 0));
    }

    /// <summary>Counted in what is allocated, which no busy machine changes: a line of ten thousand marks that close nothing is read a fixed
    /// number of times.</summary>
    [Theory]
    [InlineData("sh", "a) ")]
    [InlineData("sh", "$( ")]
    [InlineData("sh", "\"$(")]
    [InlineData("sql", "$a$ ")]
    [InlineData("powershell", "\"$(")]
    [InlineData("dockerfile", "a) ")]
    [InlineData("toml", "\"")]
    [InlineData("yaml", "[")]
    [InlineData("yaml", "- ")]
    [InlineData("ini", "\"a")]
    public void ALineOfMarksThatCloseNothing_CostsItsLength(string language, string mark)
    {
        var tokens = new List<CodeToken>(100_000);
        var line = string.Concat(Enumerable.Repeat(mark, 10_000));
        var before = GC.GetAllocatedBytesForCurrentThread();
        CodeLanguages.For(language).Tokenize(line, CodeState.Start, tokens);
        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(60_000_000, "a copy of the line at each of them takes 200 million characters");
    }

    [Theory]
    [InlineData("SQL", "SQL")]
    [InlineData(".sh", "Shell")]
    [InlineData("bash", "Shell")]
    [InlineData("ps1", "PowerShell")]
    [InlineData("Dockerfile", "Dockerfile")]
    [InlineData("yml", "YAML")]
    [InlineData("toml", "TOML")]
    [InlineData("ini", "INI")]
    [InlineData(".editorconfig", "Properties")]
    [InlineData(".env", "Properties")]
    public void ALanguage_IsFoundByItsNameAndItsExtension(string name, string language) => CodeLanguages.For(name).Name.Should().Be(language);
}
