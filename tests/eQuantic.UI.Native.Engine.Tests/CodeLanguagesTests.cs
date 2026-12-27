using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The language registry finds a name however it is cased, and with or without an extension's dot.
/// It leaned on a case-insensitive comparer, which the transpiled twin never had: the browser keyed
/// a plain object exactly, so <c>For("CSharp")</c> coloured C# natively and plain text on the web
/// (found in review, #359). The keys are normalized by the registry itself now, on both sides, and
/// <c>code-editor.spec.ts</c> asks the twin the same questions.
/// </summary>
public class CodeLanguagesTests
{
    [Theory]
    [InlineData("csharp")]
    [InlineData("CSharp")]
    [InlineData("C#")]
    [InlineData("cs")]
    [InlineData(".CS")]
    public void ANameFindsItsLanguageInAnyCase(string name)
    {
        CodeLanguages.For(name).Should().BeSameAs(CodeLanguages.CSharp);
    }

    [Fact]
    public void ARegisteredDialectIsFoundInAnyCase_AndByItsExtension()
    {
        var dialect = new JsonLanguage();

        CodeLanguages.Register(".EqProbeDialect", dialect);

        CodeLanguages.For("eqprobedialect").Should().BeSameAs(dialect);
        CodeLanguages.For(".EQPROBEDIALECT").Should().BeSameAs(dialect);
    }

    [Fact]
    public void AnUnknownNameIsPlainText_NotAnError()
    {
        CodeLanguages.For("NoSuchLanguage").Should().BeSameAs(CodeLanguages.PlainText);
    }

    [Theory]
    [InlineData("java", "Java")]
    [InlineData(".kt", "Kotlin")]
    [InlineData("kts", "Kotlin")]
    [InlineData("golang", "Go")]
    [InlineData(".rs", "Rust")]
    [InlineData("h", "C")]
    [InlineData("C++", "C++")]
    [InlineData(".hpp", "C++")]
    [InlineData("Swift", "Swift")]
    [InlineData("phtml", "PHP")]
    public void AFilesExtension_FindsItsLanguage(string name, string language)
    {
        CodeLanguages.For(name).Name.Should().Be(language);
    }

    /// <summary>The commands follow a language's rules: what comments a line, what Enter indents by, and the block that
    /// folds.</summary>
    [Theory]
    [InlineData("java", "    ")]
    [InlineData("kotlin", "    ")]
    [InlineData("go", "\t")]
    [InlineData("rust", "    ")]
    [InlineData("c", "    ")]
    [InlineData("cpp", "    ")]
    [InlineData("swift", "    ")]
    [InlineData("php", "    ")]
    public void ALanguageWrittenWithBraces_IsCommentedIndentedAndFolded(string name, string step)
    {
        var editor = new CodeEditorController("f() {}", CodeLanguages.For(name)) { Selection = new CodeRange(new CodePosition(0, 5)) };
        editor.Folding.Delay = TimeSpan.Zero;

        editor.InsertNewLine();
        editor.Type('x');
        editor.Document.Text.Should().Be($"f() {{\n{step}x\n}}");

        editor.Folding.Regions.Should().ContainSingle().Which.StartLine.Should().Be(0);

        editor.ToggleLineComment();
        editor.Document.Text.Should().Be($"f() {{\n{step}// x\n}}");
        editor.ToggleLineComment();
        editor.Document.Text.Should().Be($"f() {{\n{step}x\n}}");
    }

    [Fact]
    public void ALifetimesQuote_DoesNotCloseItself_AndAStringsDoes()
    {
        var rust = new CodeEditorController("", CodeLanguages.Rust);
        rust.Type('\'');
        rust.Document.Text.Should().Be("'");

        var go = new CodeEditorController("", CodeLanguages.Go);
        go.Type('`');
        go.Document.Text.Should().Be("``");
    }

    /// <summary>A language of an app's own that says only its words.</summary>
    private sealed class ItsWordsAlone : CurlyBraceLanguage
    {
        public override string Name => "Toy";
        protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string> { "let" };
        protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string> { "num" };
    }

    [Fact]
    public void ALanguageThatSaysOnlyItsWords_HasTheCommentsAndTheConstantsOfItsFamily()
    {
        var toy = new ItsWordsAlone();
        var editor = new CodeEditorController("let a = null;", toy);
        var tokens = new List<CodeToken>();
        toy.Tokenize(editor.Document.Line(0), 0, tokens);
        tokens.Should().ContainSingle(token => token.Start == 8).Which.Kind.Should().Be(CodeTokenKind.Constant);

        editor.ToggleLineComment();
        editor.Document.Text.Should().Be("// let a = null;");
    }

    /// <summary>A string inside the expression of a string inside another, as deep as anyone writes them: a page that draws
    /// what a visitor sent has one stack to read it with, and here it is a small one.</summary>
    [Theory]
    [InlineData("swift", "\"\\(", ")\"")]
    [InlineData("kotlin", "\"${", "}\"")]
    [InlineData("typescript", "`${", "}`")]
    [InlineData("php", "\"{$a.", "}\"")]
    public void StringsNestedPastWhatIsRead_AreStillColoured(string name, string open, string close)
    {
        foreach (var line in new[] { Repeated(open, 30_000), Repeated(open, 30_000) + Repeated(close, 30_000) })
        {
            var tokens = new List<CodeToken>();
            var reading = new Thread(() => CodeLanguages.For(name).Tokenize(line, 0, tokens), 512 * 1024);
            reading.Start();
            reading.Join();
            tokens.Should().NotBeEmpty().And.OnlyContain(token => token.End <= line.Length);
        }
    }

