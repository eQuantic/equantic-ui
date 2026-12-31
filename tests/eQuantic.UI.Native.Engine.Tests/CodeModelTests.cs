using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The editor's MODEL, tested without a screen: a document made of lines, positions that survive
/// edits, and the arithmetic every caret movement depends on. None of this needs pixels, which is
/// exactly why it is worth having as a separate layer — an IDE built on this SDK gets to unit-test
/// its own commands the same way.
/// </summary>
public class CodeDocumentTests
{
    [Fact]
    public void LineEndingsAreNormalized_WhateverWasPasted()
    {
        CodeDocument.FromText("a\r\nb\rc\nd").Lines.Should().Equal("a", "b", "c", "d");
    }

    [Fact]
    public void OffsetsAndPositionsAreInverses()
    {
        var document = CodeDocument.FromText("one\ntwo\nthree");
        for (var offset = 0; offset <= document.Length; offset++)
            document.OffsetOf(document.PositionOf(offset)).Should().Be(offset, $"offset {offset}");
    }

    [Fact]
    public void ReplacingAcrossLinesJoinsWhatIsLeft()
    {
        var document = CodeDocument.FromText("first\nsecond\nthird");
        var range = new CodeRange(new CodePosition(0, 2), new CodePosition(2, 2));

        var next = document.Replace(range, "X", out var caret);

        next.Text.Should().Be("fiXird");
        caret.Should().Be(new CodePosition(0, 3));
    }

    [Fact]
    public void InsertingLinesPutsTheCaretAtTheEndOfWhatWasInserted()
    {
        var document = CodeDocument.FromText("ab");
        var next = document.Replace(new CodeRange(new CodePosition(0, 1)), "1\n2\n3", out var caret);

        next.Lines.Should().Equal("a1", "2", "3b");
        caret.Should().Be(new CodePosition(2, 1));
    }

    /// <summary>A replacement copies the lines whole and writes only the ones its range reaches (#3115): the document it
    /// makes is the text with the range written again, its caret ends what was inserted, and the one it came from keeps
    /// every line.</summary>
    [Fact]
    public void AReplacement_IsTheTextWithTheRangeWrittenAgain()
    {
        string[] inserted = ["", "x", "\n", "one\ntwo", "a\r\nb\rc\n", "\n\n"];
        var random = new Random(3115);
        for (var trial = 0; trial < 1_000; trial++)
        {
            var text = string.Join('\n', Enumerable.Range(0, random.Next(1, 6)).Select(_ => new string('l', random.Next(4))));
            var document = CodeDocument.FromText(text);
            var from = random.Next(text.Length + 1);
            var to = random.Next(from, text.Length + 1);
            var written = inserted[random.Next(inserted.Length)];
            var lines = written.Replace("\r\n", "\n").Replace('\r', '\n');

            var next = document.Replace(new CodeRange(document.PositionOf(from), document.PositionOf(to)), written, out var caret);

            next.Text.Should().Be(text[..from] + lines + text[to..], "trial {0}", trial);
            caret.Should().Be(next.PositionOf(from + lines.Length), "trial {0}", trial);
            document.Text.Should().Be(text, "a document is never written on");
        }
    }

    [Fact]
    public void HomeGoesToTheFirstRealCharacter_ThenToColumnZero()
    {
        var document = CodeDocument.FromText("    indented");

        var first = document.LineStart(new CodePosition(0, 8));
        first.Column.Should().Be(4, "the first press lands where the code starts");

        document.LineStart(first).Column.Should().Be(0, "the second takes the true start");
    }

    [Fact]
    public void AWordIsALetterRun_AndASymbolRunIsAWordToo()
    {
        var document = CodeDocument.FromText("foo.Bar => x");

        document.TextIn(document.WordAt(new CodePosition(0, 5))).Should().Be("Bar");
        document.TextIn(document.WordAt(new CodePosition(0, 8))).Should().Be("=>");
    }

