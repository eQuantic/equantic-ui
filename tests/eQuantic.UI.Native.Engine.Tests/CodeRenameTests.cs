using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The rename of the code editor's engine, with no screen (#1121): F2 asks, the field opens with the name, and Enter
/// writes the answer as one undo step. The field's own tests press its keys.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeRenameTests : IDisposable
{
    private const string Text = "var total = 1;\ntotal = total + 2;\nreturn;";

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeRenameTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private sealed class Provider : ICodeRenameProvider
    {
        public Func<CodePosition, Task<CodeRenameTarget?>> Prepares { get; init; } = _ => Task.FromResult<CodeRenameTarget?>(null);

        public Func<string, Task<CodeRenameEdits?>> Renames { get; init; } = name => Task.FromResult<CodeRenameEdits?>(Everywhere(name));

        public List<string> Asked { get; } = [];

        public Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation)
        {
            Asked.Add($"prepare {position.Line}:{position.Column}");
            return Prepares(position);
        }

        public Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
            CancellationToken cancellation)
        {
            Asked.Add($"rename {position.Line}:{position.Column} {newName}");
            return Renames(newName);
        }
    }

    private static Task<CodeRenameTarget?> Target(CodeRenameTarget? target) => Task.FromResult(target);

    private static Task<CodeRenameEdits?> Edits(CodeRenameEdits? edits) => Task.FromResult(edits);

    private static CodeRenameEdits Everywhere(string name) => CodeRenameEdits.Here(
        [new(On(1, 8, 13), name), new(On(0, 4, 9), name), new(On(1, 0, 5), name)]);

    private static CodeRange On(int line, int from, int to) => new(new CodePosition(line, from), new CodePosition(line, to));

    private static CodeEditorController Editor(params ICodeRenameProvider[] providers)
    {
        var editor = new CodeEditorController(Text, CodeLanguages.CSharp);
        editor.Rename.HasField = true;
        foreach (var provider in providers) editor.Rename.Providers.Add(provider);
        Caret(editor, 0, 6);
        return editor;
    }

    private static void Caret(CodeEditorController editor, int line, int column) =>
        editor.Selection = new CodeRange(new CodePosition(line, column));

    private static bool F2(CodeEditorController editor) =>
        editor.HandleKey("F2", KeyModifiers.None, KeyboardConvention.Standard, null);

    // ---- F2 ----------------------------------------------------------------------------------------------

    [Fact]
    public void F2OpensTheFieldWithTheWordAtTheCaret()
    {
        var provider = new Provider();
        var editor = Editor(provider);
        F2(editor).Should().BeTrue();

        editor.Rename.IsOpen.Should().BeTrue();
        editor.Rename.Range.Should().Be(On(0, 4, 9));
        editor.Rename.Name.Should().Be("total");
        editor.Rename.Text.Should().Be("total");
        provider.Asked.Should().Equal("prepare 0:6");
    }

    [Fact]
    public void AProviderSaysWhereTheNameIs_AndWhatIsEdited()
    {
        var editor = Editor(new Provider { Prepares = _ => Target(new CodeRenameTarget(On(0, 4, 9)) { Name = "Total" }) });
        F2(editor);
        editor.Rename.Name.Should().Be("Total");
        editor.Rename.Range.Should().Be(On(0, 4, 9));
    }

    [Fact]
    public void WithNoProvider_NoField_OrInAReadOnlyEditor_F2IsTheApps()
    {
        F2(Editor()).Should().BeFalse();

        var unseen = Editor(new Provider());
        unseen.Rename.HasField = false;
        F2(unseen).Should().BeFalse();
        unseen.CanExecute(CodeCommand.Rename).Should().BeFalse();

        var read = Editor(new Provider());
        read.ReadOnly = true;
        F2(read).Should().BeFalse();
    }

    [Fact]
    public void ARefusalIsToldAtTheCaret_UntilAKey()
    {
        var editor = Editor(new Provider { Prepares = _ => Target(CodeRenameTarget.Refused("A keyword.")) });
        F2(editor).Should().BeTrue();

        editor.Rename.IsOpen.Should().BeFalse();
        editor.Rename.Refusal.Should().Be(new CodeRenameRefusal(new CodePosition(0, 6), "A keyword."));
        editor.ClaimsEscape(KeyboardConvention.Standard).Should().BeTrue();
        editor.HandleKey("Escape", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();
        editor.Rename.Refusal.Should().BeNull();
    }

    [Fact]
    public void WhereThereIsNoName_NothingOpens_AndItIsSaid()
    {
        var editor = Editor(new Provider());
        Caret(editor, 0, 11);
        F2(editor).Should().BeTrue();
        editor.Rename.IsOpen.Should().BeFalse();
        editor.Rename.Refusal!.Reason.Should().BeNull();
        Caret(editor, 0, 0);
        editor.Rename.Refusal.Should().BeNull("the caret moved on");
    }

    [Fact]
    public void OneThatRefusesIsPassedOver_AndTheOneThatPreparedIsAskedFirst()
    {
        var first = new Provider { Prepares = _ => Target(CodeRenameTarget.Refused("Not mine.")), Renames = _ => Edits(CodeRenameEdits.Refused("Not mine.")) };
        var second = new Provider { Prepares = _ => Target(new CodeRenameTarget(On(0, 4, 9))) };
        var editor = Editor(first, second);
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();

        first.Asked.Should().Equal("prepare 0:6");
        second.Asked.Should().Equal("prepare 0:6", "rename 0:6 sum");
        editor.Document.Text.Should().Be("var sum = 1;\nsum = sum + 2;\nreturn;");
    }

    // ---- Enter -------------------------------------------------------------------------------------------

    [Fact]
    public void EnterWritesEveryPlace_AsOneUndoStep()
    {
        var editor = Editor(new Provider());
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept().Should().BeTrue();

        editor.Rename.IsOpen.Should().BeFalse();
        editor.Document.Text.Should().Be("var sum = 1;\nsum = sum + 2;\nreturn;");
        editor.Undo();
        editor.Document.Text.Should().Be(Text);
    }

    [Theory]
    [InlineData("total")]
    [InlineData("  ")]
    [InlineData("")]
    public void ANameThatDidNotChange_OrIsBlank_OnlyCloses(string name)
    {
        var provider = new Provider();
        var editor = Editor(provider);
        F2(editor);
        editor.Rename.Text = name;
        editor.Rename.Accept().Should().BeTrue();
        editor.Rename.IsOpen.Should().BeFalse();
        provider.Asked.Should().ContainSingle();
        editor.Document.Text.Should().Be(Text);
    }

    [Fact]
    public void TheOtherDocumentsGoToTheApp_InOneCall_AfterThisOneIsWritten()
    {
        var told = new List<string>();
        var elsewhere = new CodeDocumentEdit([new(On(3, 0, 5), "sum")]) { Document = "Other.cs" };
        var editor = Editor(new Provider
        {
            Renames = _ => Edits(new CodeRenameEdits([new CodeDocumentEdit([new(On(0, 4, 9), "sum")]), elsewhere, new CodeDocumentEdit([]) { Document = "Empty.cs" }])),
        });
        editor.EditRequested += edits => told.Add(string.Join(",", edits.Select(e => e.Document)) + "|" + editor.Document.Line(0));
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();
        told.Should().Equal("Other.cs|var sum = 1;");
    }

    /// <summary>What an input method is still composing is no part of the name: it goes before the document is asked about,
    /// or the field would hold a name the document does not.</summary>
    [Fact]
    public void ACompositionInFlight_GoesBeforeTheNameIsAsked()
    {
        var provider = new Provider();
        var editor = Editor(provider);
        Caret(editor, 0, 9);
        editor.SetComposition("s");
        editor.Document.Line(0).Should().Be("var totals = 1;");

        editor.Execute(CodeCommand.Rename).Should().BeTrue();

        editor.Composition.Should().BeNull();
        editor.Document.Text.Should().Be(Text);
        editor.Rename.Text.Should().Be("total");
        editor.Rename.Range.Should().Be(On(0, 4, 9));
        provider.Asked.Should().Equal("prepare 0:9");
    }

    /// <summary>A command palette over the editor gives the keyboard back to the code as it closes, after its entry
    /// asked for the rename: that is no one leaving the field, which has not had the keyboard yet.</summary>
    [Fact]
    public void TheCodeTakingTheKeyboard_ClosesOnlyAFieldThatHadIt()
    {
        var editor = Editor(new Provider());
        var keyboard = TestKeyboard.On(editor.FocusNode);
        keyboard.Leaves();
        editor.Execute(CodeCommand.Rename);
        keyboard.MovesTo(editor.FocusNode);
        editor.Rename.IsOpen.Should().BeTrue();

        keyboard.Leaves();
        editor.Rename.FieldFocusChanged(true);
        editor.Rename.FieldFocusChanged(false);
        keyboard.MovesTo(editor.FocusNode);
        editor.Rename.IsOpen.Should().BeFalse();
    }

    /// <summary>A button outside the code asks for the rename, so the code is without the keyboard before the field
    /// opens, and loses nothing as it does.</summary>
    [Fact]
    public void ARenameAskedForWithTheKeyboardElsewhere_EndsAsTheCodeTakesIt()
    {
        var editor = Editor(new Provider());
        var keyboard = TestKeyboard.On(editor.FocusNode);
        keyboard.Leaves();
        editor.Execute(CodeCommand.Rename);
        editor.Rename.FieldFocusChanged(true);
        editor.Rename.FieldFocusChanged(false);
        keyboard.MovesTo(editor.FocusNode);
        editor.Rename.IsOpen.Should().BeFalse();
    }

    /// <summary>The caret moving under the field gives the code the keyboard the field had, and takes none from the find
    /// bar the person went to, whose own step moved it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACaretThatLeavesTheName_GivesTheCodeTheKeyboard_OnlyWhenTheFieldHadIt(bool inField)
    {
        var editor = Editor(new Provider());
        var keyboard = TestKeyboard.On(editor.FocusNode);
        F2(editor);
        keyboard.Leaves();
        editor.Rename.FieldFocusChanged(true);
        if (!inField) editor.Rename.FieldFocusChanged(false);

        Caret(editor, 2, 0);

        editor.Rename.IsOpen.Should().BeFalse();
        keyboard.AskedFor().Should().Be(inField ? editor.FocusNode : null);
    }

    /// <summary>A rename asked for again from its own field opens on a field that has the keyboard already, and hears no
    /// more of it.</summary>
    [Fact]
    public void ARenameAskedForAgainFromItsField_StillEndsAsTheCodeTakesTheKeyboard()
    {
        var editor = Editor(new Provider());
        var keyboard = TestKeyboard.On(editor.FocusNode);
        F2(editor);
        keyboard.Leaves();
        editor.Rename.FieldFocusChanged(true);
        editor.Execute(CodeCommand.Rename);
        editor.Rename.IsOpen.Should().BeTrue();
        keyboard.MovesTo(editor.FocusNode);
        editor.Rename.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void EditsThatOverlapWriteNothing_InAnyDocument()
    {
        var told = new List<string>();
        var editor = Editor(new Provider
        {
            Renames = name => Edits(new CodeRenameEdits(
            [
                new CodeDocumentEdit([new(On(0, 4, 9), name), new(On(0, 6, 11), name)]),
                new CodeDocumentEdit([new(On(0, 0, 1), name)]) { Document = "Other.cs" },
            ])),
        });
        editor.EditRequested += _ => told.Add("asked");
        editor.Rename.Failed += _ => told.Add("failed");
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();
        editor.Document.Text.Should().Be(Text);
        told.Should().Equal("failed");
        editor.Rename.Refusal.Should().NotBeNull();
    }

    /// <summary>Two that only touch are no overlap, and insertions at one place are written in the order they were
    /// answered, as LSP has it.</summary>
    [Fact]
    public void EditsThatTouchAreWritten_AndInsertionsAtOnePlaceKeepTheirOrder()
    {
        var editor = Editor(new Provider
        {
            Renames = _ => Edits(CodeRenameEdits.Here(
                [new(On(0, 4, 9), "c"), new(On(0, 4, 4), "x"), new(On(0, 0, 4), "a"), new(On(0, 4, 4), "y")])),
        });
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();
        editor.Document.Line(0).Should().Be("axyc = 1;");
    }

    [Fact]
    public void AnEditOutsideTheDocumentWritesNothing()
    {
        var editor = Editor(new Provider { Renames = name => Edits(CodeRenameEdits.Here([new(On(0, 4, 9), name), new(On(9, 0, 1), name)])) });
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();
        editor.Document.Text.Should().Be(Text);
    }

    [Fact]
    public void ANameRefused_IsToldWithTheReason_AndAProviderThatThrowsWithNone()
    {
        var editor = Editor(new Provider { Renames = _ => Edits(CodeRenameEdits.Refused("sum is taken.")) });
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();
        editor.Rename.Refusal!.Reason.Should().Be("sum is taken.");
        editor.Document.Text.Should().Be(Text);

        var failed = new List<string>();
        var down = Editor(new Provider { Renames = _ => throw new InvalidOperationException("down") });
        down.Rename.Failed += error => failed.Add(error.Message);
        F2(down);
        down.Rename.Text = "sum";
        down.Rename.Accept();
        failed.Should().Equal("down");
        down.Rename.Refusal!.Reason.Should().BeNull();
    }

    // ---- what ends one -----------------------------------------------------------------------------------

    [Fact]
    public void EscapeClosesTheField_AndGivesTheCodeTheKeyboardBack()
    {
        var editor = Editor(new Provider());
        var keyboard = TestKeyboard.On(editor.FocusNode);
        F2(editor);
        keyboard.Leaves();
        editor.Rename.Text = "sum";
        editor.Rename.Close().Should().BeTrue();
        keyboard.AskedFor().Should().BeSameAs(editor.FocusNode);
        editor.Document.Text.Should().Be(Text);
        editor.Rename.Close().Should().BeFalse();
    }

    [Fact]
    public void TheKeyboardGoingToTheFieldKeepsIt_AndComingBackToTheCodeClosesIt()
    {
        var editor = Editor(new Provider());
        var keyboard = TestKeyboard.On(editor.FocusNode);
        F2(editor);
        keyboard.Leaves();
        editor.Rename.FieldFocusChanged(true);
        editor.Rename.IsOpen.Should().BeTrue();
        editor.Rename.FieldFocusChanged(false);
        keyboard.MovesTo(editor.FocusNode);
        editor.Rename.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void AnAnswerAfterThePersonLeft_OpensNoField()
    {
        var late = new TaskCompletionSource<CodeRenameTarget?>();
        var editor = Editor(new Provider { Prepares = _ => late.Task });
        var keyboard = TestKeyboard.On(editor.FocusNode);
        F2(editor);
        keyboard.Leaves();
        late.SetResult(new CodeRenameTarget(On(0, 4, 9)));
        editor.Rename.IsOpen.Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EditsForATextThatChanged_OrANameTheCaretLeft_AreDropped(bool edited)
    {
        var late = new TaskCompletionSource<CodeRenameEdits?>();
        var editor = Editor(new Provider { Renames = _ => late.Task });
        F2(editor);
        editor.Rename.Text = "sum";
        editor.Rename.Accept();
        if (edited) editor.Insert("x");
        else Caret(editor, 2, 0);
        var text = editor.Document.Text;
        late.SetResult(Everywhere("sum"));
        editor.Document.Text.Should().Be(text);
    }

    [Fact]
    public void ACaretThatStaysOnTheName_KeepsIt_AndTheFindTakesItsPlace()
    {
        var editor = Editor(new Provider());
        editor.Find.HasBar = true;
        F2(editor);
        Caret(editor, 0, 9);
        editor.Rename.IsOpen.Should().BeTrue();
        editor.Execute(CodeCommand.Find);
        editor.Rename.IsOpen.Should().BeFalse();
    }
}