    /// <summary>A <c>&lt;</c> may open a header of C, a here-document of PHP, a tag or a comment of a page, and a line of any
    /// length is asked at each of them.</summary>
    [Theory]
    [InlineData("c", "", "a < b; ")]
    [InlineData("php", "", "<<<(")]
    [InlineData("php", "<p>", "<?a ")]
    [InlineData("xml", "", "<a> ")]
    public void ALongLine_IsNotCopiedAtEachOfItsAngleBrackets(string name, string head, string mark)
    {
        var line = head + Repeated(mark, 10_000);
        var tokens = new List<CodeToken>(100_000);
        var before = GC.GetAllocatedBytesForCurrentThread();
        CodeLanguages.For(name).Tokenize(line, 0, tokens);
        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(50_000_000, "copying the line at each of them takes 200 million characters");
    }

    /// <summary>An attribute that does not close on its line is read to the end of it, and only the first one is.</summary>
    [Fact]
    public void AttributesThatNeverClose_AreReadForOnce()
    {
        var language = new AskedForStrings();
        var line = Repeated("[[", 5_000);
        language.Tokenize(line, 0, []);
        language.Asked.Should().BeLessThan(line.Length * 3);
    }

    private sealed class AskedForStrings : CLanguage
    {
        public int Asked { get; private set; }

        protected override CodeStringStart? StringAt(string line, int index)
        {
            Asked++;
            return base.StringAt(line, index);
        }
    }

    /// <summary>A run of marks that opens nothing is asked for a string at each of them, so no more than a string may take are
    /// counted.</summary>
    [Theory]
    [InlineData("swift", '#')]
    [InlineData("csharp", '$')]
    public void AString_IsOpenedByTwoHundredAndFiftyFiveMarksAtMost(string name, char mark)
    {
        foreach (var (marks, start) in new[] { (255, 0), (256, 1) })
        {
            var tokens = new List<CodeToken>();
            CodeLanguages.For(name).Tokenize(new string(mark, marks) + "\"a\"" + new string('#', name == "swift" ? 255 : 0), 0, tokens);
            tokens.Should().ContainSingle(token => token.Kind == CodeTokenKind.String).Which.Start.Should().Be(start);
        }
    }

    /// <summary>A string whose expression does not close is read once more, and the ones after it are read as text, so a
    /// line of them costs its length and not its square.</summary>
    [Fact]
    public void StringsWhoseExpressionNeverCloses_AreAskedForItOnce()
    {
        var language = new AskedForExpressions();
        var line = Repeated("\"a${\" ", 5_000);
        var tokens = new List<CodeToken>();
        language.Tokenize(line, 0, tokens);
        tokens.Should().HaveCount(5_000).And.OnlyContain(token => token.Kind == CodeTokenKind.String && token.Length == 5);
        language.Asked.Should().BeLessThan(line.Length * 2);
    }

    [Fact]
    public void AStringInAnExpression_IsReadSixteenDeep()
    {
        var language = new AskedForExpressions();
        language.Tokenize(Repeated("\"${", 100) + Repeated("}\"", 100), 0, []);
        language.Deepest.Should().Be(16);
    }

    private sealed class AskedForExpressions : CurlyBraceLanguage
    {
        private int _open;

        public int Asked { get; private set; }

        public int Deepest { get; private set; }

        public override string Name => "Asked";

        protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>();

        protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>();

        protected override int ExpressionEnd(string line, int index, char quote, int depth)
        {
            Asked++;
            if (line[index] != '$' || index + 1 >= line.Length || line[index + 1] != '{') return index;
            Deepest = Math.Max(Deepest, ++_open);
            var end = BalancedEnd(line, index + 2, '{', '}', depth);
            _open--;
            return end;
        }
    }

    private static string Repeated(string text, int times) => string.Concat(Enumerable.Repeat(text, times));

    [Fact]
    public void ACompletion_OffersEveryWordOfALanguage_TheSoftOnesToo()
    {
        CodeLanguages.Kotlin.Keywords.Should().Contain(["data", "fun", "Int", "null"]).And.OnlyHaveUniqueItems();
    }

    /// <summary>A completion replaces the word at the caret, so an entry with a mark before it writes the mark twice:
    /// <c>@@interface</c>.</summary>
    [Theory]
    [InlineData("csharp")]
    [InlineData("typescript")]
    [InlineData("java")]
    [InlineData("kotlin")]
    [InlineData("go")]
    [InlineData("rust")]
    [InlineData("c")]
    [InlineData("cpp")]
    [InlineData("swift")]
    [InlineData("php")]
    [InlineData("python")]
    public void WhatALanguageOffersToComplete_IsAWord(string name) =>
        CodeLanguages.For(name).Keywords.Should().NotBeEmpty().And.OnlyContain(word => word.All(CodeDocument.IsWordChar));
}
