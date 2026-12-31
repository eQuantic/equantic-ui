using eQuantic.UI.Code;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The CLIPBOARD the way an editor worth using treats it: with nothing selected, copy and cut take
/// the whole line, and pasting a line copied that way puts it back AS a line, above the caret's,
/// instead of splitting the line you are on in two. The clipboard carries text and nothing else, so
/// the model remembers its own whole-line copy to recognise it.
/// </summary>
public class CodeClipboardTests
{
    private static CodeEditorController At(string text, int line, int column)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Selection = new CodeRange(new CodePosition(line, column));
        return editor;
    }

    [Fact]
    public void CopyingWithNothingSelectedTakesTheWholeLine()
    {
        At("one\ntwo", 1, 1).CopyText().Should().Be("two\n");
    }

    [Fact]
    public void AWholeLineCopyPastesAsALineOfItsOwn_AboveTheCaret()
    {
        var editor = At("one\ntwo", 0, 1);
        var line = editor.CopyText();
        editor.Selection = new CodeRange(new CodePosition(1, 2));

        editor.Paste(line);

        editor.Document.Lines.Should().Equal("one", "one", "two");
        editor.Caret.Should().Be(new CodePosition(2, 2), "the caret stays where it was in its text");
    }

    [Fact]
    public void AnyOtherPasteGoesInAtTheCaret()
    {
        var editor = At("one", 0, 1);

        editor.Paste("x");

        editor.Document.Text.Should().Be("oxne");
    }

    /// <summary>A clipboard another program holds: every write is refused.</summary>
    private sealed class RefusingClipboard : eQuantic.UI.Primitives.ITextClipboard
    {
        public void Write(string text) => throw new IOException("the clipboard is held by another program");
        public Task<string?> ReadAsync() => Task.FromResult<string?>(null);
    }

    [Fact]
    public void ACutWhoseClipboardRefusesTheText_DeletesNothing()
    {
        var editor = At("one\ntwo", 0, 1);

        FluentActions.Invoking(() => CodeKeymap.Handle(editor, "x", eQuantic.UI.Primitives.KeyModifiers.Command,
                eQuantic.UI.Primitives.KeyboardConvention.Standard, new RefusingClipboard()))
            .Should().Throw<IOException>();

        editor.Document.Text.Should().Be("one\ntwo", "the copy reaches the clipboard before anything is deleted");
    }

    /// <summary>A clipboard that answers when it is told to, as the web's does after the key that asked.</summary>
    private sealed class LateClipboard : eQuantic.UI.Primitives.ITextClipboard
    {
        private readonly TaskCompletionSource<string?> _answer = new();
        public void Write(string text) { }
        public Task<string?> ReadAsync() => _answer.Task;
        public void Answer(string? text) => _answer.SetResult(text);
    }

    /// <summary>
    /// A paste lands when the clipboard answers, after the key that asked, and only then tells the views (#1028):
    /// the web's clipboard is read in a later paste event or through the Clipboard API.
    /// </summary>
    [Fact]
    public void APasteWhoseClipboardAnswersLater_LandsWhenItAnswers_AndSaysSo()
    {
        var editor = At("one", 0, 1);
        var clipboard = new LateClipboard();
        var told = 0;
        editor.Pasted += () => told++;

        editor.Execute(CodeCommand.Paste, clipboard).Should().BeTrue("the key is the paste's, whatever it finds");
        editor.Document.Text.Should().Be("one", "nothing has arrived yet");
        told.Should().Be(0);

        clipboard.Answer("x");

        editor.Document.Text.Should().Be("oxne");
        told.Should().Be(1, "the views draw the paste, and the app hears it");
    }

    /// <summary>A clipboard that answers with nothing (refused, or holding no text) pastes nothing and says
    /// nothing.</summary>
    [Fact]
    public void APasteWhoseClipboardAnswersNothing_LeavesTheDocument()
    {
        var editor = At("one", 0, 1);
        var clipboard = new LateClipboard();
        var told = 0;
        editor.Pasted += () => told++;

        editor.Execute(CodeCommand.Paste, clipboard);
        clipboard.Answer(null);

        editor.Document.Text.Should().Be("one");
        told.Should().Be(0);
    }

    [Fact]
    public void CuttingWithNothingSelectedTakesTheLine()
    {
        var editor = At("one\ntwo", 0, 1);

        editor.Cut().Should().Be("one\n");
        editor.Document.Text.Should().Be("two");
    }

    [Fact]
    public void EveryMoveOfTheCaretAsksToBeRevealed_AndNothingElseDoes()
    {
        var editor = At("one\ntwo", 0, 0);
        var start = editor.RevealVersion;

        editor.Selection = new CodeRange(new CodePosition(1, 1));
        editor.RevealVersion.Should().BeGreaterThan(start, "a moved caret is brought into view");

        var moved = editor.RevealVersion;
        editor.Type('x');
        editor.RevealVersion.Should().BeGreaterThan(moved, "so is one an edit moved");

        var typed = editor.RevealVersion;
        _ = editor.CopyText();
        editor.RevealVersion.Should().Be(typed, "a copy moves nothing, so it scrolls nothing");
    }

    /// <summary>
    /// Undo after a paste restores the document exactly, and redo replays it, whatever breaks the
    /// pasted lines (#600). The document breaks lines on CR, CRLF and LF alike, and the edit recorded
    /// the text as it was handed, which the history split on LF alone: pasting "x\ry" into "abc" after
    /// its first character gave "ax" and "ybc", and undo left "a" and "ybc".
    /// </summary>
    [Theory]
    [InlineData("x\ry")]
    [InlineData("\r")]
    [InlineData("x\r\ny")]
    [InlineData("x\ny")]
    [InlineData("x\r\r\ny\n")]
    [InlineData("x\n\ry")]
    public void UndoAfterAPaste_RestoresTheDocument_AndRedoReplaysIt(string pasted)
    {
        var editor = At("abc", 0, 1);
        editor.Paste(pasted).Should().BeTrue();
        var lines = editor.Document.Lines.ToList();
        lines.Should().Equal(CodeDocument.FromText("a" + pasted + "bc").Lines,
            "the paste breaks its lines where the document breaks them");

        editor.Undo().Should().BeTrue();
        editor.Document.Text.Should().Be("abc", "undo takes back exactly what the paste put in");

        editor.Redo().Should().BeTrue();
        editor.Document.Lines.Should().Equal(lines, "and redo puts it back the same");
    }

    [Fact]
    public void AnEdit_CarriesTheTextTheDocumentHolds()
    {
        var editor = At("abc", 0, 1);
        CodeEdit? heard = null;
        editor.Changed += change => heard = change.Edits.Single();

        editor.Paste("x\r\ny\rz");

        heard!.InsertedText.Should().Be("x\ny\nz", "a listener hears the lines the document holds");
        heard.InsertedRange.End.Should().Be(editor.Caret);
    }

    /// <summary>A host that keeps a history of its own records what was pasted as it came, a lone CR included, and the
    /// history takes it back and puts it in again as the document broke it.</summary>
    [Theory]
    [InlineData("x\ry")]
    [InlineData("x\n\ry")]
    public void AHistoryGivenTheRawText_TakesItBackAndPutsItInAgain(string pasted)
    {
        var history = new CodeHistory();
        var before = CodeDocument.FromText("abc");
        var edit = new CodeEdit(new CodeRange(new CodePosition(0, 1)), "", pasted, default, default, false);
        var after = before.Replace(edit.Range, pasted, out _);
        history.Record(new CodeStep([edit], [new CodeRange(edit.Range.Start)], [new CodeRange(edit.InsertedRange.End)]));

        var undone = history.Undo(after, out _, out _)!;
        undone.Text.Should().Be("abc");
        history.Redo(undone, out _, out _)!.Text.Should().Be(after.Text);
    }

    [Fact]
    public void AnEditsRange_BreaksItsLinesAsTheDocumentDoes()
    {
        var edit = new CodeEdit(new CodeRange(new CodePosition(0, 1)), "", "x\ry", default, default, false);

        edit.InsertedRange.End.Should().Be(new CodePosition(1, 1), "a lone CR is a break to the document too");
        edit.IsSimpleInsert.Should().BeFalse("and a break ends a run of typing");
    }
}
