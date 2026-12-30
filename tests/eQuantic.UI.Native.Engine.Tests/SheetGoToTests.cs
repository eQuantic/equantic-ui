using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Excel's Go To and its name box (#983): what may be typed to go somewhere, the selection it lands, the
/// name box's model, and the keys that bring the keyboard to it.
/// </summary>
public class SheetGoToTests
{
    private const int ExcelRows = 1_048_576;

    private static SheetRange Range(int topRow, int leftCol, int bottomRow, int rightCol) =>
        new(new CellRef(topRow, leftCol), new CellRef(bottomRow, rightCol));

    [Theory]
    [InlineData("B7", 6, 1, 6, 1)]
    [InlineData("$B$7", 6, 1, 6, 1)]
    [InlineData("b7", 6, 1, 6, 1)]
    [InlineData(" B7 ", 6, 1, 6, 1)]
    [InlineData("B7:D9", 6, 1, 8, 3)]
    [InlineData("d9:b7", 6, 1, 8, 3)]
    [InlineData("$B$7:$D$9", 6, 1, 8, 3)]
    [InlineData("3:5", 2, 0, 4, CellRef.MaxCols - 1)]
    [InlineData("$5:3", 2, 0, 4, CellRef.MaxCols - 1)]
    [InlineData("B:D", 0, 1, ExcelRows - 1, 3)]
    [InlineData("xfd1048576", ExcelRows - 1, CellRef.MaxCols - 1, ExcelRows - 1, CellRef.MaxCols - 1)]
    public void AReference_NamesTheRangeExcelWould(string text, int top, int left, int bottom, int right)
    {
        SheetReference.TryParse(text, ExcelRows, CellRef.MaxCols, out var range).Should().BeTrue();
        range.Should().Be(Range(top, left, bottom, right));
    }

    [Theory]
    [InlineData("")]
    [InlineData("B0")]
    [InlineData("XFE1")]
    [InlineData("A1048577")]
    [InlineData("A99999999999")]
    [InlineData("1A")]
    [InlineData("A")]
    [InlineData("ABCD1")]
    [InlineData("B7:")]
    [InlineData(":")]
    [InlineData("A1:B")]
    [InlineData("Budget")]
    [InlineData("B 7")]
    public void TextThatNamesNothing_IsRefused(string text)
    {
        SheetReference.TryParse(text, ExcelRows, CellRef.MaxCols, out _).Should().BeFalse();
    }

    [Fact]
    public void AReferencePastADeclaredGrid_IsRefused()
    {
        SheetReference.TryParse("A1000", 1000, 26, out _).Should().BeTrue();
        SheetReference.TryParse("A1001", 1000, 26, out _).Should().BeFalse();
        SheetReference.TryParse("AA1", 1000, 26, out _).Should().BeFalse();
        SheetReference.TryParse("Z:AA", 1000, 26, out _).Should().BeFalse();
    }

    // ---- Go To --------------------------------------------------------------------------------------------

    [Fact]
    public void GoingFarAway_SelectsRevealsAndGivesTheGridTheKeyboard()
    {
        var sheet = new SheetController(ExcelRows, CellRef.MaxCols);
        var reveal = sheet.RevealVersion;
        var keyboard = new TestKeyboard(sheet.FocusNode);

        sheet.GoTo("xfd1048576").Should().BeTrue();

        var last = new CellRef(ExcelRows - 1, CellRef.MaxCols - 1);
        sheet.Selection.Should().Be(new SheetRange(last));
        sheet.ActiveCell.Should().Be(last);
        sheet.RevealVersion.Should().BeGreaterThan(reveal);
        sheet.RevealCell.Should().Be(last);
        keyboard.AskedFor().Should().BeSameAs(sheet.FocusNode);
    }

    [Fact]
    public void GoingToColumns_SelectsThemWithTheirFirstCellActive()
    {
        var sheet = new SheetController(200, 8);

        sheet.GoTo("B:D").Should().BeTrue();

        sheet.Selection.TopRow.Should().Be(0);
        sheet.Selection.BottomRow.Should().Be(199);
        sheet.Selection.LeftCol.Should().Be(1);
        sheet.Selection.RightCol.Should().Be(3);
        sheet.ActiveCell.Should().Be(new CellRef(0, 1));
    }

    [Fact]
    public void ANameThatNamesNothing_ChangesNothing()
    {
        var sheet = new SheetController(200, 8) { Selection = new SheetRange(new CellRef(3, 3)) };

        sheet.GoTo("B0").Should().BeFalse();

        sheet.Selection.Should().Be(new SheetRange(new CellRef(3, 3)));
    }

