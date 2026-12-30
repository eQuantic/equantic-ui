using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula written with help (#989, 7d), the engine's half: every scenario of the change's three engine requirements,
/// "each reference is coloured", "Point mode writes a reference from the grid" and "F4 cycles a reference's anchors", and
/// the keys of the completion list, driven as a host drives a sheet, through <see cref="SheetController.HandleKey"/>,
/// <see cref="SheetController.HandleText"/>, <see cref="SheetController.SetComposition"/> and
/// <see cref="SheetController.HandlePointer"/>, on a real controller with a <see cref="FormulaCalculator"/>, over the
/// viewport the tests place (default cells of 96 by 28 behind headers of 44 by 26).
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class SheetFormulaEditingTests : IDisposable
{
    // The sessions answer on the UI thread: with none, at once, as a test reads them. And the scenarios are en-US's
    // (a comma separates a call's arguments) whatever culture the machine running them reads.
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;
    private readonly System.Globalization.CultureInfo _culture = System.Globalization.CultureInfo.CurrentCulture;

    public SheetFormulaEditingTests()
    {
        UiDispatcher.Current = null;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
    }

    public void Dispose()
    {
        UiDispatcher.Current = _outer;
        System.Globalization.CultureInfo.CurrentCulture = _culture;
    }

    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    /// <summary>A 40-by-12 sheet with the formula calculator, its viewport placed, <paramref name="active"/>
    /// active.</summary>
    private static SheetController Sheet(string active = "A1")
    {
        var sheet = new SheetController(40, 12, new FormulaCalculator());
        SheetScrolls.Place(sheet);
        sheet.Selection = new SheetRange(At(active));
        sheet.Entry.SignatureHelp.Delay = TimeSpan.Zero;
        return sheet;
    }

    private static void Type(SheetController sheet, string text)
    {
        foreach (var character in text) sheet.HandleText(character.ToString());
    }

    private static bool Key(SheetController sheet, string key, KeyModifiers modifiers = KeyModifiers.None,
        KeyboardConvention convention = KeyboardConvention.Standard) =>
        sheet.HandleKey(key, modifiers, convention, null);

    /// <summary>The middle of a cell, in the surface's coordinates.</summary>
    private static Point Center(string a1)
    {
        var cell = At(a1);
        return new Point(SheetScrolls.HeaderWidth + cell.Col * 96f + 48f, SheetScrolls.HeaderHeight + cell.Row * 28f + 14f);
    }

    private static void Press(SheetController sheet, Point at, KeyModifiers modifiers = KeyModifiers.None)
    {
        ISheetSurfaceModel model = sheet;
        model.HandlePointer(PointerPhase.Down, at, modifiers, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Up, at, modifiers, 1, PointerKind.Mouse);
    }

    private static string Text(SheetController sheet) => sheet.Entry.Document.Text;

    private static string Range(SheetRange? range) => range is { } r
        ? r.TopLeft.ToA1() + ":" + new CellRef(r.BottomRow, r.RightCol).ToA1()
        : "none";

    // ---- each reference is coloured ----------------------------------------------------------------

    [Fact]
    public void ThreeReferences_AreMarked_TheSameRangeInTheSameTint()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1+B2:C3+$A$1");

        sheet.EntryReferences.Select(mark => (Range(mark.Range), mark.Tint))
            .Should().Equal(("A1:A1", 0), ("B2:C3", 1), ("A1:A1", 0));
        sheet.EntryReferences.Select(mark => sheet.Entry.Document.TextIn(new CodeRange(mark.Span.Start, mark.Span.End)))
            .Should().Equal("A1", "B2:C3", "$A$1");
    }

    [Fact]
    public void AnUnfinishedFormula_IsMarked()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=SUM(A1,");

        sheet.EntryReferences.Select(mark => (Range(mark.Range), mark.Tint)).Should().Equal(("A1:A1", 0));
    }

    [Fact]
    public void NothingIsMarked_WithoutALeadingEquals()
    {
        var sheet = Sheet("D5");
        Type(sheet, "A1+B1");

        sheet.EntryReferences.Should().BeEmpty();
        sheet.Pointed.Should().BeNull();
    }

    [Fact]
    public void TheMarks_AreReadOncePerText()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1");

        sheet.EntryReferences.Should().BeSameAs(sheet.EntryReferences, "the grid and both views read one answer per text");
        Type(sheet, "+B1");
        sheet.EntryReferences.Should().HaveCount(2);
    }

    // ---- Point mode, by key -----------------------------------------------------------------------

    [Fact]
    public void ArrowsAndShift_PointAReference_FromTheEditedCell()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=");

        Key(sheet, "ArrowDown").Should().BeTrue();
        Text(sheet).Should().Be("=B2");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Range(sheet.Pointed).Should().Be("B2:B2");

        Key(sheet, "ArrowDown", KeyModifiers.Shift);
        Text(sheet).Should().Be("=B2:B3");
        Range(sheet.Pointed).Should().Be("B2:B3");
        sheet.Editing.Should().BeTrue();
        sheet.ActiveCell.Should().Be(At("B1"), "the edited cell never moves while a reference is pointed");
    }

    [Fact]
    public void ShiftOnTheFirstArrow_IsARangeAnchoredAtTheEditedCell()
    {
        var sheet = Sheet("D2");
        Type(sheet, "=");

        Key(sheet, "ArrowDown", KeyModifiers.Shift);

        Text(sheet).Should().Be("=D2:D3");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Range(sheet.Pointed).Should().Be("D2:D3");
    }

    [Fact]
    public void ASecondPoint_StartsFromTheEditedCell()
    {
        var sheet = Sheet("B2");
        Type(sheet, "=");
        Key(sheet, "ArrowDown");
        Key(sheet, "ArrowDown", KeyModifiers.Shift);

        Type(sheet, "+");
        sheet.EditMode.Should().Be(SheetEditMode.Enter, "text typed leaves the reference written and Point mode");
        Key(sheet, "ArrowDown");

        Text(sheet).Should().Be("=B3:B4+B3");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
    }

    [Fact]
    public void AnArrowAfterASeparator_WritesTheNeighbour()
    {
        var sheet = Sheet("D2");
        Type(sheet, "=SUM(1,2,3,");

        Key(sheet, "ArrowLeft");

        Text(sheet).Should().Be("=SUM(1,2,3,C2");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
    }

    [Fact]
    public void CommandAndAnArrow_PointAtTheDatasEdge()
    {
        var sheet = Sheet("A1");
        sheet.SetCell(At("B2"), "1");
        sheet.SetCell(At("B3"), "2");
        sheet.SetCell(At("B4"), "3");
        sheet.Selection = new SheetRange(At("A2"));
        Type(sheet, "=");
        Key(sheet, "ArrowRight");

        Key(sheet, "ArrowDown", KeyModifiers.Command | KeyModifiers.Shift);

        Text(sheet).Should().Be("=B2:B4");
    }

    [Fact]
    public void TheGrid_RevealsThePointedCell()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=");
        var version = sheet.RevealVersion;

        Key(sheet, "ArrowDown");

        sheet.RevealVersion.Should().BeGreaterThan(version);
        sheet.RevealCell.Should().Be(At("B2"));
    }

    [Fact]
    public void NoSlot_NoPoint_AnArrowCommitsAndMoves()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=5");

        Key(sheet, "ArrowDown");

        sheet.Editing.Should().BeFalse();
        sheet.Document.GetCell(At("B1")).Should().Be("=5");
        sheet.ActiveCell.Should().Be(At("B2"));
    }

    [Fact]
    public void InEditMode_AnArrowMovesTheCaret_AndWritesNothing()
    {
        var sheet = Sheet("B1");
        Key(sheet, "F2");
        Type(sheet, "=");

        Key(sheet, "ArrowLeft");

        Text(sheet).Should().Be("=");
        sheet.EditMode.Should().Be(SheetEditMode.Edit);
    }

    [Fact]
    public void F2_LeavesPointMode_ForEditMode()
    {
        var sheet = Sheet("C3");
        Type(sheet, "=");
        Key(sheet, "ArrowRight");
        Text(sheet).Should().Be("=D3");

        Key(sheet, "F2");
        Key(sheet, "ArrowLeft");

        sheet.EditMode.Should().Be(SheetEditMode.Edit);
        Text(sheet).Should().Be("=D3", "nothing was written");
        sheet.Entry.Caret.Should().Be(new CodePosition(0, 2), "the caret stands between D and 3");
        sheet.Pointed.Should().BeNull();
    }

    [Fact]
    public void BackspaceInPointMode_EndsIt_TheEntryTakingTheKey()
    {
        var sheet = Sheet("C3");
        Type(sheet, "=");
        Key(sheet, "ArrowRight");

        Key(sheet, "Backspace");

        Text(sheet).Should().Be("=D");
        sheet.EditMode.Should().Be(SheetEditMode.Enter);
    }

    [Fact]
    public void ACompositionInsideAFormulasText_LeavesTheReferenceInItsTone()
    {
        var sheet = Sheet("A2");
        Type(sheet, "=");
        Key(sheet, "ArrowRight");
        Text(sheet).Should().Be("=B2");
        sheet.EditMode.Should().Be(SheetEditMode.Point);

        Type(sheet, "&\"");
        sheet.EditMode.Should().Be(SheetEditMode.Enter, "text typed leaves the reference written and Point mode");
        sheet.SetComposition("あ");
        sheet.HandleText("あ");
        Type(sheet, "\"");

        Text(sheet).Should().Be("=B2&\"あ\"");
        sheet.EditMode.Should().Be(SheetEditMode.Enter);
        // B2 keeps the first tone, and the text is no reference: the cell's ink.
        sheet.EntryReferences.Select(mark => (sheet.Entry.Document.TextIn(new CodeRange(mark.Span.Start, mark.Span.End)), mark.Tint))
            .Should().Equal(("B2", 0));
    }

    [Fact]
    public void TheModes_KeepTheirNumbers()
    {
        ((int)SheetEditMode.Enter).Should().Be(0);
        ((int)SheetEditMode.Edit).Should().Be(1);
        ((int)SheetEditMode.Point).Should().Be(2);
    }

    // ---- Point mode, by the pointer ---------------------------------------------------------------

    [Fact]
    public void APressAfterAnOperator_WritesTheCell_AndEnterCommitsIntoTheEditedCell()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=B2:B3+");

        Press(sheet, Center("D4"));

        Text(sheet).Should().Be("=B2:B3+D4");
        sheet.Editing.Should().BeTrue();
        sheet.ActiveCell.Should().Be(At("B1"));
        sheet.EditMode.Should().Be(SheetEditMode.Point);

        Key(sheet, "Enter");
        sheet.Document.GetCell(At("B1")).Should().Be("=B2:B3+D4");
    }

    [Fact]
    public void ADrag_WritesTheRangeItCovers()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=SUM(");
        ISheetSurfaceModel model = sheet;

        model.HandlePointer(PointerPhase.Down, Center("C2"), KeyModifiers.None, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Move, Center("C4"), KeyModifiers.None, 1, PointerKind.Mouse).Should().BeTrue();
        model.HandlePointer(PointerPhase.Move, Center("C5"), KeyModifiers.None, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Up, Center("C5"), KeyModifiers.None, 1, PointerKind.Mouse).Should().BeTrue();

        Text(sheet).Should().Be("=SUM(C2:C5");
        Range(sheet.Pointed).Should().Be("C2:C5");
        sheet.Selection.Should().Be(new SheetRange(At("A1")), "the grid's selection never moved");
    }

    [Fact]
    public void APressInEditMode_WithTheCaretAtASlot_WritesTheCell()
    {
        var sheet = Sheet("B1");
        Key(sheet, "F2");
        Type(sheet, "=D3+");
        sheet.EditMode.Should().Be(SheetEditMode.Edit);

        Press(sheet, Center("F5"));

        Text(sheet).Should().Be("=D3+F5");
    }

    [Fact]
    public void APressOnAColumnHeader_WritesTheWholeColumn()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=");

        Press(sheet, new Point(SheetScrolls.HeaderWidth + 5 * 96f + 48f, 10));

        Text(sheet).Should().Be("=F:F");
        Range(sheet.Pointed).Should().Be("F1:F40");
    }

    [Fact]
    public void APressOnARowNumber_WritesTheWholeRow()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=");

        Press(sheet, new Point(10, SheetScrolls.HeaderHeight + 2 * 28f + 14f));

        Text(sheet).Should().Be("=3:3");
    }

    [Fact]
    public void AShiftPress_StretchesThePointedReference()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=");
        Press(sheet, Center("C2"));

        Press(sheet, Center("D4"), KeyModifiers.Shift);

        Text(sheet).Should().Be("=C2:D4");
    }

    [Fact]
    public void ASecondPressInPointMode_ReplacesThePointedReference()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=");
        Press(sheet, Center("C2"));

        Press(sheet, Center("E7"));

        Text(sheet).Should().Be("=E7");
    }

    [Fact]
    public void APressWithNoSlot_Commits_AndSelectsThePressedCell()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=5");

        Press(sheet, Center("F5"));

        sheet.Editing.Should().BeFalse();
        sheet.Document.GetCell(At("B1")).Should().Be("=5");
        sheet.ActiveCell.Should().Be(At("F5"));
    }

    [Fact]
    public void APressFromTheFormulaBar_WritesTheCell_AndTheBarKeepsTheKeyboard()
    {
        var sheet = Sheet("B1");
        var keyboard = TestKeyboard.On(sheet.FormulaBar.FocusNode, sheet.FocusNode);
        sheet.FormulaBar.HandleText("=");
        sheet.FormulaBar.HandleText("1");
        sheet.FormulaBar.HandleText("+");
        keyboard.MovesTo(sheet.FocusNode);

        Press(sheet, Center("C3"));

        Text(sheet).Should().Be("=1+C3");
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
        keyboard.AskedFor().Should().BeSameAs(sheet.FormulaBar.FocusNode, "the bar asks for the keyboard back");
        keyboard.MovesTo(sheet.FormulaBar.FocusNode);
        sheet.FormulaBar.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);
        Text(sheet).Should().Be("=1+C4", "an arrow in Point mode moves the pointed cell, from the bar as from the cell");
    }

    /// <summary>A press on the grid moves the keyboard off the bar before the sheet hears it, and the bar's blur closes the
    /// entry's hint: the press that points a reference into the call being written is the call's, so its hint stays, and
    /// the comma that follows moves it on (#989). A blur that no press would point from still closes it.</summary>
    [Fact]
    public void APressFromTheFormulaBar_ThatPoints_KeepsTheHintOfTheCall()
    {
        var sheet = Sheet("B1");
        var keyboard = TestKeyboard.On(sheet.FormulaBar.FocusNode);
        foreach (var character in "=SUM(") sheet.FormulaBar.HandleText(character.ToString());
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();

        ((ISheetSurfaceModel)sheet).PressBegins();
        keyboard.Leaves();
        Press(sheet, Center("C3"));

        Text(sheet).Should().Be("=SUM(C3");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue("the press pointed into the call, which the hint explains still");
        sheet.FormulaBar.HandleText(",");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();
        sheet.Entry.SignatureHelp.ActiveParameter.Should().Be(1, "the comma moves the hint on, as it does from the cell");

        // Where no press would point, the keyboard leaving the bar closes the hint, as it always did.
        var literal = Sheet("B1");
        var other = TestKeyboard.On(literal.FormulaBar.FocusNode);
        foreach (var character in "=SUM(1") literal.FormulaBar.HandleText(character.ToString());
        literal.Entry.SignatureHelp.IsOpen.Should().BeTrue();
        other.Leaves();
        literal.Entry.SignatureHelp.IsOpen.Should().BeFalse("a press after a literal points nothing: the hint goes with the keyboard");
    }

    /// <summary>The keyboard leaves the bar for many things that point nothing: a press on another control or on the name
    /// box, another window, the platform's hide-keyboard key. Each closes the hint of the call, as the cell's view does when it
    /// loses the keyboard, though a press on the grid WOULD point into the call at that moment (#989).</summary>
    [Fact]
    public void TheKeyboardLeavingTheBar_ClosesTheHint_ForWhateverItWentTo()
    {
        var sheet = Sheet("B1");
        var keyboard = TestKeyboard.On(sheet.FormulaBar.FocusNode);
        foreach (var character in "=SUM(") sheet.FormulaBar.HandleText(character.ToString());
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();

        keyboard.Leaves();

        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse("nothing pressed the grid: the call is not the one being written");
        sheet.Editing.Should().BeTrue("leaving the bar keeps the entry open");
    }

    /// <summary>What the sheet remembered of the bar's hint when a press began is for that press and no other: once it is over, a
    /// later press that points, after the keyboard left the bar for another reason, brings nothing back (#989).</summary>
    [Fact]
    public void WhatAPressRemembered_EndsWithThePress()
    {
        var sheet = Sheet("B1");
        var keyboard = TestKeyboard.On(sheet.FormulaBar.FocusNode);
        foreach (var character in "=SUM(") sheet.FormulaBar.HandleText(character.ToString());
        ((ISheetSurfaceModel)sheet).PressBegins();
        keyboard.Leaves();
        Press(sheet, Center("C3"));
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue("the press pointed into the call");

        keyboard.MovesTo(sheet.FormulaBar.FocusNode);
        sheet.FormulaBar.HandleText(",");
        keyboard.Leaves();
        Press(sheet, Center("D4"));

        Text(sheet).Should().Be("=SUM(C3,D4", "the second press points too");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse("the keyboard left the bar for another reason, and the first press is over");
    }

    /// <summary>The keyboard left the bar for something that is no press of the grid (a page's field, another window), and a
    /// press on the grid points a reference into the call later: the hint stays closed, as the cell's does, and no press
    /// the blur did not belong to brings it back (#989).</summary>
    [Fact]
    public void ABlurNoPressOfTheGridCaused_ClosesTheHintForGood_ThoughALaterPressPoints()
    {
        var sheet = Sheet("B1");
        var keyboard = TestKeyboard.On(sheet.FormulaBar.FocusNode);
        foreach (var character in "=SUM(") sheet.FormulaBar.HandleText(character.ToString());
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();

        keyboard.Leaves();
        Press(sheet, Center("C3"));

        Text(sheet).Should().Be("=SUM(C3", "the press still points");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse("the keyboard left the bar for another reason than this press");
    }

    // ---- F4 ---------------------------------------------------------------------------------------

    [Fact]
    public void F4_CyclesTheReference_SelectedEachTime()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1");
        var seen = new List<string>();
        for (var press = 0; press < 4; press++)
        {
            Key(sheet, "F4").Should().BeTrue();
            seen.Add(Text(sheet) + " [" + sheet.Entry.Document.TextIn(sheet.Entry.Selection) + "]");
        }

        seen.Should().Equal("=$A$1 [$A$1]", "=A$1 [A$1]", "=$A1 [$A1]", "=A1 [A1]");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void F4OnATypedRange_CyclesTheEndAtTheCaret_InEnterModeAndInEditMode(bool edit)
    {
        var sheet = Sheet("D5");
        if (edit) Key(sheet, "F2");
        Type(sheet, "=A1:B2");
        var seen = new List<string>();
        for (var press = 0; press < 4; press++)
        {
            Key(sheet, "F4");
            seen.Add(Text(sheet));
        }

        seen.Should().Equal("=A1:$B$2", "=A1:B$2", "=A1:$B2", "=A1:B2");
    }

    [Fact]
    public void F4OnAPointedRange_CyclesItWhole_StillPointing()
    {
        var sheet = Sheet("C20");
        Type(sheet, "=");
        Key(sheet, "ArrowDown");
        Key(sheet, "ArrowDown", KeyModifiers.Shift);
        Key(sheet, "ArrowRight", KeyModifiers.Shift);
        Text(sheet).Should().Be("=C21:D22");

        Key(sheet, "F4");

        Text(sheet).Should().Be("=$C$21:$D$22");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Range(sheet.Pointed).Should().Be("C21:D22");
    }

    [Fact]
    public void TypingAfterF4_ReplacesWhatItChanged()
    {
        var sheet = Sheet("D5");
        Key(sheet, "F2");
        Type(sheet, "=A1+B1");
        sheet.Entry.Selection = new CodeRange(new CodePosition(0, 2));

        Key(sheet, "F4");
        Type(sheet, "X");

        Text(sheet).Should().Be("=X+B1");
    }

    [Fact]
    public void F4WithTheCaretInsideAReference_CyclesThatOne()
    {
        var sheet = Sheet("D5");
        Key(sheet, "F2");
        Type(sheet, "=A1+B2");
        sheet.Entry.Selection = new CodeRange(new CodePosition(0, 5));

        Key(sheet, "F4");

        Text(sheet).Should().Be("=A1+$B$2");
    }

    [Fact]
    public void F4OverASelection_CyclesEveryReference_AsOneUndoOfTheEntry()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1+B2");
        sheet.Entry.Selection = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 6));

        Key(sheet, "F4");
        Text(sheet).Should().Be("=$A$1+$B$2");

        Key(sheet, "z", KeyModifiers.Command);
        Text(sheet).Should().Be("=A1+B2");
        sheet.Editing.Should().BeTrue();
    }

    [Fact]
    public void F4OverASelectionOfMixedStates_FollowsTheFirst()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1:$B$2");
        sheet.Entry.Selection = new CodeRange(new CodePosition(0, 1), new CodePosition(0, 8));

        Key(sheet, "F4");

        Text(sheet).Should().Be("=$A$1:$B$2");
    }

    [Fact]
    public void F4AtRest_IsNotTheSheets()
    {
        var sheet = Sheet("D5");

        Key(sheet, "F4").Should().BeFalse();
        Key(sheet, "t", KeyModifiers.Command, KeyboardConvention.Apple).Should().BeFalse();
    }

    [Fact]
    public void AMacsChord_CommandT_CyclesTheReference()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1");

        Key(sheet, "t", KeyModifiers.Command, KeyboardConvention.Apple).Should().BeTrue();

        Text(sheet).Should().Be("=$A$1");
    }

    [Fact]
    public void F4InAPlainEntry_IsNotClaimed()
    {
        var sheet = Sheet("D5");
        Type(sheet, "A1");

        Key(sheet, "F4").Should().BeFalse();
        Text(sheet).Should().Be("A1");
    }

    // ---- the list's keys --------------------------------------------------------------------------

    [Fact]
    public void Co_OpensTheList_AndTabWritesTheName()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=co");

        sheet.Entry.Completion.IsOpen.Should().BeTrue();
        sheet.Entry.Completion.Items.Select(match => match.Item.Label)
            .Should().Equal("COLUMN", "COLUMNS", "CONCAT", "CONCATENATE", "COUNT", "COUNTA", "COUNTBLANK", "COUNTIF", "COUNTIFS");

        Key(sheet, "Tab");

        Text(sheet).Should().Be("=COLUMN(");
        sheet.Editing.Should().BeTrue("Tab takes the name and commits nothing");
        sheet.ActiveCell.Should().Be(At("D5"));
    }

    [Fact]
    public void TabWritingTheName_OpensItsHint_AndASeparatorMovesIt()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=conc");
        Key(sheet, "ArrowDown");

        Key(sheet, "Tab");

        Text(sheet).Should().Be("=CONCATENATE(");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue("Excel shows the hint as soon as Tab writes the name");
        sheet.Entry.SignatureHelp.Signature!.Label.Should().StartWith("CONCATENATE(text1");
        sheet.Entry.SignatureHelp.ActiveParameter.Should().Be(0);

        Type(sheet, "B2,");

        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();
        sheet.Entry.SignatureHelp.ActiveParameter.Should().Be(1);
    }

    [Fact]
    public void AnArrowInTheList_MovesInIt_AndPointsNothing()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=co");

        Key(sheet, "ArrowDown");

        sheet.Entry.Completion.Selected.Should().Be(1, "COLUMNS is selected");
        Text(sheet).Should().Be("=co");
        sheet.EditMode.Should().Be(SheetEditMode.Enter);
        sheet.Editing.Should().BeTrue();
    }

    /// <summary>A list nobody sees takes no key (#1024): with its cell out of sight, the arrow means what it means in a cell
    /// being entered, and commits it.</summary>
    [Fact]
    public void AnArrow_WithTheListOutOfSight_CommitsTheCell()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=co");
        sheet.Entry.Completion.IsOpen.Should().BeTrue();
        sheet.Entry.Completion.IsDrawn = false;

        Key(sheet, "ArrowDown");

        sheet.Editing.Should().BeFalse();
        sheet.ActiveCell.Should().Be(At("D6"));
    }

    [Fact]
    public void EscapeWithTheList_ClosesOnlyTheList()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=co");

        Key(sheet, "Escape");

        sheet.Entry.Completion.IsOpen.Should().BeFalse();
        sheet.Editing.Should().BeTrue();
        Text(sheet).Should().Be("=co");
    }

    [Fact]
    public void EnterWithTheList_CommitsTheCell()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=co");

        Key(sheet, "Enter");

        sheet.Editing.Should().BeFalse();
        sheet.Document.GetCell(At("D5")).Should().Be("=CO");
    }

    [Fact]
    public void TheEntrysCall_StartsAtTheNameTheHintExplains()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=A1+SUM(1,");

        sheet.EntryCallStart.Should().Be(new CodePosition(0, 4));

        Sheet("D6").EntryCallStart.Should().BeNull("nothing is edited");
    }

    [Fact]
    public void TheHint_ShowsTheCallBeingTyped()
    {
        var sheet = Sheet("D5");
        Type(sheet, "=SUM(1,");

        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();
        sheet.Entry.SignatureHelp.Signature!.Label.Should().Be("SUM(number1, [number2], ...)");
        sheet.Entry.SignatureHelp.ActiveParameter.Should().Be(1);
    }

    [Fact]
    public void TheSessions_BuildEveryViewAgain_WhenTheyAnswer()
    {
        var sheet = Sheet("D5");
        var refreshed = 0;
        sheet.Refreshed += () => refreshed++;

        Type(sheet, "=co");

        refreshed.Should().BeGreaterThan(0, "a list that opened is drawn by a build the controller asks for");
    }

    [Fact]
    public void APlainEntry_OpensNoList()
    {
        var sheet = Sheet("D5");
        Type(sheet, "co");

        sheet.Entry.Completion.IsOpen.Should().BeFalse();
    }

    // ---- the calculator the document holds NOW (review of #2210) -----------------------------------

    [Fact]
    public void ACalculatorSetAfterTheController_HelpsTheEntry()
    {
        var sheet = new SheetController(40, 12);
        SheetScrolls.Place(sheet);
        sheet.Entry.SignatureHelp.Delay = TimeSpan.Zero;
        sheet.Document.Calculator = new FormulaCalculator();

        Type(sheet, "=co");
        sheet.Entry.Completion.IsOpen.Should().BeTrue("the list asks the calculator the document holds when it is asked");
        Key(sheet, "Tab");
        Text(sheet).Should().Be("=COLUMN(");
        Key(sheet, "Escape");
        Key(sheet, "Escape");

        Type(sheet, "=SUM(");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();
    }

    [Fact]
    public void ACalculatorTakenAway_TakesItsHelpAway()
    {
        var sheet = Sheet("D5");
        sheet.Document.Calculator = null;

        Type(sheet, "=co");
        sheet.Entry.Completion.IsOpen.Should().BeFalse("a sheet with no calculator completes no name");
        Key(sheet, "Tab");
        Text(sheet).Should().NotContain("COLUMN");
        Key(sheet, "Escape");

        Type(sheet, "=SUM(");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse("and hints no call");
    }

    [Fact]
    public void ACalculatorReplaced_HelpsWithItsOwnCatalogue()
    {
        var sheet = Sheet("D5");
        sheet.Document.Calculator = new FormulaCalculator(FormulaCatalog.Empty);

        Type(sheet, "=co");

        sheet.Entry.Completion.IsOpen.Should().BeFalse("the new calculator's catalogue names nothing");
    }

    // ---- Point mode ends on any edit the entry did not make by pointing ------------------------------

    [Fact]
    public void APaste_LeavesPointMode_TheTextItBroughtIsNotTheReference()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=");
        Key(sheet, "ArrowDown");
        Text(sheet).Should().Be("=B2");

        sheet.Paste("*2");

        Text(sheet).Should().Be("=B2*2");
        sheet.EditMode.Should().Be(SheetEditMode.Enter);
        sheet.Pointed.Should().BeNull();
        Key(sheet, "ArrowDown");
        sheet.Document.GetCell(At("B1")).Should().Be("=B2*2", "the arrow moves from where the pasted text left the caret");
    }

    [Fact]
    public void ACut_LeavesPointMode_TheSpanItPointedIsGone()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=SUM()");
        Key(sheet, "F2");
        Key(sheet, "ArrowLeft");
        Press(sheet, Center("C3"));
        Text(sheet).Should().Be("=SUM(C3)");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Key(sheet, "F4");
        Text(sheet).Should().Be("=SUM($C$3)");
        sheet.Entry.Document.TextIn(sheet.Entry.Selection).Should().Be("$C$3", "F4 leaves the pointed reference selected");

        sheet.Cut().Should().Be("$C$3");

        Text(sheet).Should().Be("=SUM()");
        sheet.EditMode.Should().NotBe(SheetEditMode.Point, "the text the span stood for is gone");
        sheet.Pointed.Should().BeNull();
        Key(sheet, "ArrowDown");
        Text(sheet).Should().Be("=SUM(B2)", "the arrow points the cell below the edited one, the call's parenthesis kept");
    }

    [Fact]
    public void AnAltEnter_LeavesPointMode()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=");
        Key(sheet, "ArrowDown");

        Key(sheet, "Enter", KeyModifiers.Alt);

        sheet.EditMode.Should().Be(SheetEditMode.Enter);
        sheet.Pointed.Should().BeNull();
        Text(sheet).Should().Be("=B2\n");
    }

    [Fact]
    public void TheDateChord_LeavesPointMode()
    {
        var sheet = Sheet("B1");
        sheet.Document.Now = () => new DateTime(2026, 12, 13);
        Type(sheet, "=");
        Key(sheet, "ArrowDown");

        sheet.TypeNow(false);

        sheet.EditMode.Should().Be(SheetEditMode.Enter);
        sheet.Pointed.Should().BeNull();
        Text(sheet).Should().StartWith("=B2").And.HaveLength(3 + sheet.Document.Now().ToString("d").Length);
    }

    // ---- a touch tap points -----------------------------------------------------------------------

    private static void Tap(SheetController sheet, Point at)
    {
        ISheetSurfaceModel model = sheet;
        model.HandlePointer(PointerPhase.Down, at, KeyModifiers.None, 1, PointerKind.Touch);
        model.HandlePointer(PointerPhase.Up, at, KeyModifiers.None, 1, PointerKind.Touch);
    }

    [Fact]
    public void ATouchTapOnACell_PointsItsReference()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=SUM(");

        Tap(sheet, Center("C2"));

        Text(sheet).Should().Be("=SUM(C2");
        sheet.Editing.Should().BeTrue("a tap where an operand may start points, as a mouse press does");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Range(sheet.Pointed).Should().Be("C2:C2");
    }

    [Fact]
    public void ATouchTapOnAColumnHeader_PointsTheWholeColumn()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=");

        Tap(sheet, new Point(SheetScrolls.HeaderWidth + 5 * 96f + 48f, 10));

        Text(sheet).Should().Be("=F:F");
        sheet.Editing.Should().BeTrue();
    }

    [Fact]
    public void ATouchTapWithNoSlot_Commits_AndSelectsTheCell()
    {
        var sheet = Sheet("B1");
        Type(sheet, "=5");

        Tap(sheet, Center("F5"));

        sheet.Editing.Should().BeFalse();
        sheet.Document.GetCell(At("B1")).Should().Be("=5");
        sheet.ActiveCell.Should().Be(At("F5"));
    }

    [Fact]
    public void ATouchTap_DoesNotLeaveAPointingDragInFlight()
    {
        var sheet = Sheet("A1");
        Type(sheet, "=SUM(");
        Tap(sheet, Center("C2"));
        ISheetSurfaceModel model = sheet;

        model.HandlePointer(PointerPhase.Move, Center("C5"), KeyModifiers.None, 1, PointerKind.Touch)
            .Should().BeFalse("the finger lifted: a move afterwards stretches nothing");

        Text(sheet).Should().Be("=SUM(C2");
    }

    // ---- a selection in the entry is what a pointed reference replaces ---------------------------------

    private void SelectIn(SheetController sheet, int from, int to) =>
        sheet.Entry.Selection = new CodeRange(new CodePosition(0, from), new CodePosition(0, to));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APress_ReplacesASelectedReference_WhicheverWayItWasSelected(bool backwards)
    {
        var sheet = Sheet("B1");
        Type(sheet, "=A1+B2");
        Key(sheet, "F2");
        if (backwards) SelectIn(sheet, 6, 4);
        else SelectIn(sheet, 4, 6);

        Press(sheet, Center("D4"));

        Text(sheet).Should().Be("=A1+D4");
        sheet.Editing.Should().BeTrue();
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Range(sheet.Pointed).Should().Be("D4:D4");
    }

    [Fact]
    public void AnArrow_ReplacesASelectedReference()
    {
        var sheet = Sheet("E5");
        Type(sheet, "=A1+B2");
        SelectIn(sheet, 4, 6);

        Key(sheet, "ArrowDown").Should().BeTrue();

        Text(sheet).Should().Be("=A1+E6");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
    }

    [Fact]
    public void ASelectionInsideAReference_IsNoSlot_APressCommits()
    {
        const int from = 5, to = 6;
        var sheet = Sheet("B1");
        Type(sheet, "=A1+B2");
        Key(sheet, "F2");
        SelectIn(sheet, from, to);

        Press(sheet, Center("D4"));

        sheet.Editing.Should().BeFalse();
        sheet.Document.GetCell(At("B1")).Should().Be("=A1+B2");
        sheet.ActiveCell.Should().Be(At("D4"));
    }

    // ---- the range operator is a place an operand starts ------------------------------------------------

    [Fact]
    public void AnArrowAfterAColon_PointsTheRangesEnd()
    {
        var sheet = Sheet("B5");
        Type(sheet, "=SUM(A1:");

        Key(sheet, "ArrowDown").Should().BeTrue();

        Text(sheet).Should().Be("=SUM(A1:B6");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
    }

    [Fact]
    public void APressAfterAColon_PointsTheRangesEnd()
    {
        var sheet = Sheet("A10");
        Type(sheet, "=SUM(A1:");

        Press(sheet, Center("B5"));

        Text(sheet).Should().Be("=SUM(A1:B5");
        sheet.Editing.Should().BeTrue();
    }

    // ---- the list's keys are claimed while it shows ------------------------------------------------------

    [Theory]
    [InlineData("ArrowDown")]
    [InlineData("ArrowUp")]
    [InlineData("PageDown")]
    [InlineData("PageUp")]
    public void WithOneItemInTheList_ItsKeysAreStillClaimed(string key)
    {
        var sheet = Sheet("D5");
        Type(sheet, "=PROD");
        sheet.Entry.Completion.IsOpen.Should().BeTrue();
        sheet.Entry.Completion.Items.Should().HaveCount(1, "PRODUCT is the one name that starts so");

        Key(sheet, key).Should().BeTrue("the list shows, so its keys are its own and the host keeps its caret");

        sheet.Editing.Should().BeTrue();
        Text(sheet).Should().Be("=PROD");
        sheet.ActiveCell.Should().Be(At("D5"));
    }
}
