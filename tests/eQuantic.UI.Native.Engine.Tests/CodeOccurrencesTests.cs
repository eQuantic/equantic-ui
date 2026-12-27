using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The places of the name at the caret, with no screen (#1121): when they are asked, who is asked, and what is shown
/// of the answer. The editor's own tests look at the wash.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeOccurrencesTests : IDisposable
{
    private const string Text = "var total = 1;\ntotal = total + totals;\nreturn;";

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeOccurrencesTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>Answers what it was made with, and writes down where it was asked.</summary>
    private sealed class Provider(Func<CodePosition, IReadOnlyList<CodeOccurrence>?> answer) : ICodeOccurrenceProvider
    {
        public List<CodePosition> Asked { get; } = [];

        public Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
            CancellationToken cancellation)
        {
            Asked.Add(position);
            return Task.FromResult(answer(position));
        }
    }

    /// <summary>Answers when it is told to.</summary>
    private sealed class Slow : ICodeOccurrenceProvider
    {
        public List<TaskCompletionSource<IReadOnlyList<CodeOccurrence>?>> Asked { get; } = [];

        public Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
            CancellationToken cancellation)
        {
            Asked.Add(new TaskCompletionSource<IReadOnlyList<CodeOccurrence>?>());
            return Asked[^1].Task;
        }
    }

    private static CodeEditorController Editor(params ICodeOccurrenceProvider[] providers)
    {
        var editor = new CodeEditorController(Text, CodeLanguages.CSharp);
        editor.Occurrences.Delay = TimeSpan.Zero;
        editor.Occurrences.Enabled = true;
        foreach (var provider in providers) editor.Occurrences.Providers.Add(provider);
        return editor;
    }

    private static CodeRange On(int line, int from, int to) => new(new CodePosition(line, from), new CodePosition(line, to));

    private static void Caret(CodeEditorController editor, int line, int column) =>
        editor.Selection = new CodeRange(new CodePosition(line, column));

    private static string Shown(CodeEditorController editor) => string.Join(" ", editor.Occurrences.Items
        .Select(item => $"{item.Range.Start.Line}:{item.Range.Start.Column}-{item.Range.End.Column}"
            + (item.Kind == CodeOccurrenceKind.Text ? "" : "/" + item.Kind)));

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(9)]
    public void WithNoProvider_TheTextAnswers_WholeWordsInTheSameCase(int column)
    {
        var editor = Editor();
        Caret(editor, 0, column);
        Shown(editor).Should().Be("0:4-9 1:0-5 1:8-13");
    }

    [Fact]
    public void OnNoName_NothingShows()
    {
        var editor = Editor();
        Caret(editor, 0, 4);
        Caret(editor, 0, 11);
        Shown(editor).Should().Be("");
    }

    [Fact]
    public void ASelectionWithinTheNameIsOnIt_AndOnePastItIsNot()
    {
        var editor = Editor();
        editor.Selection = On(0, 5, 8);
        Shown(editor).Should().Be("0:4-9 1:0-5 1:8-13");
        editor.Selection = On(0, 4, 11);
        Shown(editor).Should().Be("");
    }

    [Fact]
    public void AnEditorThatDrawsNone_AsksNothing()
    {
        var provider = new Provider(_ => []);
        var editor = Editor(provider);
        Caret(editor, 0, 4);
        editor.Occurrences.Enabled = false;
        Shown(editor).Should().Be("");
        Caret(editor, 1, 0);
        provider.Asked.Should().ContainSingle();
    }

    [Fact]
    public void AProviderIsAskedAtTheNamesStart_AndOnceForANameWalkedThrough()
    {
        var provider = new Provider(_ => [new(On(0, 4, 9), CodeOccurrenceKind.Write), new(On(1, 0, 5), CodeOccurrenceKind.Write), new(On(1, 8, 13), CodeOccurrenceKind.Read)]);
        var editor = Editor(provider);
        Caret(editor, 0, 7);
        Caret(editor, 0, 8);
        Caret(editor, 1, 10);

        provider.Asked.Should().Equal(new CodePosition(0, 4));
        Shown(editor).Should().Be("0:4-9/Write 1:0-5/Write 1:8-13/Read");
    }

    [Fact]
    public void AProviderWithNothingToSay_LeavesItToTheNext_AndTheLastToTheText()
    {
        var silent = new Provider(_ => null);
        var one = new Provider(at => at.Line == 0 ? [new(On(0, 4, 9))] : null);
        var editor = Editor(silent, one);
        Caret(editor, 0, 4);
        Shown(editor).Should().Be("0:4-9");
        Caret(editor, 1, 16);
        Shown(editor).Should().Be("1:16-22", "the text says where totals is");
        silent.Asked.Should().HaveCount(2);
    }

    [Fact]
    public void AnEmptyAnswerIsAnAnswer()
    {
        var after = new Provider(_ => [new(On(0, 0, 3))]);
        var editor = Editor(new Provider(_ => []), after);
        Caret(editor, 0, 0);
        Shown(editor).Should().Be("");
        after.Asked.Should().BeEmpty();
    }

    [Fact]
    public void AProviderThatThrows_IsTold_AndTheNextIsAsked()
    {
        var told = new List<string>();
        var editor = Editor(new Provider(_ => throw new InvalidOperationException("down")));
        editor.Occurrences.Failed += error => told.Add(error.Message);
        Caret(editor, 0, 4);
        told.Should().Equal("down");
        Shown(editor).Should().Be("0:4-9 1:0-5 1:8-13");
    }

    [Fact]
    public void AnEditTakesThemDown_AndTheNextMoveBringsThemBack()
    {
        var editor = Editor();
        Caret(editor, 0, 9);
        editor.Insert("s");
        Shown(editor).Should().Be("");
        Caret(editor, 0, 8);
        Shown(editor).Should().Be("0:4-10 1:16-22", "the name is totals now");
    }

    [Fact]
    public void AnAnswerForANameTheCaretLeft_IsDropped()
    {
        var slow = new Slow();
        var editor = Editor(slow);
        Caret(editor, 0, 4);
        Caret(editor, 1, 16);
        slow.Asked[0].SetResult([new(On(0, 4, 9))]);
        Shown(editor).Should().Be("");
        slow.Asked[1].SetResult([new(On(1, 16, 22))]);
        Shown(editor).Should().Be("1:16-22");
    }

    [Fact]
    public void WhatCannotBeDrawnIsLeftOut_AndTheRestIsInTheDocumentsOrder()
    {
        var editor = Editor(new Provider(_ =>
        [
            new(On(1, 8, 13)), new(On(0, 4, 9)), new(On(0, 4, 9), CodeOccurrenceKind.Write), new(On(0, 6, 12)),
            new(On(1, 3, 3)), new(On(7, 0, 5)), new(On(1, 20, 90)),
        ]));
        Caret(editor, 0, 4);
        Shown(editor).Should().Be("0:4-9/Write 1:8-13");
    }

    [Fact]
    public void AskedAgain_WhatShowsStaysUntilTheAnswer()
    {
        var slow = new Slow();
        var editor = Editor();
        Caret(editor, 0, 4);
        editor.Occurrences.Providers.Add(slow);
        editor.Occurrences.Check();
        Shown(editor).Should().Be("0:4-9 1:0-5 1:8-13");
        slow.Asked[0].SetResult([new(On(0, 4, 9), CodeOccurrenceKind.Write)]);
        Shown(editor).Should().Be("0:4-9/Write");
    }

    [Fact]
    public void WithNoNameAskedAbout_AskingAgainAsksNothing()
    {
        var provider = new Provider(_ => []);
        var editor = Editor(provider);
        editor.Occurrences.Check();
        provider.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task NothingIsAskedUntilTheCaretRests()
    {
        var ui = new HeldUiThread();
        UiDispatcher.Current = ui;
        var provider = new Provider(_ => []);
        var editor = Editor(provider);
        editor.Occurrences.Delay = TimeSpan.FromMilliseconds(30);
        Caret(editor, 0, 4);
        Caret(editor, 1, 16);
        provider.Asked.Should().BeEmpty();
        await ui.RunUntil(() => provider.Asked.Count > 0);
        await ui.RunFor(editor.Occurrences.Delay);
        provider.Asked.Should().Equal(new CodePosition(1, 16));
    }
}