    [Fact]
    public void GoingSomewhereWhileEditing_CommitsFirst()
    {
        var sheet = new SheetController(200, 8) { Selection = new SheetRange(new CellRef(1, 1)) };
        sheet.HandleText("7");

        sheet.GoTo("D4");

        sheet.Document.GetCell(new CellRef(1, 1)).Should().Be("7");
        sheet.Editing.Should().BeFalse();
        sheet.ActiveCell.Should().Be(new CellRef(3, 3));
    }

    // ---- the name box's model ------------------------------------------------------------------------------

    /// <summary>A sheet at B2 whose name box has just been given the keyboard, which the grid is there to take back.</summary>
    private static (SheetController Sheet, ICodeSurfaceModel Box, TestKeyboard Keyboard) Boxed()
    {
        var sheet = new SheetController(ExcelRows, CellRef.MaxCols) { Selection = new SheetRange(new CellRef(1, 1)) };
        return (sheet, sheet.NameBox, TestKeyboard.On(sheet.NameBox.FocusNode, sheet.FocusNode));
    }

    [Fact]
    public void TakingTheKeyboard_SelectsTheAddress_AndTheFirstPressKeepsItSelected()
    {
        var (sheet, box, _) = Boxed();

        box.HandlePointer(PointerPhase.Down, new Point(12, 8), KeyModifiers.None, 1);
        box.HandlePointer(PointerPhase.Up, new Point(12, 8), KeyModifiers.None, 1);

        sheet.NameBox.Typing.Should().BeTrue();
        var entry = sheet.NameBox.Entry;
        entry.Document.Text.Should().Be("B2");
        entry.Document.TextIn(entry.Selection).Should().Be("B2", "what is typed replaces the address");
    }

    [Fact]
    public void EnterGoesWhereItWasTold_AndHandsTheKeyboardBack()
    {
        var (sheet, box, keyboard) = Boxed();

        foreach (var c in "xfd1048576") box.HandleText(c.ToString());
        box.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();

        sheet.ActiveCell.Should().Be(new CellRef(ExcelRows - 1, CellRef.MaxCols - 1));
        keyboard.AskedFor().Should().BeSameAs(sheet.FocusNode);
        sheet.NameBox.Invalid.Should().BeFalse();
    }

    [Fact]
    public void ANameThatNamesNothing_StaysInTheBox_MarkedInvalid()
    {
        var (sheet, box, _) = Boxed();

        box.HandleText("B");
        box.HandleText("0");
        box.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();

        sheet.NameBox.Invalid.Should().BeTrue();
        sheet.NameBox.Typing.Should().BeTrue();
        sheet.NameBox.Entry.Document.Text.Should().Be("B0");
        sheet.ActiveCell.Should().Be(new CellRef(1, 1));

        box.HandleText("1");
        sheet.NameBox.Invalid.Should().BeFalse("typing again clears the mark");
    }

    [Fact]
    public void LeavingTheBox_ClearsTheInvalidMark()
    {
        var (sheet, box, keyboard) = Boxed();
        box.HandleText("B0");
        box.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.NameBox.Invalid.Should().BeTrue();

        keyboard.Leaves();

        sheet.NameBox.Invalid.Should().BeFalse("at rest the box shows the address, unmarked");
    }

    [Theory]
    [InlineData(KeyModifiers.Shift)]
    [InlineData(KeyModifiers.Alt)]
    [InlineData(KeyModifiers.Command)]
    public void EnterWithAModifier_GoesThereToo(KeyModifiers modifiers)
    {
        var (sheet, box, _) = Boxed();
        box.HandleText("D4");

        box.HandleKey("Enter", modifiers, KeyboardConvention.Standard, null).Should().BeTrue();

        sheet.ActiveCell.Should().Be(new CellRef(3, 3));
        sheet.NameBox.Entry.Document.LineCount.Should().Be(1, "no line break went into the box");
    }

    [Fact]
    public void TheBox_StaysOneLine_WhateverItIsGiven()
    {
        var (sheet, box, _) = Boxed();

        box.Paste("B7\nC8").Should().BeTrue();
        box.HandleKey("ArrowDown", KeyModifiers.Shift | KeyModifiers.Alt, KeyboardConvention.Standard, null);
        box.HandleKey("ArrowDown", KeyModifiers.Shift | KeyModifiers.Alt, KeyboardConvention.Apple, null);

        sheet.NameBox.Entry.Document.LineCount.Should().Be(1, "the box draws one line, and Go To reads what it draws");
        sheet.NameBox.Entry.Document.Text.Should().Be("B7C8");
    }

