using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The colour of each bracket by how deep its pair is (#1125), as the engine reads it: a line of digits under the code
/// says which of the three each one has, and an <c>x</c> one that closes nothing.
/// </summary>
public class CodeBracketColoursTests
{
    /// <summary>Under each bracket the number of its colour, or <c>x</c>, and a dot under everything else.</summary>
    private static string Depths(CodeEditorController editor, int line)
    {
        var said = new string('.', editor.Document.Line(line).Length).ToCharArray();
        foreach (var token in editor.Highlighter.TokensFor(editor.Document, line, colorBrackets: true))
        {
            if (token.Kind is < CodeTokenKind.BracketFirst or > CodeTokenKind.BracketUnpaired) continue;
            token.Length.Should().Be(1);
            said[token.Start] = token.Kind == CodeTokenKind.BracketUnpaired ? 'x' : (char)('1' + (token.Kind - CodeTokenKind.BracketFirst));
        }
        return new string(said);
    }

    private static CodeEditorController Editor(string text, string language = "csharp") => new(text, CodeLanguages.For(language));

    /// <summary>Says that the third character of every line is a parameter.</summary>
    private sealed class Names : ICodeSemanticTokenProvider
    {
        public Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeSemanticToken>?>([.. Enumerable.Range(0, document.LineCount).Select(line =>
                new CodeSemanticToken(new CodeRange(new CodePosition(line, 2), new CodePosition(line, 3)), CodeTokenKind.Parameter))]);
    }

    [Theory]
    [InlineData("f(a[b(c{d(e)})])", ".1.2.3.1.2.21321")]
    [InlineData("()()[]{}", "11111111")]
    // One that closes nothing, whatever is open around it.
    [InlineData("a) + (b]", ".x...1.x")]
    // What was opened inside a pair and never closed does not take its end away from it.
    [InlineData("{ f(a; }", "1..2...1")]
    [InlineData("([)]", "121x")]
    // A string and a comment have none.
    [InlineData("f(\"(\", ')') // )", ".1........1.....")]
    // An attribute has, and the strings it is given have none.
    [InlineData("[Page(\"/a(b\")] f()", "1....2......21..11")]
    // The grammar takes a list at the head of a line for an attribute, up to its first closing bracket.
    [InlineData("[[1, 2], [3]]", "12....2..2.21")]
    public void EachPair_HasTheColourOfItsDepth(string code, string depths) => Depths(Editor(code), 0).Should().Be(depths);

    /// <summary>What is open is shared by the brackets in it and by the lines under it, so many of them cost their number.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    public void BracketsThatNeverClose_CostTheirNumber(string between)
    {
        var editor = Editor(string.Join(between, Enumerable.Repeat("[", 20_000)));
        var last = editor.Document.LineCount - 1;
        editor.Highlighter.TokensFor(editor.Document, last);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var tokens = editor.Highlighter.TokensFor(editor.Document, last, colorBrackets: true);
        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(50_000_000, "a list of what is open at each of them takes 400 million bytes");
        tokens[^1].Kind.Should().Be(CodeTokenKind.BracketSecond, "19,999 are open around it");
    }

    private const string Nested = "class A\n{\n    void F()\n    {\n        G(\n            H());\n    }\n}\n}";

    private static readonly string[] NestedDepths =
    [
        ".......", "1", "..........22", "....2", ".........3", ".............113.", "....2", "1", "x",
    ];

    private static IEnumerable<string> AllDepths(CodeEditorController editor) =>
        Enumerable.Range(0, editor.Document.LineCount).Select(line => Depths(editor, line));

    [Fact]
    public void ALine_TakesWhatIsOpenAboveIt_WhicheverIsAskedFirst()
    {
        var editor = Editor(Nested);
        Depths(editor, 5).Should().Be(NestedDepths[5]);
        AllDepths(editor).Should().Equal(NestedDepths);
    }

    /// <summary>What an edit does to the lines under it is there when they are next drawn: a bracket more, one less, lines
    /// put in and taken out, and a comment opened over all of them.</summary>
    [Fact]
    public void AnEdit_ColoursTheLinesUnderItAgain()
    {
        var editor = Editor(Nested);
        AllDepths(editor).Should().Equal(NestedDepths);

        void Follows(string why) => AllDepths(editor).Should().Equal(AllDepths(Editor(editor.Document.Text)), why);

        editor.Apply(new CodeRange(new CodePosition(0, 7)), " (");
        Depths(editor, 1).Should().Be("2", "a parenthesis is open over it");
        Follows("a bracket more");
        editor.Undo();
        AllDepths(editor).Should().Equal(NestedDepths);

        editor.Apply(new CodeRange(new CodePosition(1, 0), new CodePosition(1, 1)), "");
        Depths(editor, 7).Should().Be("x", "nothing is left for it to close");
        Follows("one less");
        editor.Undo();

        editor.Apply(new CodeRange(new CodePosition(3, 5)), "\n{\n(");
        Follows("lines put in");
        editor.Apply(new CodeRange(new CodePosition(2, 0), new CodePosition(5, 0)), "");
        Follows("and taken out");
        editor.Undo();
        editor.Apply(new CodeRange(CodePosition.Start), "/*");
        AllDepths(editor).Should().OnlyContain(line => line.All(c => c == '.'), "it is all a comment");
    }

    [Fact]
    public void AnotherLanguage_AndAnotherDocument_AreReadFromTheTop()
    {
        var editor = Editor("f(\n)");
        Depths(editor, 1).Should().Be("1");
        editor.Document = CodeDocument.FromText("f\n)");
        Depths(editor, 1).Should().Be("x");
        editor.Highlighter.UseLanguage(CodeLanguages.PlainText);
        Depths(editor, 1).Should().Be(".", "a bracket in prose nests nothing");
    }

    /// <summary>What a language writes in quotes, or between the slashes of a regular expression, is text. A bracket in it
    /// takes no colour, and moves none of the line under it, whose own is the first.</summary>
    [Theory]
    [InlineData("csharp", "[InlineData(')')]", "1..........2...21")]
    [InlineData("csharp", "[InlineData('(', \"a\\\")\")]", "1..........2...........21")]
    [InlineData("csharp", "[Matches(@\"(\"\"[\")]", "1.......2.......21")]
    [InlineData("csharp", "[Matches(\"^[a-z]+$\")]", "1.......2..........21")]
    [InlineData("json", "{ \"1) a\": [1], \"b[0\": 2 }", "1.........2.2...........1")]
    [InlineData("typescript", "f(a.b(/\\)/g, c));", ".1...2........21.")]
    [InlineData("typescript", "const a = /[(/]\\(/;", "...................")]
    [InlineData("typescript", "const a = b / (c) / d;", "..............1.1.....")]
    [InlineData("typescript", "f(total! / (a / b));", ".1.........2.....21.")]
    [InlineData("typescript", "/ (a + b) / (c);", "..1.....1...1.1.")]
    [InlineData("csharp", "#region 1) Setup", "................")]
    [InlineData("csharp", "#region Setup (part one", ".......................")]
    [InlineData("c", "#error Not (yet", "...............")]
    public void ABracketInText_IsNone(string language, string code, string depths)
    {
        var editor = Editor(code + "\n()", language);
        Depths(editor, 0).Should().Be(depths);
        Depths(editor, 1).Should().Be("11", "nothing is left open over it");
    }

    /// <summary>The page around PHP's code is prose, whose brackets are text on a line of its own and on one with code.</summary>
    [Fact]
    public void ThePageAroundCode_HasNoneOfItsOwn()
    {
        var editor = Editor("<p>a) first :-(</p>\n<p>(<?= f($a) ?></p> [\n<?php g($b);", "php");
        Depths(editor, 0).Should().Be("...................");
        Depths(editor, 1).Should().Be(".........1..1.........");
        Depths(editor, 2).Should().Be(".......1..1.");
    }

    [Theory]
    [InlineData("xml", "<a b=\"(\">[1)</a>")]
    [InlineData("text", "a) first b) second :-(")]
    public void WhereABracketNestsNothing_NoneIsColoured(string language, string text) =>
        Depths(Editor(text, language), 0).Should().Be(new string('.', text.Length));

    [Fact]
    public void ALanguage_SaysWhichPairsNest()
    {
        var editor = new CodeEditorController("a<b(c)>", new Angles());
        Depths(editor, 0).Should().Be(".1....1");
    }

    /// <summary>One whose grammar colours nothing, so a bracket is found where no token is.</summary>
    private sealed class Angles : ICodeLanguage
    {
        public string Name => "Angles";
        public CodeState Tokenize(string line, CodeState state, List<CodeToken> into) => 0;
        public CodeLanguageRules Rules { get; } = new() { ColoredBrackets = [('<', '>')] };
    }

    /// <summary>A row is kept while its tokens are the list they were, so what an edit says nothing new of is the same list, with
    /// what a service said of its names or without.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALineThatSaysTheSame_HasTheSameList(bool named)
    {
        var editor = Editor("f(a);\ng(b);\nh(c);");
        if (named)
        {
            editor.SemanticTokens.Delay = TimeSpan.Zero;
            editor.SemanticTokens.Providers.Add(new Names());
            editor.SemanticTokens.Check();
            // Asked once: what is held here is the list an edit leaves, and not that of another answer.
            editor.SemanticTokens.Providers.Clear();
        }
        IReadOnlyList<CodeToken>[] Lists() =>
            [.. Enumerable.Range(0, 3).Select(line => editor.Highlighter.TokensFor(editor.Document, line, colorBrackets: true))];
        void Differ(IReadOnlyList<CodeToken>[] before, params bool[] differ) =>
            Lists().Zip(before, (now, then) => !ReferenceEquals(now, then)).Should().Equal(differ);

        var first = Lists();
        first[1].Count(token => token.Kind == CodeTokenKind.Parameter).Should().Be(named ? 1 : 0);
        Differ(first, false, false, false);

        editor.Apply(new CodeRange(new CodePosition(0, 5)), " // d");
        Differ(first, true, false, false);

        var second = Lists();
        editor.Apply(new CodeRange(new CodePosition(1, 0)), "(");
        Differ(second, false, true, true);
    }

    /// <summary>An attribute of an app's own language may hold a quote that opens nothing, and what follows it is code.</summary>
    [Theory]
    [InlineData("@a'(b(c)'", ".....1.1.")]
    [InlineData("@a'(b(c)", ".....1.1")]
    public void AQuoteAloneInAnAttribute_EndsWithIt(string code, string depths) =>
        Depths(new CodeEditorController(code, new Marks()), 0).Should().Be(depths);

    /// <summary>One whose attribute is the first four characters of a line.</summary>
    private sealed class Marks : ICodeLanguage
    {
        public string Name => "Marks";
        public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
        {
            into.Add(new CodeToken(0, 4, CodeTokenKind.Attribute));
            return 0;
        }
    }

    /// <summary>A bracket's colour is laid over the grammar's and the names', and moves nothing else of the line.</summary>
    [Fact]
    public void TheRestOfTheLine_KeepsItsColours()
    {
        const string code = "Add(total, \"a\");";
        var editor = Editor(code);
        var plain = editor.Highlighter.TokensFor(editor.Document, 0);
        var coloured = editor.Highlighter.TokensFor(editor.Document, 0, colorBrackets: true);

        CodeTokenKind? At(IReadOnlyList<CodeToken> tokens, int column) =>
            tokens.Where(token => token.Start <= column && column < token.End).Select(token => (CodeTokenKind?)token.Kind).SingleOrDefault();
        for (var column = 0; column < code.Length; column++)
            At(coloured, column).Should().Be(code[column] is '(' or ')' ? CodeTokenKind.BracketFirst : At(plain, column), $"column {column}");
        plain.Should().NotContain(token => token.Kind >= CodeTokenKind.BracketFirst && token.Kind <= CodeTokenKind.BracketUnpaired, "nobody asked for them");
    }

    /// <summary>The three are told apart and read on the code's own surface in every theme, and one that closes nothing
    /// is none of them.</summary>
    [Theory]
    [MemberData(nameof(AChangedWordReadsInEveryThemeTests.Themes), MemberType = typeof(AChangedWordReadsInEveryThemeTests))]
    public void TheColours_AreFour_AndReadOnTheCode(string name)
    {
        var theme = AChangedWordReadsInEveryThemeTests.ThemeNamed(name);
        CodeTokenKind[] kinds = [CodeTokenKind.BracketFirst, CodeTokenKind.BracketSecond, CodeTokenKind.BracketThird, CodeTokenKind.BracketUnpaired];
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
        foreach (var level in new[] { ContrastLevel.Standard, ContrastLevel.More })
        {
            kinds.Append(CodeTokenKind.Punctuation).Select(kind => theme.Code(kind).Resolve(mode, level)).Should()
                .OnlyHaveUniqueItems($"{mode}, {level}");
            foreach (var kind in kinds)
                AChangedWordReadsInEveryThemeTests.Contrast(theme.Code(kind).Resolve(mode, level),
                        CodeBlock.SurfaceFor(inverse: false, theme).Resolve(mode, level))
                    .Should().BeGreaterThanOrEqualTo(4.5, $"{kind}, {mode}, {level}");
        }
    }
}
