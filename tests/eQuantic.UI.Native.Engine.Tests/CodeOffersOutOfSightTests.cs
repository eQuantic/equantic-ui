using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an editor offers and explains takes a key while it is drawn, and no key while it is not (#1024): a view that has no
/// room for a panel, or whose line is out of sight, says so (<see cref="CodeCompletion.IsDrawn"/> and its siblings), and the
/// arrows, Enter, Tab and Escape are the code's again. Each session stays open, so what it holds is back with its line. The
/// engine alone, with no screen.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeOffersOutOfSightTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeOffersOutOfSightTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private sealed class Explainer : ICodeHoverProvider
    {
        public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult<CodeHover?>(new CodeHover(document.WordAt(position), "explained"));
    }

    private sealed class Offering(params string[] titles) : ICodeActionProvider
    {
        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeAction>>([.. titles.Select(title => new CodeAction(title))]);

        public Task<CodeAction> ResolveAsync(CodeAction action, CancellationToken cancellation) => Task.FromResult(action);
    }

    /// <summary>An editor on three lines, the caret at the end of the one in the middle, so both arrows have a line to go to.</summary>
    private static CodeEditorController Editor()
    {
        var editor = new CodeEditorController("first\n\nlast", CodeLanguages.CSharp);
        editor.SignatureHelp.Delay = TimeSpan.Zero;
        editor.Hover.Delay = TimeSpan.Zero;
        editor.Actions.Delay = TimeSpan.Zero;
        editor.Completion.Providers.Add(new ListCompletionProvider(new CodeCompletionItem("Item0"), new CodeCompletionItem("Item1")));
        editor.Selection = new CodeRange(new CodePosition(1, 0));
        return editor;
    }

    private static void Type(CodeEditorController editor, string text)
    {
        foreach (var c in text) editor.HandleText(c.ToString());
    }

    private static bool Press(CodeEditorController editor, string key, KeyModifiers modifiers = KeyModifiers.None) =>
        editor.HandleKey(key, modifiers, KeyboardConvention.Standard, null);

    // ---- the list -------------------------------------------------------------------------------

    [Theory]
    [InlineData("ArrowDown", 2)]
    [InlineData("ArrowUp", 0)]
    public void AnArrow_WithTheListOutOfSight_IsTheCarets(string key, int line)
    {
        var editor = Editor();
        Type(editor, "It");
        editor.Completion.IsOpen.Should().BeTrue();
        editor.Completion.IsDrawn.Should().BeTrue("a list that just opened counts as drawn until a view says otherwise");

        editor.Completion.IsDrawn = false;

        Press(editor, key).Should().BeTrue();
        editor.Caret.Line.Should().Be(line);
    }

    [Theory]
    [InlineData("Enter", "first\nIt\n\nlast")]
    [InlineData("Tab", "first\nIt  \nlast")]
    public void EnterAndTab_WithTheListOutOfSight_WriteWhatTheyWrite(string key, string expected)
    {
        var editor = Editor();
        Type(editor, "It");
        editor.Completion.IsDrawn = false;

        Press(editor, key).Should().BeTrue();

        editor.Document.Text.Should().Be(expected, "no entry nobody saw is written");
    }

    [Fact]
    public void ACharacterThatCommits_WithTheListOutOfSight_IsTyped()
    {
        var editor = Editor();
        editor.Completion.Providers.Clear();
        editor.Completion.Providers.Add(new ListCompletionProvider(new CodeCompletionItem("Item0") { CommitCharacters = ['.'] }));
        Type(editor, "It");
        editor.Completion.IsDrawn = false;

        Type(editor, ".");

        editor.Document.Line(1).Should().Be("It.");
    }

    [Fact]
    public void TheListBackInSight_TakesItsKeysAgain_WhereItWas()
    {
        var editor = Editor();
        Type(editor, "It");
        Press(editor, "ArrowDown").Should().BeTrue();
        editor.Completion.Selected.Should().Be(1);

        editor.Completion.IsDrawn = false;
        editor.Completion.IsOpen.Should().BeTrue("it is open still: only its line went out of sight");
        editor.Completion.IsDrawn = true;

        Press(editor, "Enter").Should().BeTrue();
        editor.Document.Line(1).Should().Be("Item1", "the entry the keyboard was on");
    }

    /// <summary>Whether it is drawn is said of the list that shows: one opened after a list that had no room starts as every
    /// list does, or it would take no key until a view drew it.</summary>
    [Fact]
    public void AListThatOpens_CountsAsDrawn_WhateverTheLastOneWas()
    {
        var editor = Editor();
        Type(editor, "It");
        editor.Completion.IsDrawn = false;
        Type(editor, " ");
        editor.Completion.IsOpen.Should().BeFalse("a space ends the word");

        Type(editor, "It");

        editor.Completion.IsOpen.Should().BeTrue();
        editor.Completion.IsDrawn.Should().BeTrue();
    }

    // ---- the panel of a call ---------------------------------------------------------------------

    [Fact]
    public void AnArrow_WithThePanelOutOfSight_TurnsNoOverload()
    {
        var editor = Editor();
        editor.SignatureHelp.Providers.Add(CallSignatures.Overloaded());
        Type(editor, "Add(");
        editor.SignatureHelp.Help!.Signatures.Should().HaveCount(3);
        editor.SignatureHelp.IsDrawn = false;

        Press(editor, "ArrowDown").Should().BeTrue();

        editor.Caret.Line.Should().Be(2);
    }

    [Fact]
    public void Escape_WithThePanelOutOfSight_ReleasesTab()
    {
        var editor = Editor();
        editor.SignatureHelp.Providers.Add(CallSignatures.Overloaded());
        Type(editor, "Add(");
        editor.SignatureHelp.IsDrawn = false;

        Press(editor, "Escape");

        editor.SignatureHelp.IsOpen.Should().BeTrue("a panel nobody sees is not what that Escape meant");
        editor.TabMovesFocus.Should().BeTrue("so it means what it means in the code");
    }

    // ---- the card -------------------------------------------------------------------------------

    [Fact]
    public void Escape_WithTheCardOutOfSight_ReleasesTab()
    {
        var editor = Editor();
        editor.Hover.Providers.Add(new Explainer());
        editor.HandlePointer(PointerPhase.Hover, new Point(12, 9), KeyModifiers.None, 0);
        editor.Hover.IsOpen.Should().BeTrue();
        editor.Hover.IsDrawn = false;

        Press(editor, "Escape");

        editor.Hover.IsOpen.Should().BeTrue();
        editor.TabMovesFocus.Should().BeTrue();
    }

    // ---- the actions ----------------------------------------------------------------------------

    [Fact]
    public void AnArrow_WithTheActionsOutOfSight_IsTheCarets_AndClosesThem()
    {
        var editor = Editor();
        editor.Actions.Providers.Add(new Offering("One", "Two"));
        editor.Actions.Enabled = true;
        TestKeyboard.On(editor.FocusNode);
        Press(editor, ".", KeyModifiers.Command).Should().BeTrue();
        editor.Actions.IsOpen.Should().BeTrue();
        editor.Actions.IsDrawn = false;

        Press(editor, "ArrowDown").Should().BeTrue();

        editor.Caret.Line.Should().Be(2);
        editor.Actions.IsOpen.Should().BeFalse("what could be done was offered where the caret was");
    }
}