    [Fact]
    public void Escape_PutsTheAddressBack_AndHandsTheKeyboardBack()
    {
        var (sheet, box, keyboard) = Boxed();
        box.HandleText("Q");

        box.HandleKey("Escape", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();

        sheet.NameBox.Typing.Should().BeFalse("the box shows the address again");
        keyboard.AskedFor().Should().BeSameAs(sheet.FocusNode);
    }

    [Fact]
    public void ADrag_IsSelecting_WhileItDrawsMoreThanOneCell()
    {
        var sheet = new SheetController(200, 8);
        ISheetSurfaceModel model = sheet;
        Point Center(int row, int col) => new(col * 96f + 48f, row * 28f + 14f);

        model.HandlePointer(PointerPhase.Down, Center(1, 1), KeyModifiers.None, 1, PointerKind.Mouse);
        sheet.Selecting.Should().BeFalse("one cell is no range");
        model.HandlePointer(PointerPhase.Move, Center(5, 3), KeyModifiers.None, 1, PointerKind.Mouse);

        sheet.Selecting.Should().BeTrue();
        sheet.Selection.RowCount.Should().Be(5);
        sheet.Selection.ColCount.Should().Be(3);

        model.HandlePointer(PointerPhase.Up, Center(5, 3), KeyModifiers.None, 1, PointerKind.Mouse);
        sheet.Selecting.Should().BeFalse();
    }

    // ---- the keys that bring the keyboard to it ---------------------------------------------------------------

    [Theory]
    [InlineData("F5", KeyModifiers.None, KeyboardConvention.Standard)]
    [InlineData("g", KeyModifiers.Command, KeyboardConvention.Standard)]
    [InlineData("F5", KeyModifiers.None, KeyboardConvention.Apple)]
    [InlineData("g", KeyModifiers.Control, KeyboardConvention.Apple)]
    public void GoTo_GivesTheNameBoxTheKeyboard_OnlyWhileOneIsPlaced(string key, KeyModifiers modifiers,
        KeyboardConvention convention)
    {
        var sheet = new SheetController(200, 8);
        ISheetSurfaceModel model = sheet;

        model.HandleKey(key, modifiers, convention, null).Should().BeFalse("with no name box the key is the host's");

        sheet.NameBox.Placed();
        var keyboard = TestKeyboard.On(sheet.FocusNode, sheet.NameBox.FocusNode);
        model.HandleKey(key, modifiers, convention, null).Should().BeTrue();
        keyboard.AskedFor().Should().BeSameAs(sheet.NameBox.FocusNode);

        sheet.NameBox.Removed();
        model.HandleKey(key, modifiers, convention, null).Should().BeFalse();
    }

    /// <summary>
    /// A cell and the name box are typed into through the code engine, and neither draws its go-to field, so its chords
    /// open none there and what is typed next is written where the person types it (#2640).
    /// </summary>
    [Theory]
    [InlineData(KeyboardConvention.Apple)]
    [InlineData(KeyboardConvention.Standard)]
    public void WhileTyping_TheCodeEnginesGoToChords_OpenNothingUnseen(KeyboardConvention convention)
    {
        var line = convention == KeyboardConvention.Apple ? KeyModifiers.Control : KeyModifiers.Command;
        var (sheet, box, keyboard) = Boxed();
        ISheetSurfaceModel model = sheet;

        keyboard.MovesTo(sheet.FocusNode);
        model.HandleText("1");
        foreach (var (key, modifiers) in new[] { ("g", line), ("o", KeyModifiers.Shift | KeyModifiers.Command) })
        {
            model.HandleKey(key, modifiers, convention, null).Should().BeFalse($"{key} in a cell is the host's");
            model.HandleText("2");
        }
        sheet.Entry.Document.Text.Should().Be("122");
        sheet.Entry.GoTo.IsOpen.Should().BeFalse();

        keyboard.MovesTo(sheet.NameBox.FocusNode);
        foreach (var (key, modifiers) in new[] { ("g", line), ("o", KeyModifiers.Shift | KeyModifiers.Command) })
        {
            box.HandleKey(key, modifiers, convention, null).Should().BeFalse($"{key} in the name box is the host's");
            box.HandleText("C");
        }
        sheet.NameBox.Entry.Document.Text.Should().Be("CC", "the address was selected, and typing replaced it");
        sheet.NameBox.Entry.GoTo.IsOpen.Should().BeFalse();
    }
}
