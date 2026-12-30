using System.Runtime.InteropServices;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Shell.Windows.Accessibility;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

// Pure C# over the text and the semantics tree, read on every OS; the COM layer is UiaClientTests', on Windows.
#pragma warning disable CA1416

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Where a reader hears a field's caret (#2180): the host says where the selection stands in a field's text, UI
/// Automation's text pattern breaks the text into the units Narrator moves by, and the tree tells a reader when the caret
/// moved or the text changed.
/// </summary>
public class UiaTextTests
{
    // ---- The units -------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 0, 2, 0, 5)]      // "Hello", up to the comma, a word of punctuation
    [InlineData(3, 3, 2, 0, 5)]      // inside "Hello": that word, up to the comma
    [InlineData(5, 5, 2, 5, 7)]      // the comma and its space are a word of punctuation
    [InlineData(8, 8, 2, 7, 14)]     // "world  "
    [InlineData(19, 19, 2, 14, 19)]  // at the end: the last word
    [InlineData(2, 2, 0, 2, 3)]
    [InlineData(0, 3, 6, 0, 19)]
    public void ARangeExpandsToTheUnitItIsIn(int start, int end, int unit, int expectedStart, int expectedEnd) =>
        UiaTextUnits.Expand("Hello, world  again", start, end, (UiaTextUnit)unit).Should().Be((expectedStart, expectedEnd));

    [Fact]
    public void ALineEndsAtItsBreak_WhicheverBreakItIs()
    {
        const string text = "one\ntwo\r\nthree\rfour";

        UiaTextUnits.Expand(text, 1, 1, UiaTextUnit.Line).Should().Be((0, 4));
        UiaTextUnits.Expand(text, 5, 5, UiaTextUnit.Line).Should().Be((4, 9), "a CRLF is one break, after both");
        UiaTextUnits.Expand(text, 10, 10, UiaTextUnit.Line).Should().Be((9, 15));
        UiaTextUnits.Expand(text, 16, 16, UiaTextUnit.Line).Should().Be((15, 19), "a lone carriage return breaks too");
        UiaTextUnits.Expand(text, 5, 5, UiaTextUnit.Paragraph).Should().Be((4, 9));
    }

    [Fact]
    public void ACharacterIsAGrapheme_NeverHalfOfOne()
    {
        const string text = "a👍🏽b";   // the thumb and its skin tone are four code units and one character

        UiaTextUnits.Next(text, 1, UiaTextUnit.Character).Should().Be(5);
        UiaTextUnits.Previous(text, 5, UiaTextUnit.Character).Should().Be(1);
        UiaTextUnits.Expand(text, 3, 3, UiaTextUnit.Character).Should().Be((1, 5), "a caret inside it is in the whole of it");
        UiaTextUnits.IsBoundary(text, 3, UiaTextUnit.Character).Should().BeFalse();
    }

    [Fact]
    public void ACharacterPastALineBreak_IsAGraphemeToo_AndTheBreakIsOneOfItsOwn()
    {
        const string text = "one\r\n👍🏽b\n\u0301c";   // the last line starts with a combining accent

        UiaTextUnits.Expand(text, 4, 4, UiaTextUnit.Character).Should().Be((3, 5), "a CRLF is one character, met at its second half");
        UiaTextUnits.Expand(text, 7, 7, UiaTextUnit.Character).Should().Be((5, 9));
        UiaTextUnits.Previous(text, 10, UiaTextUnit.Character).Should().Be(9);
        UiaTextUnits.Expand(text, 11, 11, UiaTextUnit.Character).Should().Be((11, 12), "no accent reaches over a break");
    }

