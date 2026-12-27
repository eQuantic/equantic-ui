using System.Diagnostics;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The colours a language service gives the names of a document (#1123), read as an editor draws them, line by line:
/// over the grammar's, moved by every edit until the next answer, and asked again once typing pauses. What is slow
/// is answered by hand, so what happens meanwhile is what is tested.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeSemanticTokensTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeSemanticTokensTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private const string Source = "void Add(int amount)\n{\n    Total = amount;\n}";

    private static CodeSemanticToken Token(int line, int from, int to, CodeTokenKind kind) =>
        new(new CodeRange(new CodePosition(line, from), new CodePosition(line, to)), kind);

    /// <summary>Answers what a function of the document says, at once, and counts the questions.</summary>
    private sealed class Service(Func<CodeDocument, IReadOnlyList<CodeSemanticToken>?> answer) : ICodeSemanticTokenProvider
    {
        public int Asked;

        public Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation)
        {
            Asked++;
            return Task.FromResult(answer(document));
        }
    }

    /// <summary>Answers each question when the test says so.</summary>
    private sealed class Slow : ICodeSemanticTokenProvider
    {
        public List<(CodeDocument Document, TaskCompletionSource<IReadOnlyList<CodeSemanticToken>?> Answer, CancellationToken Token)> Asked { get; } = [];

        public Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation)
        {
            var answer = new TaskCompletionSource<IReadOnlyList<CodeSemanticToken>?>();
            Asked.Add((document, answer, cancellation));
            return answer.Task;
        }
    }

    /// <summary>Every whole word <paramref name="word"/> of the document as a <paramref name="kind"/>.</summary>
    private static Service Naming(string word, CodeTokenKind kind) => new(document => Words(document, word, kind));

    private static List<CodeSemanticToken> Words(CodeDocument document, string word, CodeTokenKind kind) =>
        [.. new CodeEditorController(document.Text).FindAll(new CodeSearch(word) { WholeWord = true, MatchCase = true })
            .Select(range => new CodeSemanticToken(range, kind))];

    private static CodeEditorController Editor(string text = Source, params ICodeSemanticTokenProvider[] providers)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.SemanticTokens.Delay = TimeSpan.Zero;
        foreach (var provider in providers) editor.SemanticTokens.Providers.Add(provider);
        if (providers.Length > 0) editor.SemanticTokens.Check();
        return editor;
    }

    private static CodeEditorController Kept(string text, params CodeSemanticToken[] tokens)
    {
        // The answer is about the text it was asked of, so every edit after it shows what is carried.
        var slow = new Slow();
        var editor = Editor(text, slow);
        slow.Asked[0].Answer.SetResult(tokens);
        return editor;
    }

    private static string Drawn(CodeEditorController editor, int line, CodeTokenKind kind) =>
        string.Join("|", editor.Highlighter.TokensFor(editor.Document, line)
            .Where(token => token.Kind == kind).Select(token => editor.Document.Line(line).Substring(token.Start, token.Length)));

    private static void Type(CodeEditorController editor, int line, int from, int to, string text) =>
        editor.Apply(new CodeRange(new CodePosition(line, from), new CodePosition(line, to)), text);

    // ---- over the grammar --------------------------------------------------------------------------------

    [Fact]
    public void WhatTheServiceSays_IsDrawnOverTheGrammar_AndTheRestKeepsTheGrammars()
    {
        var editor = Editor(Source, Naming("amount", CodeTokenKind.Parameter));

        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("amount");
        Drawn(editor, 2, CodeTokenKind.Parameter).Should().Be("amount");
        Drawn(editor, 0, CodeTokenKind.Type).Should().Be("void|int");
        Drawn(editor, 0, CodeTokenKind.Function).Should().Be("Add");
    }

    /// <summary>The grammar takes a name with a capital for a type. A service that knows better says so, plain included.</summary>
    [Theory]
    [InlineData(CodeTokenKind.Property, "Total")]
    [InlineData(CodeTokenKind.Plain, "")]
    public void AWrongGuessOfTheGrammars_IsCorrected(CodeTokenKind kind, string property)
    {
        Drawn(Editor(), 2, CodeTokenKind.Type).Should().Be("Total");

        var editor = Editor(Source, Naming("Total", kind));

        Drawn(editor, 2, CodeTokenKind.Type).Should().BeEmpty();
        Drawn(editor, 2, CodeTokenKind.Property).Should().Be(property);
    }

    [Fact]
    public void ANameInsideAComment_IsDrawnInIt_AndTheCommentGoesOnAroundIt()
    {
        var editor = Kept("// see Invoice for it", Token(0, 7, 14, CodeTokenKind.Type));

        editor.Highlighter.TokensFor(editor.Document, 0).Should().Equal(
            new CodeToken(0, 7, CodeTokenKind.Comment), new CodeToken(7, 7, CodeTokenKind.Type), new CodeToken(14, 7, CodeTokenKind.Comment));
    }

    [Fact]
    public void AnswersOutOfOrder_OverEachOther_AndOutsideTheText_LeaveOneColourForEachPlace()
    {
        var editor = Kept("alpha beta\ngamma",
            Token(1, 0, 90, CodeTokenKind.Function),
            Token(0, 6, 10, CodeTokenKind.Parameter),
            Token(0, 8, 10, CodeTokenKind.Constant),
            Token(0, 0, 5, CodeTokenKind.Property),
            Token(0, 0, 9, CodeTokenKind.String),
            Token(0, 3, 3, CodeTokenKind.String),
            Token(7, 0, 4, CodeTokenKind.String));

        editor.Highlighter.TokensFor(editor.Document, 0).Should().Equal(
            new CodeToken(0, 5, CodeTokenKind.Property), new CodeToken(6, 4, CodeTokenKind.Parameter));
        editor.Highlighter.TokensFor(editor.Document, 1).Should().Equal(new CodeToken(0, 5, CodeTokenKind.Function));
    }

    [Fact]
    public void ATokenOverLines_ColoursEach()
    {
        var editor = Kept("one\n\ntwo three",
            new CodeSemanticToken(new CodeRange(new CodePosition(0, 1), new CodePosition(2, 3)), CodeTokenKind.String));

        Drawn(editor, 0, CodeTokenKind.String).Should().Be("ne");
        Drawn(editor, 1, CodeTokenKind.String).Should().BeEmpty();
        Drawn(editor, 2, CodeTokenKind.String).Should().Be("two");
    }

    /// <summary>The one that starts first is drawn on every line it is over, wherever on one of them the other starts.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ATokenOverLines_KeepsItsLineFromOneThatStartsOnIt(int at)
    {
        var over = new CodeSemanticToken(new CodeRange(new CodePosition(0, 1), new CodePosition(2, 3)), CodeTokenKind.String);
        var editor = Kept("one\nname and more\nthree", Token(1, at, at + 4, CodeTokenKind.Parameter), over);

        Drawn(editor, 1, CodeTokenKind.String).Should().Be("name and more");
        Drawn(editor, 1, CodeTokenKind.Parameter).Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void ALineOutsideTheDocument_HasNoColours(int line)
    {
        var editor = Kept("name", Token(0, 0, 4, CodeTokenKind.Parameter));

        editor.Highlighter.TokensFor(editor.Document, line).Should().BeEmpty();
    }

    /// <summary>A completion asks whether it is typed in a comment, which is how the text reads and not how it is
    /// drawn.</summary>
    [Fact]
    public void ANameColouredInsideAComment_IsStillInTheComment()
    {
        var editor = Kept("// see Invoice", Token(0, 7, 14, CodeTokenKind.Type));
        editor.Completion.Providers.Clear();
        editor.Completion.Providers.Add(new Always());
        editor.Selection = new CodeRange(new CodePosition(0, 14));

        editor.HandleText("s");

        editor.Completion.IsOpen.Should().BeFalse();
    }

    private sealed class Always : ICodeCompletionProvider
    {
        public IReadOnlyList<char> TriggerCharacters => [];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation) =>
            Task.FromResult(new CodeCompletionList([new CodeCompletionItem("Invoices")]));
    }

    // ---- through the edits -------------------------------------------------------------------------------

    /// <summary>A name keeps its colour as it is typed, wherever in it, and what is no part of a name has none.</summary>
    [Theory]
    [InlineData(4, 4, "x", "xname")]
    [InlineData(6, 6, "x", "naxme")]
    [InlineData(8, 8, "x", "namex")]
    [InlineData(5, 7, "o", "noe")]
    [InlineData(4, 8, "title", "title")]
    [InlineData(2, 5, "z", "zame")]
    [InlineData(7, 10, "z", "namz")]
    [InlineData(5, 7, "", "ne")]
    [InlineData(4, 8, "", "")]
    [InlineData(3, 9, "", "")]
    [InlineData(6, 6, ".", "na|me")]
    [InlineData(8, 8, ".", "name")]
    [InlineData(4, 4, ".", "name")]
    [InlineData(0, 0, "xyz", "name")]
    [InlineData(6, 6, "\n", "na")]
    [InlineData(12, 12, "z", "name")]
    public void AnEditMovesTheColours_WithTheText(int from, int to, string text, string drawn)
    {
        // The line is "int name = 0" with `name` at 4 to 8.
        var editor = Kept("int name = 0;", Token(0, 4, 8, CodeTokenKind.Parameter));

        Type(editor, 0, from, to, text);

        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be(drawn);
    }

    /// <summary>What a service says of a bracket or a string is not what is typed beside it, and a word typed in a string
    /// is part of it.</summary>
    [Theory]
    [InlineData(4, 4, "amount", CodeTokenKind.Punctuation, "(|)")]
    [InlineData(4, 4, "amount", CodeTokenKind.Function, "Add")]
    [InlineData(3, 3, "s", CodeTokenKind.Function, "Adds")]
    [InlineData(3, 4, "s", CodeTokenKind.Function, "Adds")]
    [InlineData(4, 5, "s", CodeTokenKind.Punctuation, "(")]
    [InlineData(3, 4, "", CodeTokenKind.Punctuation, ")")]
    [InlineData(12, 12, "x", CodeTokenKind.String, "\"text\"")]
    [InlineData(6, 6, "x", CodeTokenKind.String, "\"text\"")]
    [InlineData(9, 9, "x", CodeTokenKind.String, "\"texxt\"")]
    public void ANameTypedBesideAMark_IsNoPartOfIt(int from, int to, string text, CodeTokenKind kind, string drawn)
    {
        // The service alone colours: a plain text has no grammar.
        var slow = new Slow();
        var editor = new CodeEditorController("Add() \"text\"", CodeLanguages.PlainText);
        editor.SemanticTokens.Providers.Add(slow);
        editor.SemanticTokens.Check();
        slow.Asked[0].Answer.SetResult([Token(0, 0, 3, CodeTokenKind.Function), Token(0, 3, 4, CodeTokenKind.Punctuation),
            Token(0, 4, 5, CodeTokenKind.Punctuation), Token(0, 6, 12, CodeTokenKind.String)]);

        Type(editor, 0, from, to, text);

        Drawn(editor, 0, kind).Should().Be(drawn);
    }

    [Fact]
    public void TwoNamesThatTouch_AreNotMadeOne()
    {
        var editor = Kept("ab cd", Token(0, 0, 2, CodeTokenKind.Parameter), Token(0, 3, 5, CodeTokenKind.Function));

        Type(editor, 0, 2, 3, "");
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("ab");
        Drawn(editor, 0, CodeTokenKind.Function).Should().Be("cd");

        Type(editor, 0, 2, 2, "x");
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("abx");
        Drawn(editor, 0, CodeTokenKind.Function).Should().Be("cd");
    }

    [Fact]
    public void LinesPutInAndTakenOut_MoveTheLinesUnderThem()
    {
        var editor = Kept("a\nname = 1;\nother = 2;", Token(1, 0, 4, CodeTokenKind.Parameter), Token(2, 0, 5, CodeTokenKind.Constant));

        editor.Apply(new CodeRange(new CodePosition(1, 2)), "\n\nxx");
        editor.Document.Text.Should().Be("a\nna\n\nxxme = 1;\nother = 2;");
        Enumerable.Range(0, 5).Select(line => Drawn(editor, line, CodeTokenKind.Parameter)).Should().Equal("", "na", "", "me", "");
        Drawn(editor, 4, CodeTokenKind.Constant).Should().Be("other");

        editor.Undo();
        Drawn(editor, 2, CodeTokenKind.Constant).Should().Be("other");

        editor.Apply(new CodeRange(new CodePosition(0, 1), new CodePosition(2, 2)), "");
        editor.Document.Text.Should().Be("aher = 2;");
        Drawn(editor, 0, CodeTokenKind.Constant).Should().Be("her");
    }

    /// <summary>A rename writes each place over whole, and none of them loses its colour meanwhile.</summary>
    [Fact]
    public void EveryCaretsEdit_IsFollowed()
    {
        var slow = new Slow();
        var editor = Editor(Source, slow);
        slow.Asked[0].Answer.SetResult(Words(editor.Document, "amount", CodeTokenKind.Parameter));
        editor.Selections = [.. editor.FindAll(new CodeSearch("amount"))];

        editor.Insert("value");

        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("value");
        Drawn(editor, 2, CodeTokenKind.Parameter).Should().Be("value");
    }

    // ---- when it is asked --------------------------------------------------------------------------------

    [Fact]
    public async Task TypingAsksOnce_AboutTheTextItLeft()
    {
        var service = Naming("amount", CodeTokenKind.Parameter);
        var editor = Editor(Source, service);
        var ui = new HeldUiThread();
        UiDispatcher.Current = ui;
        editor.SemanticTokens.Delay = TimeSpan.FromMilliseconds(40);
        var asked = service.Asked;

        editor.Selection = new CodeRange(new CodePosition(3, 1));
        foreach (var c in " amount") editor.HandleText(c.ToString());
        service.Asked.Should().Be(asked);

        await ui.RunUntil(() => service.Asked > asked);
        await ui.RunFor(editor.SemanticTokens.Delay);
        service.Asked.Should().Be(asked + 1);
        Drawn(editor, 3, CodeTokenKind.Parameter).Should().Be("amount");
    }

    [Fact]
    public async Task ServicesTakenOutWhileAnEditWaits_TakeTheirColours_AndNothingFails()
    {
        var editor = Editor(Source, Naming("amount", CodeTokenKind.Parameter));
        var failures = new List<Exception>();
        editor.SemanticTokens.Failed += failures.Add;
        var changed = false;
        editor.SemanticTokens.Changed += () => changed = true;
        var ui = new HeldUiThread();
        UiDispatcher.Current = ui;
        editor.SemanticTokens.Delay = TimeSpan.FromMilliseconds(20);

        Type(editor, 2, 4, 4, " ");
        editor.SemanticTokens.Providers.Clear();
        await ui.RunUntil(() => changed);

        Drawn(editor, 2, CodeTokenKind.Parameter).Should().BeEmpty("nobody says what it means any more");
        failures.Should().BeEmpty();
    }

    /// <summary>The answer is about the text before the edits, and it lands where that text went.</summary>
    [Fact]
    public void AnAnswerToATextEditedSince_IsMovedThroughTheEdits_AndAskedAgain()
    {
        var slow = new Slow();
        var editor = Editor(Source, slow);

        Type(editor, 0, 0, 0, "public ");
        Type(editor, 2, 0, 0, "\n");
        slow.Asked.Should().HaveCount(1, "one question at a time");
        slow.Asked[0].Answer.SetResult(Words(slow.Asked[0].Document, "amount", CodeTokenKind.Parameter));

        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("amount");
        Drawn(editor, 3, CodeTokenKind.Parameter).Should().Be("amount");
        slow.Asked.Should().HaveCount(2);
        slow.Asked[1].Document.Should().BeSameAs(editor.Document);
        slow.Asked[0].Token.IsCancellationRequested.Should().BeFalse();

        slow.Asked[1].Answer.SetResult([]);
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().BeEmpty();
        slow.Asked.Should().HaveCount(2, "nothing was edited since");
    }

    [Fact]
    public void AnotherDocument_DropsTheColoursAndTheQuestion_AndIsAskedAbout()
    {
        var slow = new Slow();
        var editor = Editor(Source, slow);
        slow.Asked[0].Answer.SetResult([Token(0, 0, 4, CodeTokenKind.Constant)]);
        Type(editor, 3, 1, 1, " ");

        editor.Document = CodeDocument.FromText("name other");

        Drawn(editor, 0, CodeTokenKind.Constant).Should().BeEmpty();
        slow.Asked[1].Token.IsCancellationRequested.Should().BeTrue();
        slow.Asked[1].Answer.SetResult([Token(0, 0, 4, CodeTokenKind.Constant)]);
        Drawn(editor, 0, CodeTokenKind.Constant).Should().BeEmpty();
        slow.Asked[2].Answer.SetResult([Token(0, 5, 10, CodeTokenKind.Constant)]);
        Drawn(editor, 0, CodeTokenKind.Constant).Should().Be("other");
    }

    /// <summary>An app that hears of the colours, asks again and edits at once: the edit is the new question's.</summary>
    [Fact]
    public void AnEditMadeWhileTheColoursAreHeard_MovesTheAnswerItWasMadeAhead()
    {
        var slow = new Slow();
        var editor = Editor("name", slow);
        var heard = false;
        editor.SemanticTokens.Changed += () =>
        {
            if (heard) return;
            heard = true;
            editor.SemanticTokens.Check();
            Type(editor, 0, 0, 0, "\n");
        };

        slow.Asked[0].Answer.SetResult([Token(0, 0, 4, CodeTokenKind.Parameter)]);
        slow.Asked[1].Answer.SetResult([Token(0, 0, 4, CodeTokenKind.Constant)]);

        Drawn(editor, 1, CodeTokenKind.Constant).Should().Be("name");
        slow.Asked.Should().HaveCount(3, "the text was edited since");
    }

    [Fact]
    public void AnotherLanguage_DropsTheColours_AndIsAskedAbout()
    {
        var slow = new Slow();
        var editor = Editor("name other", slow);
        slow.Asked[0].Answer.SetResult([Token(0, 0, 4, CodeTokenKind.Constant)]);

        editor.Highlighter.UseLanguage(CodeLanguages.PlainText);

        editor.Highlighter.TokensFor(editor.Document, 0).Should().NotContain(token => token.Kind == CodeTokenKind.Constant);
        slow.Asked[1].Answer.SetResult([Token(0, 5, 10, CodeTokenKind.Property)]);
        Drawn(editor, 0, CodeTokenKind.Property).Should().Be("other");
    }

    [Fact]
    public void WithNoProvider_NothingIsAsked_AndTheOnesTakenOutTakeTheirColours()
    {
        var editor = Editor(Source, Naming("amount", CodeTokenKind.Parameter));
        var changes = 0;
        editor.SemanticTokens.Changed += () => changes++;

        editor.SemanticTokens.Providers.Clear();
        editor.SemanticTokens.Check();
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().BeEmpty();
        changes.Should().Be(1);

        editor.Insert("x");
        editor.SemanticTokens.Check();
        changes.Should().Be(1);
    }

    // ---- who answers -------------------------------------------------------------------------------------

    [Fact]
    public void TheFirstThatAnswersIsTaken_NullPassesOn_AndEveryNullLeavesTheGrammars()
    {
        var known = Naming("amount", CodeTokenKind.Parameter);
        var last = Naming("amount", CodeTokenKind.Constant);
        var editor = Editor(Source, new Service(_ => null), known, last);
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("amount");
        last.Asked.Should().Be(0);

        editor.SemanticTokens.Providers.Clear();
        editor.SemanticTokens.Providers.Add(new Service(_ => null));
        editor.SemanticTokens.Check();
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().BeEmpty();
    }

    [Fact]
    public void AServiceThatFails_IsReported_TheNextIsAsked_AndTheColoursStayWhenNoneAnswers()
    {
        var broken = false;
        var service = new Service(document => broken ? throw new InvalidOperationException("gone") : Words(document, "amount", CodeTokenKind.Parameter));
        var editor = Editor(Source, service, new Service(_ => null));
        var failures = new List<Exception>();
        editor.SemanticTokens.Failed += failures.Add;
        broken = true;

        Type(editor, 3, 1, 1, " ");

        failures.Should().ContainSingle().Which.Message.Should().Be("gone");
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().Be("amount");
    }

    /// <summary>A service swapped while it is asked may end on an error of its own, which is nothing the new one
    /// said.</summary>
    [Fact]
    public void AServiceThatFailsOnceItWasSwapped_LeavesTheNewOnesAnswerAlone()
    {
        var old = new Slow();
        var editor = Editor(Source, old);
        old.Asked[0].Answer.SetResult(Words(editor.Document, "amount", CodeTokenKind.Parameter));
        editor.SemanticTokens.Check();
        var failures = new List<Exception>();
        editor.SemanticTokens.Failed += failures.Add;
        var swapped = new Slow();
        editor.SemanticTokens.Providers[0] = swapped;
        editor.SemanticTokens.Check();

        old.Asked[1].Answer.SetException(new ObjectDisposedException("the service"));
        swapped.Asked[0].Answer.SetResult(null);

        failures.Should().ContainSingle();
        Drawn(editor, 0, CodeTokenKind.Parameter).Should().BeEmpty("the new service says the document is not its own");
    }

    // ---- a long file -------------------------------------------------------------------------------------

    /// <summary>A file of 50,000 lines and 150,000 names. A key costs a line, and ten thousand lines pasted at its top a
    /// pass over the list that holds them.</summary>
    [Fact]
    public void ALongFile_IsLaidOnceAndMovedByTheLine()
    {
        const int lines = 50_000;
        var text = string.Join("\n", Enumerable.Range(0, lines).Select(i => $"call{i}(first, second);"));
        var tokens = Enumerable.Range(0, lines).SelectMany(i => new[]
        {
            Token(i, 0, 4, CodeTokenKind.Function), Token(i, 10, 15, CodeTokenKind.Parameter), Token(i, 17, 22, CodeTokenKind.Parameter),
        }).ToArray();
        var clock = Stopwatch.StartNew();
        var editor = Kept(text, tokens);
        editor.Folding.Enabled = false;
        for (var i = 0; i < 500; i++) Type(editor, 100, 0, 0, "x");
        Type(editor, 0, 0, 0, string.Join("\n", Enumerable.Repeat("pasted", 10_000)) + "\n");

        clock.ElapsedMilliseconds.Should().BeLessThan(5_000);
        Drawn(editor, 10_100, CodeTokenKind.Function).Should().StartWith("xxx").And.EndWith("call|100", "the grammar has the rest of the name");
    }
}
