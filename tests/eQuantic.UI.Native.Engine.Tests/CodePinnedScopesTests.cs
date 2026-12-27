using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Which lines an editor pins over the top of its view (#1126): the ones that open the scopes the view starts inside, from
/// what the document declares. On a grid of cells 10 by 20 and a view of 20 lines, so a scroll reads in lines.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodePinnedScopesTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodePinnedScopesTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>A type at line 2 whose name is on line 3, under an attribute. Its method goes from line 5 to 14 and another
    /// from 16 to 25, and in the first one a local function goes from 8 to 11.</summary>
    private static readonly string Source = string.Join("\n", Enumerable.Range(0, 60).Select(line => line switch
    {
        2 => "[Kept]", 3 => "class A {", 5 => "  void F() {", 8 => "    int G() {", 11 => "    }", 14 => "  }",
        16 => "  void H() {", 25 => "  }", 40 => "}", _ => "  x",
    }));

    private static CodeSymbol Symbol(string name, int first, int last, int named, params CodeSymbol[] children) =>
        new(name, CodeSymbolKind.Method,
            new CodeRange(new CodePosition(first, 0), new CodePosition(last, 5)),
            new CodeRange(new CodePosition(named, 2), new CodePosition(named, 4))) { Children = children };

    private static CodeSymbol[] Outline =>
        [Symbol("A", 2, 40, 3, Symbol("F", 5, 14, 5, Symbol("G", 8, 11, 8)), Symbol("H", 16, 25, 16))];

    /// <summary>Answers what it holds, at once, or when the test says so, and counts the questions.</summary>
    private sealed class Declares(params CodeSymbol[] symbols) : ICodeSymbolProvider
    {
        public IReadOnlyList<CodeSymbol> Symbols { get; set; } = symbols;
        public Exception? Error { get; set; }
        public bool Waits { get; init; }
        public List<(TaskCompletionSource<IReadOnlyList<CodeSymbol>> Answer, CancellationToken Token)> Asked { get; } = [];

        public Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation)
        {
            var answer = new TaskCompletionSource<IReadOnlyList<CodeSymbol>>();
            Asked.Add((answer, cancellation));
            if (Error is { } error) answer.SetException(error);
            else if (!Waits) answer.SetResult(Symbols);
            return answer.Task;
        }
    }

    private static CodeEditorController Editor(ICodeSymbolProvider? provider = null, string? text = null, float lines = 20)
    {
        var editor = new CodeEditorController(text ?? Source, CodeLanguages.CSharp)
        {
            Grid = new CodeGrid(Point.Zero, new Size(10, 20)), View = new Rect(0, 0, 400, lines * 20),
        };
        editor.PinnedScopes.Delay = TimeSpan.Zero;
        editor.Symbols.Providers.Add(provider ?? new Declares(Outline));
        editor.PinnedScopes.Enabled = true;
        return editor;
    }

    /// <summary>What is pinned with the view <paramref name="lines"/> down, as the line and how many lines down it stands.</summary>
    private static string Pinned(CodeEditorController editor, float lines)
    {
        editor.View = editor.View with { Y = lines * 20 + editor.Grid.Origin.Y };
        return string.Join(" ", editor.PinnedScopes.Lines.Select(line => FormattableString.Invariant($"{line.Line}@{line.Top / 20:0.##}")));
    }

    // ---- which lines ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, "", "nothing is above the view")]
    [InlineData(3, "", "the class's line is the first one there")]
    [InlineData(3.1f, "3@0", "part of it went up")]
    [InlineData(4, "3@0", "the method's line shows right under it")]
    [InlineData(4.5f, "3@0 5@1", "it would go under the class's")]
    [InlineData(6, "3@0 5@1", "the function's line shows right under them")]
    [InlineData(6.1f, "3@0 5@1 8@2", null)]
    [InlineData(9, "3@0 5@1 8@2", "the function's last line shows right under its first")]
    [InlineData(9.5f, "3@0 5@1 8@1.5", "its end pushes it up")]
    [InlineData(10, "3@0 5@1", "it is over")]
    [InlineData(13.25f, "3@0 5@0.75", "the method's end does the same")]
    [InlineData(14, "3@0", null)]
    [InlineData(15.5f, "3@0 16@1", "the next one takes its place")]
    [InlineData(24.75f, "3@0 16@0.25", null)]
    [InlineData(30, "3@0", null)]
    [InlineData(40.5f, "3@-0.5", "the class's own end pushes it out of the view")]
    [InlineData(41, "", null)]
    public void TheLinesOfTheScopesTheViewStartsIn_ArePinned_UntilTheirEndsPushThemAway(float lines, string pinned, string? because)
    {
        Pinned(Editor(), lines).Should().Be(pinned, because ?? "");
    }

    [Fact]
    public void TheOriginOfTheGrid_IsNoLine()
    {
        var editor = Editor();
        editor.Grid = new CodeGrid(new Point(12, 12), new Size(10, 20));

        Pinned(editor, 3).Should().BeEmpty();
        Pinned(editor, 4.5f).Should().Be("3@0 5@1");
    }

    [Fact]
    public void AScopeWithNothingBetweenItsFirstLineAndItsLast_IsNotPinned()
    {
        var editor = Editor(new Declares(Symbol("Two", 3, 4, 3), Symbol("Three", 10, 12, 10), Symbol("One", 20, 20, 20)));

        Pinned(editor, 3.5f).Should().BeEmpty();
        Pinned(editor, 10.5f).Should().Be("10@0");
        Pinned(editor, 20.5f).Should().BeEmpty();
    }

    [Fact]
    public void AnEndBeforeALinesFirstCharacter_IsTheEndOfTheLineBefore()
    {
        var symbol = Symbol("F", 5, 9, 5) with { Range = new CodeRange(new CodePosition(5, 0), new CodePosition(9, 0)) };

        Pinned(Editor(new Declares(symbol)), 7.5f).Should().Be("5@0");
        Pinned(Editor(new Declares(symbol)), 8.5f).Should().Be("5@-0.5");
        Pinned(Editor(new Declares(symbol)), 9).Should().BeEmpty();
    }

    [Fact]
    public void AFlatAnswer_AndTwoOfPartsOfOneTree_PinWhatTheTreeDoes()
    {
        var flat = new Declares(Symbol("H", 16, 25, 16), Symbol("G", 8, 11, 8), Symbol("A", 2, 40, 3), Symbol("F", 5, 14, 5));
        var parts = Editor(new Declares(Symbol("A", 2, 40, 3)));
        parts.Symbols.Providers.Add(new Declares(Symbol("F", 5, 14, 5, Symbol("G", 8, 11, 8))));
        parts.PinnedScopes.Check();

        Pinned(Editor(flat), 7).Should().Be("3@0 5@1 8@2");
        Pinned(Editor(flat), 17).Should().Be("3@0 16@1");
        Pinned(parts, 7).Should().Be("3@0 5@1 8@2");
    }

    [Fact]
    public void ScopesThatStartOnOneLine_AreOneLine()
    {
        var editor = Editor(new Declares(Symbol("N", 3, 30, 3, Symbol("A", 3, 30, 3, Symbol("F", 5, 14, 5)))));

        Pinned(editor, 7).Should().Be("3@0 5@1");
    }

    [Fact]
    public void OfTwoThatStartOnOneLine_TheWiderOneIsPinned_WhicheverWasSaidFirst()
    {
        var editor = Editor(new Declares(Symbol("F", 3, 10, 3), Symbol("A", 3, 40, 3)));

        Pinned(editor, 10.5f).Should().Be("3@0", "the end of the narrower one pushes nothing away");
    }

    [Fact]
    public void AsManyAsMostArePinned_TheOuterOnes_AndNoMoreThanAQuarterOfTheView()
    {
        Pinned(Editor(lines: 10), 7).Should().Be("3@0 5@1 8@2", "a quarter of ten lines is three, rounded");
        Pinned(Editor(lines: 8), 7).Should().Be("3@0 5@1");
        Pinned(Editor(lines: 4), 7).Should().Be("3@0");
        Pinned(Editor(lines: 1), 7).Should().BeEmpty();

        var editor = Editor();
        editor.PinnedScopes.Most = 2;
        Pinned(editor, 7).Should().Be("3@0 5@1");
        editor.PinnedScopes.Most = 0;
        Pinned(editor, 7).Should().BeEmpty();
        editor.PinnedScopes.Most = -1;
        Pinned(editor, 7).Should().BeEmpty();
    }

    [Fact]
    public void BeforeTheViewsHeightIsKnown_NothingIsPinned_AndNothingIsCovered()
    {
        var editor = Editor(lines: 0);

        Pinned(editor, 7).Should().BeEmpty();
        editor.PinnedScopes.HeightOver(9).Should().Be(0);
    }

    [Fact]
    public void WhatIsFolded_CountsNoLines_AndPinsNone()
    {
        var editor = Editor();
        editor.Folding.Providers.Add(new Folds(new CodeFold(5, 14), new CodeFold(16, 25)));
        editor.Folding.Check();
        editor.Folding.Toggle(5);

        // Nine lines fewer: the second method's is the seventh row.
        Pinned(editor, 5.5f).Should().Be("3@0", "a folded method shows nothing of itself under its line");
        Pinned(editor, 6.5f).Should().Be("3@0 16@1");

        editor.Folding.Toggle(16);
        Pinned(editor, 6.5f).Should().Be("3@0");
    }

    [Fact]
    public void AFunctionInsideAFoldedMethod_IsNotPinned_NorIsTheLineItIsHiddenOn()
    {
        var editor = Editor(new Declares(Symbol("G", 8, 40, 8)));
        editor.Folding.Providers.Add(new Folds(new CodeFold(5, 14)));
        editor.Folding.Check();
        Pinned(editor, 20).Should().Be("8@0");

        editor.Folding.Toggle(5);
        Pinned(editor, 20).Should().BeEmpty();
    }

    private sealed class Folds(params CodeFold[] folds) : ICodeFoldProvider
    {
        public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeFold>>(folds);
    }

    // ---- the room over a line ------------------------------------------------------------------------------

    [Theory]
    [InlineData(1, 0)]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 3)]
    [InlineData(11, 3)]
    [InlineData(12, 2)]
    [InlineData(14, 2)]
    [InlineData(15, 1)]
    [InlineData(16, 1)]
    [InlineData(20, 2)]
    [InlineData(40, 1)]
    [InlineData(41, 0)]
    public void TheRoomOverALine_IsTheScopesItIsIn_AndLeavesItRightUnderWhatIsPinned(int line, int scopes)
    {
        var editor = Editor();

        editor.PinnedScopes.HeightOver(line).Should().Be(scopes * 20);

        // Brought there, the line shows whole.
        Pinned(editor, line - scopes);
        editor.PinnedScopes.Lines.Select(pinned => pinned.Top + 20).DefaultIfEmpty(0).Max().Should().BeLessThanOrEqualTo(scopes * 20);
    }

    [Fact]
    public void ACaretUnderThePinnedLines_IsNotInView()
    {
        var editor = Editor();
        // Line 9 is the third one there, under three pinned.
        Pinned(editor, 7).Should().Be("3@0 5@1 8@2");
        var requests = editor.VerticalScroll;

        editor.RevealInCenterIfOutsideView(new CodePosition(10, 0));
        editor.VerticalScroll.Should().Be(requests, "the line right under them shows");

        editor.RevealInCenterIfOutsideView(new CodePosition(9, 0));
        editor.VerticalScroll.Should().NotBe(requests);
    }

    [Fact]
    public void ALineBroughtNearTheTop_IsUnderAsManyLinesAsArePinnedOverIt()
    {
        // Ten scopes one inside the other, more than the lines usually left over a line brought there.
        var nested = Symbol("S9", 9, 50, 9);
        for (var line = 8; line >= 0; line--) nested = Symbol($"S{line}", line, 50, line, nested);
        var editor = Editor(new Declares(nested), lines: 40);
        editor.PinnedScopes.Most = 10;
        Pinned(editor, 40);

        editor.RevealNearTopIfOutsideView(new CodePosition(20, 0));

        editor.VerticalScroll!.Offset.Should().Be((20 - 10) * 20);
    }

    // ---- a press on one ------------------------------------------------------------------------------------

    [Fact]
    public void GoingToAPinnedLine_PutsTheCaretAtItsName_AndTheLineWhereItWasPinned()
    {
        var editor = Editor();
        editor.Selection = new CodeRange(new CodePosition(30, 1));
        Pinned(editor, 7);
        var keyboard = TestKeyboard.On(editor.FocusNode);
        keyboard.Leaves();

        editor.PinnedScopes.GoTo(8).Should().BeTrue();

        editor.Selection.Should().Be(new CodeRange(new CodePosition(8, 2)));
        editor.VerticalScroll!.Offset.Should().Be((8 - 2) * 20, "under the two around it");
        keyboard.AskedFor().Should().BeSameAs(editor.FocusNode);
        editor.JumpList.Back().Should().BeTrue();
        editor.Caret.Should().Be(new CodePosition(30, 1));
    }

    [Fact]
    public void GoingToOneNearTheCaret_IsAJumpToo()
    {
        var editor = Editor();
        editor.Selection = new CodeRange(new CodePosition(10, 3));
        Pinned(editor, 7);

        editor.PinnedScopes.GoTo(8).Should().BeTrue();

        editor.JumpList.Back().Should().BeTrue();
        editor.Caret.Should().Be(new CodePosition(10, 3));
    }

    [Fact]
    public void GoingToTheFirstLine_ScrollsNoFurtherThanTheTop_AndToALineThatStartsNone_DoesNothing()
    {
        var editor = Editor(new Declares(Symbol("A", 0, 40, 0)));
        Pinned(editor, 7).Should().Be("0@0");

        editor.PinnedScopes.GoTo(4).Should().BeFalse();
        editor.Caret.Should().Be(CodePosition.Start);
        editor.VerticalScroll.Should().BeNull();
        editor.PinnedScopes.GoTo(0).Should().BeTrue();
        editor.VerticalScroll!.Offset.Should().Be(0);
    }

    // ---- the questions -------------------------------------------------------------------------------------

    [Fact]
    public void NothingIsAsked_WhileItIsOff_AndTurningItOffForgets()
    {
        var provider = new Declares(Outline);
        var editor = new CodeEditorController(Source, CodeLanguages.CSharp)
        {
            Grid = new CodeGrid(Point.Zero, new Size(10, 20)), View = new Rect(0, 0, 400, 400),
        };
        editor.PinnedScopes.Delay = TimeSpan.Zero;
        editor.Symbols.Providers.Add(provider);
        editor.PinnedScopes.Check();
        editor.Insert("y");
        provider.Asked.Should().BeEmpty();

        editor.PinnedScopes.Enabled = true;
        provider.Asked.Should().HaveCount(1);
        Pinned(editor, 7).Should().NotBeEmpty();

        var changed = 0;
        editor.PinnedScopes.Changed += () => changed++;
        editor.PinnedScopes.Enabled = false;
        Pinned(editor, 7).Should().BeEmpty();
        changed.Should().Be(1);
    }

    [Fact]
    public void AnEdit_MovesThem_AndTheAnswerAboutTheTextBefore_IsDropped()
    {
        var provider = new Declares { Waits = true };
        var editor = Editor(provider);
        provider.Asked[0].Answer.SetResult(Outline);
        Pinned(editor, 7).Should().Be("3@0 5@1 8@2");

        editor.Selection = new CodeRange(CodePosition.Start);
        editor.Insert("// a\n// b\n");
        Pinned(editor, 9).Should().Be("5@0 7@1 10@2", "two lines came in over them");
        provider.Asked.Should().HaveCount(2);

        editor.Insert("// c\n");
        provider.Asked[1].Token.IsCancellationRequested.Should().BeTrue();
        provider.Asked[1].Answer.SetResult([]);
        Pinned(editor, 10).Should().Be("6@0 8@1 11@2");

        var changed = 0;
        editor.PinnedScopes.Changed += () => changed++;
        provider.Asked[2].Answer.SetResult([Symbol("A", 6, 43, 6)]);
        Pinned(editor, 10).Should().Be("6@0");
        changed.Should().Be(1);
    }

    [Fact]
    public void AnEdit_WaitsForTheTypingToStop_AndAnotherDocumentDoesNot()
    {
        var provider = new Declares(Outline);
        var editor = Editor(provider);
        editor.PinnedScopes.Delay = TimeSpan.FromHours(1);

        editor.Insert("y");
        provider.Asked.Should().HaveCount(1);
        editor.Document = CodeDocument.FromText(Source);
        provider.Asked.Should().HaveCount(2);

        // And nothing is left waiting.
        editor.Insert("y");
        editor.PinnedScopes.Enabled = false;
    }

    [Fact]
    public void AnAnswerThatComesOnceItsProviderIsGone_OrOnceItIsOff_PinsNothing()
    {
        var provider = new Declares { Waits = true };
        var gone = Editor(provider);
        gone.Symbols.Providers.Clear();
        gone.PinnedScopes.Check();
        provider.Asked[0].Answer.SetResult(Outline);
        Pinned(gone, 7).Should().BeEmpty();

        var late = new Declares { Waits = true };
        var off = Editor(late);
        off.PinnedScopes.Enabled = false;
        late.Asked[0].Answer.SetResult(Outline);
        Pinned(off, 7).Should().BeEmpty();
    }

    [Fact]
    public void AnswersThatSayTheSame_ChangeNothing()
    {
        var editor = Editor();
        var changed = 0;
        editor.PinnedScopes.Changed += () => changed++;

        editor.PinnedScopes.Check();

        changed.Should().Be(0);
    }

    [Fact]
    public void AScopeWhoseLinesAreDeleted_IsNotPinned()
    {
        var provider = new Declares { Waits = true };
        var editor = Editor(provider);
        provider.Asked[0].Answer.SetResult(Outline);

        editor.Selection = new CodeRange(new CodePosition(4, 0), new CodePosition(15, 0));
        editor.Insert("");

        Pinned(editor, 6).Should().Be("3@0 5@1", "the second method follows the class's line now");
    }

    /// <summary>A stretch written anew in one edit, as a paste over it is and a replace of thousands of matches: carried,
    /// every scope that began in it would begin where the stretch does, on a line that opens none.</summary>
    [Fact]
    public void AScopeWhoseNameWasReplaced_IsNotPinned_AndTheOneAroundItIs()
    {
        var provider = new Declares { Waits = true };
        var editor = Editor(provider);
        provider.Asked[0].Answer.SetResult(Outline);

        editor.Selection = new CodeRange(new CodePosition(4, 1), new CodePosition(20, 1));
        editor.Insert(string.Join("\n", Enumerable.Repeat("  y", 30)));
        Pinned(editor, 10).Should().Be("3@0");

        // One whose name is written over is still the scope it was.
        provider.Asked[^1].Answer.SetResult(Outline);
        editor.Selection = new CodeRange(new CodePosition(5, 2), new CodePosition(5, 4));
        editor.Insert("Renamed");
        Pinned(editor, 6).Should().Be("3@0 5@1");
    }

    [Fact]
    public void AnotherDocument_HasNoneOfTheOtherOnes_AndIsAskedAbout()
    {
        var provider = new Declares { Waits = true };
        var editor = Editor(provider);
        provider.Asked[0].Answer.SetResult(Outline);

        editor.Document = CodeDocument.FromText(Source);
        Pinned(editor, 7).Should().BeEmpty();
        provider.Asked.Should().HaveCount(2);

        provider.Asked[1].Answer.SetResult(Outline);
        Pinned(editor, 7).Should().Be("3@0 5@1 8@2");
    }

    [Fact]
    public void AProviderThatThrows_IsHeard_AndLeavesWhatThereWas()
    {
        var provider = new Declares(Outline);
        var editor = Editor(provider);
        var failures = new List<Exception>();
        editor.Symbols.Failed += failures.Add;

        provider.Error = new InvalidOperationException("no");
        editor.PinnedScopes.Check();
        failures.Should().ContainSingle().Which.Should().Be(provider.Error);
        Pinned(editor, 7).Should().Be("3@0 5@1 8@2");

        provider.Error = null;
        provider.Symbols = [];
        editor.PinnedScopes.Check();
        Pinned(editor, 7).Should().BeEmpty();
    }

    [Fact]
    public void WhenOneOfTwoThrows_TheOthersAnswerIsTaken()
    {
        var editor = Editor(new Declares { Error = new InvalidOperationException("no") });
        Pinned(editor, 7).Should().BeEmpty();

        editor.Symbols.Providers.Add(new Declares(Outline));
        editor.PinnedScopes.Check();

        Pinned(editor, 7).Should().Be("3@0 5@1 8@2");
    }

    [Fact]
    public void WithNoProvider_NothingIsPinned()
    {
        var editor = Editor();
        editor.Symbols.Providers.Clear();
        editor.PinnedScopes.Check();

        Pinned(editor, 7).Should().BeEmpty();
    }

    [Fact]
    public void ARangePastTheEndOfTheText_IsCutToIt()
    {
        var editor = Editor(new Declares(Symbol("A", 0, 900, 0)), "class A {\n\n\n}");

        Pinned(editor, 1).Should().Be("0@0");
        Pinned(editor, 3).Should().Be("0@0");
        Pinned(editor, 4).Should().BeEmpty();
    }
}