    [Fact]
    public void ACaretMovesAsACaret_AndARangeMovesAsTheUnitItHolds()
    {
        const string text = "Hello, world  again";

        int start = 3, end = 3;
        UiaTextUnits.Move(text, ref start, ref end, UiaTextUnit.Word, 2).Should().Be(2);
        (start, end).Should().Be((7, 7), "a caret inside Hello moves to the comma's word, then to world");

        (start, end) = (0, 5);
        UiaTextUnits.Move(text, ref start, ref end, UiaTextUnit.Word, 1).Should().Be(1);
        (start, end).Should().Be((5, 7), "a range holding a word becomes the next word");

        (start, end) = (14, 19);
        UiaTextUnits.Move(text, ref start, ref end, UiaTextUnit.Word, 1).Should().Be(0,
            "no word starts past the last one, so a range holding it stays");
        (start, end) = (8, 8);
        UiaTextUnits.Move(text, ref start, ref end, UiaTextUnit.Character, -100).Should().Be(-8, "it stops at the start");
        (start, end).Should().Be((0, 0));
    }

    [Fact]
    public void AnEndpointMovesByUnits_AndStopsAtTheEnds()
    {
        var position = 3;
        UiaTextUnits.MoveEndpoint("Hello, world", ref position, UiaTextUnit.Word, 5).Should().Be(3,
            "the comma's word, world, and the end: no fourth boundary");
        position.Should().Be(12);
    }

    // ---- Which node offers it --------------------------------------------------------------------

    [Theory]
    [InlineData(SemanticRole.TextField, true)]
    [InlineData(SemanticRole.CodeField, true)]
    [InlineData(SemanticRole.EditableComboBox, true)]
    [InlineData(SemanticRole.Button, false)]
    [InlineData(SemanticRole.Image, false)]
    public void AFieldOffersTheTextPattern_AndNothingElseDoes(SemanticRole role, bool offered) =>
        new UiaNode(new SemanticNode(role, 1, new Rect(0, 0, 10, 10), "x", "text", false))
            .Supports(UiaPattern.Text).Should().Be(offered);

    // ---- What the host says ----------------------------------------------------------------------