    [Fact]
    public void ClampingKeepsACaretThatOutlivedAnEditInsideTheDocument()
    {
        var document = CodeDocument.FromText("short");
        document.Clamp(new CodePosition(99, 99)).Should().Be(new CodePosition(0, 5));
    }
}

/// <summary>
/// The tokenizers. What is tested is what a reader SEES — that a keyword is a keyword and a string
/// that opened two lines up is still a string — never the token count, which is an implementation
/// detail that would make every improvement a test failure.
/// </summary>
public class CodeTokenizerTests
{
    private static CodeTokenKind KindAt(ICodeLanguage language, string line, int column,
        CodeState? state = null)
    {
        var tokens = new List<CodeToken>();
        language.Tokenize(line, state ?? CodeState.Start, tokens);
        foreach (var token in tokens)
            if (column >= token.Start && column < token.End) return token.Kind;
        return CodeTokenKind.Plain;
    }

    [Fact]
    public void CSharp_ReadsKeywordsTypesStringsAndCalls()
    {
        const string line = "public static string Name() => \"hi\";";

        KindAt(CodeLanguages.CSharp, line, 0).Should().Be(CodeTokenKind.Keyword);   // public
        KindAt(CodeLanguages.CSharp, line, 14).Should().Be(CodeTokenKind.Type);     // string
        KindAt(CodeLanguages.CSharp, line, 21).Should().Be(CodeTokenKind.Function); // Name(
        KindAt(CodeLanguages.CSharp, line, 32).Should().Be(CodeTokenKind.String);   // "hi"
    }

    [Fact]
    public void CSharp_AnAttributeIsAnAttribute()
    {
        KindAt(CodeLanguages.CSharp, "    [Fact]", 5).Should().Be(CodeTokenKind.Attribute);
    }