    private static PhotonHost Open(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static void Frame(PhotonHost host) => host.RenderFrame(new DisplayListBuilder());

    private static SemanticNode Field(PhotonHost host, string label) => host.Semantics().Single(node => node.Label == label);

    [Fact]
    public void TheFieldBeingEdited_SaysWhereItsCaretAndItsSelectionStand_AndNoOtherFieldHasOne()
    {
        var page = new Column(gap: 8);
        page.Add(new TextEntry("Ada", _ => { }, label: "Name"));
        page.Add(new TextEntry("Lovelace", _ => { }, label: "Surname"));
        var host = Open(page);

        Field(host, "Name").Selection.Should().BeNull("nobody is editing the field, so it has no caret");

        host.LandOn(Field(host, "Name").Id).Should().BeTrue();
        Frame(host);
        var caret = Field(host, "Name").Selection;
        caret.Should().NotBeNull();
        caret!.Value.IsCollapsed.Should().BeTrue();
        Field(host, "Surname").Selection.Should().BeNull("only the field being edited has a caret");

        host.KeyDown("Home");
        host.KeyDown("ArrowRight", KeyModifiers.Shift);
        host.KeyDown("ArrowRight", KeyModifiers.Shift);
        Frame(host);
        Field(host, "Name").Selection.Should().Be(new TextSelection(0, 2), "the anchor stays where shift began, the caret moved");
    }

    [Fact]
    public void APasswordField_HandsAReaderTheDotsItDraws_AndItsCaretCountsInThem()
    {
        var page = new Column(gap: 8);
        page.Add(new TextEntry("s3cr\u00e9t", _ => { }, label: "Password", obscure: true));
        var host = Open(page);

        Field(host, "Password").Value.Should().Be(new string('\u2022', 6), "the secret is not the field's to hand out");

        host.LandOn(Field(host, "Password").Id).Should().BeTrue();
        host.KeyDown("ArrowLeft");
        Frame(host);
        Field(host, "Password").Selection.Should().Be(new TextSelection(5, 5), "one dot back from the end of six");
    }

    [Fact]
    public void ACodeSurface_SaysWhereItsModelsSelectionStands()
    {
        var controller = new eQuantic.UI.Code.CodeEditorController("let x = 1", eQuantic.UI.Code.CodeLanguages.PlainText)
        {
            SingleLine = true,
        };
        var host = Open(new CodeSurface(new Text("let x = 1", TypeRole.BodyM), controller) { Label = "Code" });
        var reading = controller.Reading;

        Field(host, "Code").Selection.Should().Be(new TextSelection(reading.Anchor, reading.Focus),
            "the surface's model keeps its selection whether or not it has the keyboard");
    }

    // ---- What a reader is told -------------------------------------------------------------------

    [Fact]
    public void AReaderIsToldTheCaretMoved_AndTheTextChanged_AsTextEvents()
    {
        var host = Open(new TextEntry("Ada", _ => { }, label: "Name"));
        var tree = new UiaTree(host, () => new UiaScreen(0, 0, 1));
        var id = Field(host, "Name").Id;
        tree.Read();
        var element = tree.Find(id)!;
        element.Connected = true;   // a reader holds it

        host.LandOn(id);
        Frame(host);
        tree.FrameDrawn();
        tree.TakeChanges();
        tree.TakeTextEvents().Should().Equal([(element, UiaCore.TextSelectionChangedEvent)],
            "the caret appeared where the field was landed in");

        host.KeyDown("ArrowLeft");
        Frame(host);
        tree.FrameDrawn();
        tree.TakeChanges().Should().BeEmpty("a caret that moved changes no property");
        tree.TakeTextEvents().Should().Equal([(element, UiaCore.TextSelectionChangedEvent)]);

        host.TextInput("x");
        Frame(host);
        tree.FrameDrawn();
        tree.TakeChanges();
        tree.TakeTextEvents().Should().Equal(
            [(element, UiaCore.TextChangedEvent), (element, UiaCore.TextSelectionChangedEvent)]);

        Frame(host);
        tree.FrameDrawn();
        tree.TakeChanges();
        tree.TakeTextEvents().Should().BeEmpty("nothing moved");
    }

    private static string Numbered(int lines) =>
        string.Join("\n", Enumerable.Range(1, lines).Select(line => $"line {line}"));

    [Fact]
    public void ACaretMovingDownALongDocument_ChangesNoText_AndASpanAReaderHoldsKeepsItsOwn()
    {
        var controller = new eQuantic.UI.Code.CodeEditorController(Numbered(40), eQuantic.UI.Code.CodeLanguages.PlainText);
        var host = Open(new Focus(new CodeSurface(new Text("lines", TypeRole.BodyM), controller) { Label = "Code" }, autofocus: true));
        var tree = new UiaTree(host, () => new UiaScreen(0, 0, 1));
        tree.Read();
        var code = tree.Find(Field(host, "Code").Id)!;
        code.Connected = true;   // a reader holds it
        Frame(host);
        tree.FrameDrawn();
        tree.TakeChanges();
        tree.TakeTextEvents();

        var third = code.DocumentRange.FindText("line 3", backward: false, ignoreCase: false)!;
        var thirtieth = code.DocumentRange.FindText("line 30", backward: false, ignoreCase: false);
        thirtieth.Should().NotBeNull("the document is the whole text, and not the lines around its caret");

        for (var line = 2; line <= 26; line++)
        {
            host.KeyDown("ArrowDown");
            Frame(host);
            tree.FrameDrawn();
            tree.TakeChanges().Should().BeEmpty("the caret moved to line {0}, and the text is what it was", line);
            tree.TakeTextEvents().Should().Equal([(code, UiaCore.TextSelectionChangedEvent)], "line {0}", line);
            third.GetText(-1).Should().Be("line 3");
            thirtieth!.GetText(-1).Should().Be("line 30");
        }

        code.DocumentRange.GetText(-1).Should().Be(Numbered(40));
        var caret = code.TextSelection.Should().ContainSingle().Subject;
        caret.ExpandToEnclosingUnit((int)UiaTextUnit.Line);
        caret.GetText(-1).Should().Be("line 26\n");
        var shown = code.VisibleRange.GetText(-1).Split('\n');
        (shown[0], shown[^1]).Should().Be(("line 16", "line 36"), "what shows is the lines around the caret");

        host.TextInput("x");
        Frame(host);
        tree.FrameDrawn();
        tree.TakeChanges().Should().ContainSingle().Which.Property.Should().Be(UiaProperty.ValueValue);
        tree.TakeTextEvents().Should().Equal(
            [(code, UiaCore.TextChangedEvent), (code, UiaCore.TextSelectionChangedEvent)]);
    }

    // ---- What a reader does ----------------------------------------------------------------------

    [Fact]
    public void SelectingARange_PutsTheKeyboardOnItsField_AndMovesTheFieldsSelection()
    {
        var page = new Column(gap: 8);
        page.Add(new TextEntry("Ada", _ => { }, label: "Name"));
        page.Add(new TextEntry("Lovelace", _ => { }, label: "Surname"));
        var host = Open(page);
        var tree = new UiaTree(host, () => new UiaScreen(0, 0, 1));
        tree.Read();
        host.LandOn(Field(host, "Name").Id);
        Frame(host);
        tree.FrameDrawn();
        var surname = tree.Find(Field(host, "Surname").Id)!;

        var love = surname.DocumentRange.FindText("love", backward: false, ignoreCase: true)!;
        love.Select();
        Frame(host);

        host.FocusedId.Should().Be(surname.Id, "a reader selecting text in a field puts the keyboard there");
        Field(host, "Surname").Selection.Should().Be(new TextSelection(0, 4));
        Field(host, "Surname").Value.Should().Be("Lovelace", "selecting changes no text");
    }

    [Fact]
    public unsafe void AnInterfaceThatIsNoRangeOfOurs_IsRefusedWhereARangeIsAsked_AndNeverReadAsOne()
    {
        var host = Open(new TextEntry("Ada", _ => { }, label: "Name"));
        var tree = new UiaTree(host, () => new UiaScreen(0, 0, 1));
        tree.Read();
        var element = tree.Find(Field(host, "Name").Id)!;
        var range = UiaComWrappers.Interface(element.DocumentRange, UiaVtables.TextRangeProvider);
        var simple = UiaComWrappers.Interface(element, UiaVtables.Simple);
        try
        {
            UiaVtables.IsOurRange(range).Should().BeTrue();
            UiaVtables.IsOurRange(simple).Should().BeFalse("an element's interface is a pointer UI Automation could hand back");

            var slots = *(IntPtr**)range;
            int compared;
            ((delegate* unmanaged<IntPtr, int, IntPtr, int, int*, int>)slots[5])(range, 0, simple, 0, &compared)
                .Should().Be(unchecked((int)0x80070057), "CompareEndpoints against no range of ours is an invalid argument");
            int same;
            ((delegate* unmanaged<IntPtr, IntPtr, int*, int>)slots[4])(range, simple, &same).Should().Be(0);
            same.Should().Be(0, "a range is never the same as something that is not one");
        }
        finally
        {
            Marshal.Release(range);
            Marshal.Release(simple);
        }
    }

    [Fact]
    public void SelectingInACodeSurface_IsRefused_AndLeavesTheKeyboardWhereItWas()
    {
        var controller = new eQuantic.UI.Code.CodeEditorController("let x = 1", eQuantic.UI.Code.CodeLanguages.PlainText)
        {
            SingleLine = true,
        };
        var page = new Column(gap: 8);
        page.Add(new TextEntry("Ada", _ => { }, label: "Name"));
        page.Add(new CodeSurface(new Text("let x = 1", TypeRole.BodyM), controller) { Label = "Code" });
        var host = Open(page);
        var tree = new UiaTree(host, () => new UiaScreen(0, 0, 1));
        tree.Read();
        var name = Field(host, "Name").Id;
        host.LandOn(name);
        Frame(host);
        tree.FrameDrawn();

        var code = tree.Find(Field(host, "Code").Id)!;
        var select = () => code.DocumentRange.Select();

        select.Should().Throw<COMException>().Which.HResult.Should().Be(UiaProvider.InvalidOperation);
        host.FocusedId.Should().Be(name);
    }
}