    [Fact]
    public void CSharp_AnInterpolatedStringKeepsItsDollar()
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.CSharp.Tokenize("var x = $\"a{b}\";", 0, tokens);
        var text = tokens.First(t => t.Kind == CodeTokenKind.String);
        text.Start.Should().Be(8, "the $ opens the string and belongs to it");
    }

    /// <summary>
    /// A string's prefix is read AT the prefix. A `$` right after an operator joined the operator's
    /// token (runs of one kind merge), and the string then claimed the same `$`, so the two tokens
    /// overlapped: the block drew the `$` twice and every caret after it stood a cell off its glyph.
    /// </summary>
    [Theory]
    [InlineData("f = x=>$\"\"\"{x}\"\"\";", 7)]
    [InlineData("f = x=>$\"{x}\";", 7)]
    [InlineData("var p = x+@$\"C:\\{dir}\\f\";", 10)]
    [InlineData("var p = x+$@\"a\"\"b\";", 10)]
    public void CSharp_AStringsPrefixIsItsOwn_EvenAfterAnOperator(string line, int prefix)
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.CSharp.Tokenize(line, 0, tokens);

        for (var i = 1; i < tokens.Count; i++)
            tokens[i].Start.Should().BeGreaterThanOrEqualTo(tokens[i - 1].End, "no two tokens share a character");
        tokens.First(t => t.Kind == CodeTokenKind.String).Start.Should().Be(prefix);
    }

    /// <summary>`@$"…"` and `$@"…"` are VERBATIM: a backslash is a character and `""` is a quote.</summary>
    [Fact]
    public void CSharp_AnInterpolatedVerbatimStringIsVerbatim()
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.CSharp.Tokenize("var p = @$\"C:\\\"; var q = 1;", 0, tokens);

        tokens.Single(t => t.Kind == CodeTokenKind.String).End.Should().Be(15, "the string ends at its quote");
        KindAt(CodeLanguages.CSharp, "var p = @$\"C:\\\"; var q = 1;", 17).Should().NotBe(CodeTokenKind.String,
            "the var after it is code");
    }

    /// <summary>A raw string takes no `@`: `@$"""` opens a verbatim string whose first character is
    /// an escaped quote, and treating it as raw coloured the rest of the file as a string.</summary>
    [Fact]
    public void CSharp_ARawStringTakesNoAt()
    {
        var first = new List<CodeToken>();
        var state = CodeLanguages.CSharp.Tokenize("var s = @$\"\"\"{name}\"\" is here\";", 0, first);

        KindAt(CodeLanguages.CSharp, "int x = 1;", 0, state).Should().NotBe(CodeTokenKind.String,
            "the string ended on its own line");
    }

    [Fact]
    public void ABlockCommentSurvivesTheLineBreak()
    {
        var tokens = new List<CodeToken>();
        var state = CodeLanguages.CSharp.Tokenize("/* opened", 0, tokens);
        state.Should().NotBe(CodeState.Start, "the next line starts inside the comment");

        KindAt(CodeLanguages.CSharp, "still a comment", 3, state).Should().Be(CodeTokenKind.Comment);

        tokens.Clear();
        var closed = CodeLanguages.CSharp.Tokenize("done */ var x;", state, tokens);
        closed.Should().Be(CodeState.Start, "the comment ended, and the rest of the line is code again");
        KindAt(CodeLanguages.CSharp, "done */ var x;", 8, state).Should().Be(CodeTokenKind.Type);
    }

    /// <summary>
    /// A C# 11 RAW string is one string, quotes and all, and it runs across lines to the same run of
    /// quotes. It was read as ordinary strings side by side, so a quote inside one ended it and the
    /// words after it were coloured as code, and the lines of a multi-line one were coloured as code
    /// throughout.
    /// </summary>
    [Fact]
    public void CSharp_ARawStringIsOneString_QuotesInsideIt_AndAcrossLines()
    {
        var tokens = new List<CodeToken>();
        var single = "var s = \"\"\"He said \"hi\" there\"\"\";";
        CodeLanguages.CSharp.Tokenize(single, 0, tokens).Should().Be(CodeState.Start);
        tokens.Should().Contain(new CodeToken(8, 24, CodeTokenKind.String), "the literal is one string");

        tokens.Clear();
        var state = CodeLanguages.CSharp.Tokenize("var t = $\"\"\"", 0, tokens);
        state.Should().NotBe(CodeState.Start, "the next line starts inside the raw string");
        KindAt(CodeLanguages.CSharp, "    if (x) { return; }", 6, state).Should().Be(CodeTokenKind.String);

        tokens.Clear();
        var closed = CodeLanguages.CSharp.Tokenize("    \"\"\"; var y;", state, tokens);
        closed.Should().Be(CodeState.Start, "the same run of quotes closed it");
        KindAt(CodeLanguages.CSharp, "    \"\"\"; var y;", 9, state).Should().Be(CodeTokenKind.Type);
    }

    [Fact]
    public void CSharp_AVerbatimStringRunsAcrossLines()
    {
        var tokens = new List<CodeToken>();
        var state = CodeLanguages.CSharp.Tokenize("var path = @\"C:\\one", 0, tokens);
        state.Should().NotBe(CodeState.Start);
        KindAt(CodeLanguages.CSharp, "two\";", 1, state).Should().Be(CodeTokenKind.String);
    }

    [Fact]
    public void TypeScript_TemplateLiteralsAndDecorators()
    {
        var tokens = new List<CodeToken>();
        var state = CodeLanguages.TypeScript.Tokenize("const t = `line one", 0, tokens);
        state.Should().NotBe(CodeState.Start, "a template literal spans lines");

        KindAt(CodeLanguages.TypeScript, "@Component", 0).Should().Be(CodeTokenKind.Attribute);
        KindAt(CodeLanguages.TypeScript, "let x: number = 1;", 7).Should().Be(CodeTokenKind.Type);
    }

    /// <summary>A slash opens a regular expression where a value can start, and divides after one.</summary>
    [Theory]
    [InlineData("x = /a\"b/g;", "/a\"b/g")]
    [InlineData("f(/[/]/)", "/[/]/")]
    [InlineData("return /a/", "/a/")]
    [InlineData("a => /b\\/c/.test(a)", "/b\\/c/")]
    [InlineData("/a/.test(b)", "/a/")]
    [InlineData("/* a */ /b/", "/b/")]
    [InlineData("a / b / c", "")]
    [InlineData("f(a) / b / c", "")]
    [InlineData("a[0] / b / c", "")]
    [InlineData("a++ / b / c", "")]
    [InlineData("{a} / b / c", "")]
    [InlineData("this / b / c", "")]
    [InlineData("a = b / 2;", "")]
    [InlineData("a = / 2;", "")]
    [InlineData("<b>c</b><i>d</i>", "")]
    [InlineData("<b>/c/</b>", "")]
    // A value stands after the second slash, or right before the first, so the two divide.
    [InlineData("f(total! / (a / b))", "")]
    [InlineData("/ (a + b) / 2;", "")]
    [InlineData("range.from / (a / b)", "")]
    [InlineData("from / (a / b)", "")]
    [InlineData("a?.type / b / (c)", "")]
    [InlineData("/></div>", "")]
    [InlineData("/>{a}</s>", "")]
    [InlineData("x = !/a/.test(b)", "/a/")]
    [InlineData("return!/a/.test(b)", "/a/")]
    [InlineData("if(a)!/[(]/.test(b)&&c()", "/[(]/")]
    [InlineData("if(a){}!/[(]/.test(b)", "/[(]/")]
    [InlineData("f(a)! / (b / c)", "")]
    [InlineData("f(a)! / b / 2", "")]
    [InlineData("x = (f(a)! / (b / -c));", "")]
    [InlineData("x = (f(a)! / (b / [c][0]));", "")]
    [InlineData("x = (f(a)!/(b/-c));", "")]
    [InlineData("a[0]! / b / [c]", "")]
    [InlineData("a! / b, c.replace(/[(]/g, d)", "/[(]/g")]
    [InlineData("/ (a / b), c.replace(/[(]/g, d)", "/[(]/g")]
    [InlineData("[.../a/g[b]]", "/a/g")]
    [InlineData("x = [...new /a/]", "/a/")]
    [InlineData("/>/g, b", "/>/g")]
    [InlineData("a = /b/ // c", "/b/")]
    [InlineData("a = /b/ /* c */", "/b/")]
    [InlineData("a = /b/ as RegExp", "/b/")]
    [InlineData("a = /b/ instanceof c ? d : e", "/b/")]
    public void TypeScript_ReadsARegularExpressionAsOneLiteral(string line, string literal)
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.TypeScript.Tokenize(line, 0, tokens).Should().Be(CodeState.Start);
        string.Concat(tokens.Where(token => token.Kind == CodeTokenKind.String).Select(token => line[token.Start..token.End]))
            .Should().Be(literal);
    }

    /// <summary>One that does not close is no literal, and none is looked for after it: a line of them is read once, and not
    /// to its end at each slash.</summary>
    [Fact]
    public void TypeScript_LooksOnceForWhereARegularExpressionCloses()
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.TypeScript.Tokenize("x = /[a(; y = /b/", 0, tokens).Should().Be(CodeState.Start);
        tokens.Should().NotContain(token => token.Kind == CodeTokenKind.String);
    }

    /// <summary>What a directive says is a text, and what stands before it is what it was.</summary>
    [Theory]
    [InlineData("csharp", "#region 1) Setup, and what isn't", "1) Setup, and what isn't")]
    [InlineData("csharp", "    #  endregion (one", "(one")]
    [InlineData("csharp", "#error Not (yet", "Not (yet")]
    [InlineData("csharp", "#region", "")]
    [InlineData("csharp", "#if (A) // region (b", "")]
    [InlineData("csharp", "a # region (b", "")]
    [InlineData("c", "#error \"a (\" b", "\"a (\" b")]
    [InlineData("cpp", "#  warning (a", "(a")]
    [InlineData("cpp", "#define error (a", "")]
    public void ADirective_SaysAText(string language, string line, string text)
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.For(language).Tokenize(line, CodeState.Start, tokens).Should().Be(CodeState.Start);
        string.Concat(tokens.Where(token => token.Kind == CodeTokenKind.String).Select(token => line[token.Start..token.End]))
            .Should().Be(text);
    }

    /// <summary>What an error of C's preprocessor says goes on after a backslash that ends its line, and ends where a comment
    /// opens, which is read as any other is.</summary>
    [Theory]
    [InlineData("#error See (a \\|b) instead \\|c) d|int e;", "String See (a \\|String b) instead \\|String c) d|")]
    [InlineData("#error \\|(a|(b", "String \\|String (a|")]
    [InlineData("#warning Old /* kept for|the (series */ int a;", "String Old  Comment /* kept for|Comment the (series */")]
    [InlineData("#warning Old // a (b|c", "String Old  Comment // a (b|")]
    [InlineData("#error // a (b|c", "Comment // a (b|")]
    [InlineData("#error a /* b ( */ c (|d", "String a /* b ( */ c (|")]
    [InlineData("#error \"http://a (\" /* b|c */", "String \"http://a (\"  Comment /* b|Comment c */")]
    [InlineData("#error 5\" wide // b|c", "String 5\" wide  Comment // b|")]
    [InlineData("#error a \\||(b", "String a \\||")]
    public void AMessageOfC_GoesOnAfterABackslash_AndEndsAtAComment(string lines, string texts)
    {
        var state = CodeState.Start;
        var said = new List<string>();
        foreach (var line in lines.Split('|'))
        {
            var tokens = new List<CodeToken>();
            state = CodeLanguages.For("c").Tokenize(line, state, tokens);
            said.Add(string.Join(" ", tokens.Where(token => token.Kind is CodeTokenKind.String or CodeTokenKind.Comment)
                .Select(token => $"{token.Kind} {line[token.Start..token.End]}")));
        }
        said.Should().Equal(texts.Split('|'));
        state.Should().Be(CodeState.Start);
    }

    [Theory]
    [InlineData("[A(\"]\")] B", "[A(\"]\")]")]
    [InlineData("[A(']')] B", "[A(']')]")]
    [InlineData("[A(@\"\\\", \"]\")] B", "[A(@\"\\\", \"]\")]")]
    [InlineData("[A(\"\"\"a\"]\"\"\")] B", "[A(\"\"\"a\"]\"\"\")]")]
    public void CSharp_AnAttributeEndsPastTheStringsItIsGiven(string line, string attribute)
    {
        var tokens = new List<CodeToken>();
        CodeLanguages.CSharp.Tokenize(line, 0, tokens);
        line[tokens[0].Start..tokens[0].End].Should().Be(attribute);
        tokens[0].Kind.Should().Be(CodeTokenKind.Attribute);
    }

    [Fact]
    public void Python_DocstringsCommentsAndDecorators()
    {
        var tokens = new List<CodeToken>();
        var state = CodeLanguages.Python.Tokenize("\"\"\"opened", 0, tokens);
        state.Should().NotBe(CodeState.Start);
        KindAt(CodeLanguages.Python, "still the docstring", 2, state).Should().Be(CodeTokenKind.String);

        KindAt(CodeLanguages.Python, "def run(self):", 0).Should().Be(CodeTokenKind.Keyword);
        KindAt(CodeLanguages.Python, "def run(self):", 4).Should().Be(CodeTokenKind.Function);
        KindAt(CodeLanguages.Python, "def run(self):", 8).Should().Be(CodeTokenKind.Constant);
        KindAt(CodeLanguages.Python, "# a note", 2).Should().Be(CodeTokenKind.Comment);
        KindAt(CodeLanguages.Python, "@property", 0).Should().Be(CodeTokenKind.Attribute);
    }

    [Fact]
    public void Json_TellsAKeyFromAValue()
    {
        const string line = "  \"name\": \"eQuantic\",";
        KindAt(CodeLanguages.Json, line, 3).Should().Be(CodeTokenKind.Property);
        KindAt(CodeLanguages.Json, line, 12).Should().Be(CodeTokenKind.String);
    }

    [Fact]
    public void Xml_TagsAttributesAndComments()
    {
        const string line = "<Project Sdk=\"eQuantic\">";
        KindAt(CodeLanguages.Xml, line, 2).Should().Be(CodeTokenKind.Keyword);   // Project
        KindAt(CodeLanguages.Xml, line, 10).Should().Be(CodeTokenKind.Property); // Sdk
        KindAt(CodeLanguages.Xml, line, 15).Should().Be(CodeTokenKind.String);

        var tokens = new List<CodeToken>();
        var state = CodeLanguages.Xml.Tokenize("<!-- opened", 0, tokens);
        KindAt(CodeLanguages.Xml, "still commented", 3, state).Should().Be(CodeTokenKind.Comment);
    }

    /// <summary>
    /// A language skips the white space its OWN grammar has (#3035). Every lexer asked
    /// <c>char.IsWhiteSpace</c>, which is C#'s set and wider than JSON's, XML's and Python's, so a
    /// file those parsers refuse was coloured as if it were right. The sets are what a parser of each
    /// language skips between two tokens, measured over every UTF-16 code unit, and
    /// <c>code-editor.spec.ts</c> asks the twin the same.
    /// </summary>
    [Theory]
    [InlineData("json", "0009 000A 000D 0020")]
    [InlineData("xml", "0009 000A 000D 0020")]
    [InlineData("python", "0009 000A 000C 000D 0020")]
    [InlineData("csharp", CSharpWhiteSpace)]
    [InlineData("typescript", CSharpWhiteSpace)]
    public void ALanguageSkipsItsOwnWhiteSpace_AndNothingElse(string name, string expected)
    {
        var language = CodeLanguages.For(name);
        var skipped = new List<string>();
        var tokens = new List<CodeToken>();
        for (var unit = 0; unit <= char.MaxValue; unit++)
        {
            tokens.Clear();
            language.Tokenize("1" + (char)unit + "2", 0, tokens);
            if (!tokens.Any(token => token.Start <= 1 && token.End > 1)) skipped.Add(unit.ToString("X4"));
        }

        string.Join(" ", skipped).Should().Be(expected);
    }

    /// <summary>C#'s white space and new lines, which are what <c>char.IsWhiteSpace</c> accepts.</summary>
    private const string CSharpWhiteSpace =
        "0009 000A 000B 000C 000D 0020 0085 00A0 1680 2000 2001 2002 2003 2004 2005 2006 2007 2008 2009 200A 2028 2029 202F 205F 3000";

    /// <summary>
    /// What a reader sees of it: a name is a key, an attribute or a call by what follows it, and only
    /// the language's own white space may stand between the two. A no-break space comes with code
    /// pasted from a web page.
    /// </summary>
    [Theory]
    [InlineData("json", "\"name\"", ":", CodeTokenKind.Property, CodeTokenKind.String)]
    [InlineData("python", "name", "(", CodeTokenKind.Function, CodeTokenKind.Plain)]
    [InlineData("csharp", "name", "(", CodeTokenKind.Function, CodeTokenKind.Function)]
    public void ANameIsReadPastTheLanguagesOwnWhiteSpaceAlone(string name, string word, string follower,
        CodeTokenKind pastItsOwn, CodeTokenKind pastAnother)
    {
        var language = CodeLanguages.For(name);

        KindAt(language, word + " \t" + follower, 0).Should().Be(pastItsOwn);
        KindAt(language, word + "\u00A0" + follower, 0).Should().Be(pastAnother);
        KindAt(language, word + "\u0085" + follower, 0).Should().Be(pastAnother);
    }

    /// <summary>An attribute is one inside its tag: in the text of a page, <c>name = 1</c> is text.</summary>
    [Theory]
    [InlineData("<a name \t=", 3, CodeTokenKind.Property)]
    [InlineData("<a name\u00A0=", 3, CodeTokenKind.Plain)]
    [InlineData("<a name\u0085=", 3, CodeTokenKind.Plain)]
    [InlineData("name \t=", 0, CodeTokenKind.Plain)]
    public void AnAttributeOfXml_IsReadPastItsOwnWhiteSpace_InItsTag(string line, int column, CodeTokenKind kind) =>
        KindAt(CodeLanguages.Xml, line, column).Should().Be(kind);

    [Fact]
    public void AnUnknownLanguageFallsBackToPlainText_RatherThanFailing()
    {
        CodeLanguages.For("brainfuck").Should().BeSameAs(CodeLanguages.PlainText);
        CodeLanguages.For(".cs").Should().BeSameAs(CodeLanguages.CSharp);
        CodeLanguages.For(null).Should().BeSameAs(CodeLanguages.PlainText);
    }

    /// <summary>
    /// An edit that rewrites several lines without changing how many there are (⌘/ or Tab over a
    /// selection) re-colours EVERY one of them. Only the first was, and the rest kept the tokens of
    /// the text they used to hold: colours off by the indent Tab added, and a line ⌘/ emptied kept a
    /// comment token longer than itself, which the block cannot draw.
    /// </summary>
    [Fact]
    public void AnEditThatRewritesSeveralLines_RecoloursEachOfThem()
    {
        var editor = new CodeEditorController("// a\n//\n// b\nint x = 1;", CodeLanguages.CSharp);
        for (var line = 0; line < 4; line++) editor.Highlighter.TokensFor(editor.Document, line);

        editor.Selection = new CodeRange(new CodePosition(0, 0), new CodePosition(2, 4));
        editor.ToggleLineComment();
        SameAsFresh(editor);

        editor.Selection = new CodeRange(new CodePosition(0, 0), new CodePosition(3, 3));
        editor.Indent();
        SameAsFresh(editor);
    }

    private static void SameAsFresh(CodeEditorController editor)
    {
        var fresh = new CodeHighlighter(editor.Highlighter.Language);
        for (var line = 0; line < editor.Document.LineCount; line++)
            editor.Highlighter.TokensFor(editor.Document, line).Should().Equal(
                fresh.TokensFor(editor.Document, line), $"line {line} is coloured by what it says now");
    }

    /// <summary>
    /// The whole point of the carried state: changing one line re-colours only what it affects.
    /// </summary>
    [Fact]
    public void TheHighlighterRecoloursOnlyWhatChanged()
    {
        var document = CodeDocument.FromText("var a = 1;\nvar b = 2;\nvar c = 3;");
        var highlighter = new CodeHighlighter(CodeLanguages.CSharp);
        highlighter.TokensFor(document, 2);                       // warm every line

        var edited = document.Replace(
            new CodeRange(new CodePosition(1, 0), new CodePosition(1, 10)), "var b = 22;", out _);

        highlighter.LineChanged(edited, 1).Should().Be(1, "nothing below line 1 means anything else");

        var opened = edited.Replace(
            new CodeRange(new CodePosition(0, 0), new CodePosition(0, 10)), "/* open", out _);
        highlighter.LineChanged(opened, 0).Should().BeGreaterThan(0,
            "an unterminated comment changes what every line below it means");
    }
}
