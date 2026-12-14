using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The spreadsheet, minus the pixels — the contract both surfaces will render: Excel's selection
/// and navigation semantics, structural edits that carry their own inverse, and the TSV dialect
/// that makes copy/paste with Excel/Sheets just work. Conducted here first (a path nobody runs is
/// a path that does not work); the same source transpiles and runs on web.
/// </summary>
public class SheetControllerTests
{
    private static SheetController Sheet(int rows = 100, int cols = 26) => new(rows, cols);

    private static SheetController WithBlock(int fromRow, int fromCol, int rows, int cols)
    {
        var sheet = Sheet();
        for (var r = 0; r < rows; r++)
            for (var c = 0; c < cols; c++)
                sheet.Document.SetCell(new CellRef(fromRow + r, fromCol + c), $"r{fromRow + r}c{fromCol + c}");
        return sheet;
    }

    // ---- addressing ------------------------------------------------------------------------------

    [Fact]
    public void A1_SpeaksSpreadsheet()
    {
        new CellRef(0, 0).ToA1().Should().Be("A1");
        new CellRef(11, 1).ToA1().Should().Be("B12");
        new CellRef(0, 26).ToA1().Should().Be("AA1");
        new CellRef(99, 701).ToA1().Should().Be("ZZ100");

        CellRef.ParseA1("A1").Should().Be(new CellRef(0, 0));
        CellRef.ParseA1("AA10").Should().Be(new CellRef(9, 26));
        CellRef.ParseA1("1A").Should().BeNull();
        CellRef.ParseA1("").Should().BeNull();
    }

    [Fact]
    public void TheKey_PacksAndUnpacks()
    {
        var cell = new CellRef(123, 45);
        CellRef.FromKey(cell.Key).Should().Be(cell);
    }

    [Fact]
    public void TheLastCellOfExcelsGrid_KeepsItsValueItsAddressAndItsKey()
    {
        // Packed into an int, the key of this cell overflowed to −1 and unpacked to (0, −1), and two
        // rows 262 144 apart shared a key, so writing one overwrote the other. The browser, where the
        // key is a double, never overflowed: the two targets disagreed past row 131 071.
        var sheet = new SheetController(rows: 1_048_576, cols: CellRef.MaxCols);
        var last = new CellRef(1_048_575, 16_383);

        sheet.Document.SetCell(last, "x");
        sheet.Document.SetCell(new CellRef(0, 0), "a");
        sheet.Document.SetCell(new CellRef(262_144, 0), "b");

        sheet.Document.GetCell(last).Should().Be("x");
        last.ToA1().Should().Be("XFD1048576");
        last.Key.Should().Be(17_179_869_183L);
        CellRef.FromKey(last.Key).Should().Be(last);
        sheet.Document.GetCell(new CellRef(0, 0)).Should().Be("a");
        sheet.Document.GetCell(new CellRef(262_144, 0)).Should().Be("b");
    }

    // ---- navigation ------------------------------------------------------------------------------

    [Fact]
    public void ArrowMoves_AndShiftExtends()
    {
        var sheet = Sheet();

        sheet.Move(1, 0);
        sheet.ActiveCell.Should().Be(new CellRef(1, 0));

        sheet.Move(0, 2, extend: true);
        sheet.Selection.Should().Be(new SheetRange(new CellRef(1, 0), new CellRef(1, 2)));

        // A plain move collapses the selection — the arrow always lands somewhere single.
        sheet.Move(1, 0);
        sheet.Selection.IsSingleCell.Should().BeTrue();
    }

    [Fact]
    public void CtrlArrow_JumpsLikeExcel()
    {
        // Data in B2:D2; active on B2. Ctrl+Right → end of the block (D2); again → sheet edge.
        var sheet = Sheet();
        sheet.Document.SetCell(new CellRef(1, 1), "b");
        sheet.Document.SetCell(new CellRef(1, 2), "c");
        sheet.Document.SetCell(new CellRef(1, 3), "d");
        sheet.Selection = new SheetRange(new CellRef(1, 1));

        sheet.Move(0, 1, SheetMotion.DataEdge);
        sheet.ActiveCell.Should().Be(new CellRef(1, 3), "from inside a block it runs to the block's edge");

        sheet.Move(0, 1, SheetMotion.DataEdge);
        sheet.ActiveCell.Should().Be(new CellRef(1, 25), "past the block there is nothing, so it lands on the sheet edge");

        // From an empty cell it jumps ACROSS the gap to the next data.
        sheet.Selection = new SheetRange(new CellRef(1, 0));
        sheet.Document.SetCell(new CellRef(1, 20), "far");
        sheet.Move(0, 1, SheetMotion.DataEdge);
        sheet.ActiveCell.Should().Be(new CellRef(1, 1), "the next populated cell is where the jump lands");
    }

    [Fact]
    public void TabAndEnter_WalkAndWrapTheSelection()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(1, 1));   // A1:B2, A1 active

        sheet.Step(0, 1);   // Tab from A1 goes right to B1
        sheet.ActiveCell.Should().Be(new CellRef(0, 1));
        sheet.Selection.RowCount.Should().Be(2, "the rectangle survives the walk");

        sheet.Step(0, 1);   // right of B1 wraps to the next row's left, A2
        sheet.ActiveCell.Should().Be(new CellRef(1, 0));
        sheet.Step(0, 1);
        sheet.Step(0, 1);   // B2, then past the last cell back to the top, A1
        sheet.ActiveCell.Should().Be(new CellRef(0, 0));

        // Single cell: Enter just moves down.
        sheet.Selection = new SheetRange(new CellRef(3, 3));
        sheet.Step(1, 0);
        sheet.ActiveCell.Should().Be(new CellRef(4, 3));
    }

    [Fact]
    public void HeaderSelections_TakeWholeBands()
    {
        var sheet = Sheet(rows: 50, cols: 10);

        sheet.SelectRows(2, 4, add: false);
        sheet.Selection.RowCount.Should().Be(3);
        sheet.Selection.ColCount.Should().Be(10);

        sheet.SelectCols(1, 1, add: false);
        sheet.Selection.ColCount.Should().Be(1);
        sheet.Selection.RowCount.Should().Be(50);
    }

    // ---- cell edits ------------------------------------------------------------------------------

    [Fact]
    public void SetCell_Changes_AndUndoRestores()
    {
        var sheet = Sheet();
        var edits = 0;
        sheet.Changed = _ => edits++;

        sheet.SetCell(new CellRef(2, 2), "hello").Should().BeTrue();
        sheet.Document.GetCell(new CellRef(2, 2)).Should().Be("hello");
        sheet.SetCell(new CellRef(2, 2), "hello").Should().BeFalse("writing the same value is not an edit");

        sheet.Undo().Should().BeTrue();
        sheet.Document.GetCell(new CellRef(2, 2)).Should().Be("");
        sheet.Redo().Should().BeTrue();
        sheet.Document.GetCell(new CellRef(2, 2)).Should().Be("hello");
        edits.Should().Be(3, "set + undo + redo each announced themselves");
    }

    [Fact]
    public void Delete_ClearsTheRectangle_AsOneUndoStep()
    {
        var sheet = WithBlock(0, 0, 3, 3);
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(2, 2));

        sheet.ClearSelection().Should().BeTrue();
        sheet.Document.Cells.Should().BeEmpty();

        sheet.Undo();
        sheet.Document.Cells.Should().HaveCount(9, "one undo puts the whole rectangle back");
    }

    // ---- structure -------------------------------------------------------------------------------

    [Fact]
    public void InsertRows_ShiftsDataAndSizes()
    {
        var sheet = Sheet();
        sheet.Document.SetCell(new CellRef(5, 0), "below");
        sheet.Resize(SheetAxis.Rows, 5, 44f);

        sheet.Insert(SheetAxis.Rows, 2, count: 2);

        sheet.Document.GetCell(new CellRef(7, 0)).Should().Be("below", "data below the insert moved down");
        sheet.Document.RowHeight(7).Should().Be(44f, "its custom height moved with it");
        sheet.Document.Rows.Should().Be(102);
    }

    [Fact]
    public void DeleteCols_RemovesTheBand_AndUndoResurrectsIt()
    {
        var sheet = Sheet();
        sheet.Document.SetCell(new CellRef(0, 1), "goes");
        sheet.Document.SetCell(new CellRef(0, 3), "stays");

        sheet.Delete(SheetAxis.Cols, 1, count: 2);

        sheet.Document.GetCell(new CellRef(0, 1)).Should().Be("stays", "the survivor slid left over the removed band");
        sheet.Document.Cols.Should().Be(24);

        sheet.Undo();
        sheet.Document.GetCell(new CellRef(0, 1)).Should().Be("goes", "undo resurrects the deleted band's cells");
        sheet.Document.GetCell(new CellRef(0, 3)).Should().Be("stays");
        sheet.Document.Cols.Should().Be(26);
    }

    [Fact]
    public void Resize_IsUndoable()
    {
        var sheet = Sheet();

        sheet.Resize(SheetAxis.Cols, 0, 150f);
        sheet.Document.ColWidth(0).Should().Be(150f);

        sheet.Undo();
        sheet.Document.ColWidth(0).Should().Be(SheetDocument.DefaultColWidth);
    }

    // ---- clipboard -------------------------------------------------------------------------------

    [Fact]
    public void CopyTsv_SpeaksExcel()
    {
        var sheet = Sheet();
        sheet.Document.SetCell(new CellRef(0, 0), "name");
        sheet.Document.SetCell(new CellRef(0, 1), "price");
        sheet.Document.SetCell(new CellRef(1, 0), "has\ttab");
        sheet.Document.SetCell(new CellRef(1, 1), "say \"hi\"");
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(1, 1));

        sheet.CopyText().Should().Be("name\tprice\n\"has\ttab\"\t\"say \"\"hi\"\"\"");
    }

    [Fact]
    public void PasteTsv_LandsAtTheSelection_SelectsTheRectangle_AndUndoesAsOne()
    {
        var sheet = Sheet();
        sheet.Document.SetCell(new CellRef(2, 2), "old");
        sheet.Selection = new SheetRange(new CellRef(2, 2));

        sheet.Paste("a\tb\nc\td").Should().BeTrue();

        sheet.Document.GetCell(new CellRef(2, 2)).Should().Be("a");
        sheet.Document.GetCell(new CellRef(3, 3)).Should().Be("d");
        sheet.Selection.Should().Be(new SheetRange(new CellRef(2, 2), new CellRef(3, 3)),
            "the pasted rectangle is what ends up selected — exactly what Sheets does");

        sheet.Undo();
        sheet.Document.GetCell(new CellRef(2, 2)).Should().Be("old");
        sheet.Document.GetCell(new CellRef(3, 3)).Should().Be("");
    }

    [Fact]
    public void PasteTsv_RoundTripsWithCopy()
    {
        var source = WithBlock(0, 0, 2, 3);
        source.Selection = new SheetRange(new CellRef(0, 0), new CellRef(1, 2));
        var tsv = source.CopyText();

        var target = Sheet();
        target.Selection = new SheetRange(new CellRef(10, 5));
        target.Paste(tsv);

        target.Document.GetCell(new CellRef(10, 5)).Should().Be("r0c0");
        target.Document.GetCell(new CellRef(11, 7)).Should().Be("r1c2");
    }

    [Fact]
    public void PasteTsv_GrowsTheSheetWhenItMust()
    {
        var sheet = Sheet(rows: 3, cols: 2);
        sheet.Selection = new SheetRange(new CellRef(2, 1));

        sheet.Paste("x\ty\nz\tw");

        sheet.Document.Rows.Should().Be(4);
        sheet.Document.Cols.Should().Be(3);
        sheet.Document.GetCell(new CellRef(3, 2)).Should().Be("w");
    }

    // ---- the fill engine (Excel's little square + ⌘D/⌘R) ------------------------------------

    [Fact]
    public void Fill_TilesTheSourceBlock_InAllFourDirections()
    {
        var sheet = WithBlock(5, 5, 2, 1);   // r5c5 / r6c5

        sheet.Fill(new SheetRange(new CellRef(5, 5), new CellRef(6, 5)),
            new SheetRange(new CellRef(7, 5), new CellRef(10, 5)));
        sheet.Document.GetCell(new CellRef(7, 5)).Should().Be("r5c5", "the pattern stays in phase");
        sheet.Document.GetCell(new CellRef(8, 5)).Should().Be("r6c5");
        sheet.Document.GetCell(new CellRef(10, 5)).Should().Be("r6c5");

        sheet.Fill(new SheetRange(new CellRef(5, 5), new CellRef(6, 5)),
            new SheetRange(new CellRef(3, 5), new CellRef(4, 5)));
        sheet.Document.GetCell(new CellRef(4, 5)).Should().Be("r6c5",
            "filling UP keeps the wrap-around in phase (the row above the source is the block's last)");

        sheet.Fill(new SheetRange(new CellRef(5, 5), new CellRef(5, 5)),
            new SheetRange(new CellRef(5, 6), new CellRef(5, 8)));
        sheet.Document.GetCell(new CellRef(5, 8)).Should().Be("r5c5");

        sheet.Fill(new SheetRange(new CellRef(5, 5), new CellRef(5, 5)),
            new SheetRange(new CellRef(5, 3), new CellRef(5, 4)));
        sheet.Document.GetCell(new CellRef(5, 3)).Should().Be("r5c5");
    }

    [Fact]
    public void TheHandleDrag_PicksTheDominantAxis_AndCommitsAsOneUndo()
    {
        var sheet = WithBlock(0, 0, 1, 2);   // r0c0, r0c1
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(0, 1));

        sheet.BeginFill();
        sheet.UpdateFill(new CellRef(3, 0));            // 3 down, 0 out sideways → DOWN wins
        sheet.FillTarget.Should().Be(new SheetRange(new CellRef(1, 0), new CellRef(3, 1)));

        sheet.UpdateFill(new CellRef(0, 1));            // back inside the source
        sheet.FillTarget.Should().BeNull("inside the source there is nothing to fill");

        sheet.UpdateFill(new CellRef(2, 4));            // 2 down vs 3 right → RIGHT wins
        sheet.FillTarget.Should().Be(new SheetRange(new CellRef(0, 2), new CellRef(0, 4)));

        sheet.CommitFill().Should().BeTrue();
        sheet.Document.GetCell(new CellRef(0, 2)).Should().Be("r0c2", "a text's number counts on, as Excel's handle does (#987)");
        sheet.Document.GetCell(new CellRef(0, 3)).Should().Be("r0c3");
        sheet.Document.GetCell(new CellRef(0, 4)).Should().Be("r0c4");
        sheet.Selection.Should().Be(new SheetRange(new CellRef(0, 0), new CellRef(0, 4)),
            "the selection grows over source + fill, Excel's way");

        sheet.Undo();
        sheet.Document.GetCell(new CellRef(0, 2)).Should().Be("", "the whole drag is ONE inverse");
        sheet.Document.GetCell(new CellRef(0, 4)).Should().Be("");

        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(0, 1));
        sheet.BeginFill();
        sheet.UpdateFill(new CellRef(0, 4));
        sheet.CommitFill(swapped: true).Should().BeTrue();
        sheet.Document.GetCell(new CellRef(0, 2)).Should().Be("r0c0", "the copy swapped in tiles the block");
        sheet.Document.GetCell(new CellRef(0, 3)).Should().Be("r0c1");
        sheet.Document.GetCell(new CellRef(0, 4)).Should().Be("r0c0");
    }

    [Fact]
    public void FillDown_PoursTheFirstRow_OrTakesFromAbove()
    {
        var sheet = WithBlock(0, 0, 1, 2);
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(2, 1));
        sheet.FillDown().Should().BeTrue();
        sheet.Document.GetCell(new CellRef(2, 0)).Should().Be("r0c0");
        sheet.Document.GetCell(new CellRef(1, 1)).Should().Be("r0c1");

        var single = WithBlock(0, 0, 1, 1);
        single.Selection = new SheetRange(new CellRef(1, 0));
        single.FillDown().Should().BeTrue();
        single.Document.GetCell(new CellRef(1, 0)).Should().Be("r0c0",
            "a single-row selection takes from the row above, Excel's reading");
    }

    [Fact]
    public void FillRight_PoursTheFirstColumn_OrTakesFromTheLeft()
    {
        var sheet = WithBlock(0, 0, 2, 1);
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(1, 2));
        sheet.FillRight().Should().BeTrue();
        sheet.Document.GetCell(new CellRef(0, 2)).Should().Be("r0c0");
        sheet.Document.GetCell(new CellRef(1, 1)).Should().Be("r1c0");

        var single = WithBlock(0, 0, 1, 1);
        single.Selection = new SheetRange(new CellRef(0, 1));
        single.FillRight().Should().BeTrue();
        single.Document.GetCell(new CellRef(0, 1)).Should().Be("r0c0");
    }

    [Fact]
    public void SelectTo_StretchesFromTheAnchor_AndTheActiveCellStands()
    {
        var sheet = Sheet();
        sheet.Selection = new SheetRange(new CellRef(2, 2));

        sheet.SelectTo(new CellRef(5, 4));

        sheet.Selection.Should().Be(new SheetRange(new CellRef(2, 2), new CellRef(5, 4)));
        sheet.ActiveCell.Should().Be(new CellRef(2, 2), "shift+click never moves the active cell");
    }

    // ---- the axes as a table reads them --------------------------------------------------------

    [Fact]
    public void TheDocumentsAxes_AreSpans_AtBothEndsOfExcelsGrid()
    {
        var sheet = new SheetController(rows: 1_048_576, cols: 16_384);
        sheet.Document.SetRowHeight(0, 40);
        sheet.Document.SetRowHeight(1_048_575, 50);
        var rows = sheet.Document.RowSpans;

        rows.Count.Should().Be(1_048_576);
        rows.OffsetOf(1).Should().Be(40);
        rows.OffsetOf(2).Should().Be(68);
        rows.OffsetOf(1_048_575).Should().Be(40 + 1_048_574 * 28.0);
        rows.Total.Should().Be(40 + 1_048_574 * 28.0 + 50);
        rows.ExtentOf(1_048_575).Should().Be(50);
        rows.IndexAt(39.9).Should().Be(0);
        rows.IndexAt(40).Should().Be(1);
        rows.IndexAt(rows.Total - 1).Should().Be(1_048_575);
        rows.IndexAt(rows.Total + 100).Should().Be(1_048_575, "past the end holds the last");
        rows.IndexAt(-5).Should().Be(0, "before the start holds the first");
        sheet.Document.ColumnSpans.Count.Should().Be(16_384);
        sheet.Document.ColumnSpans.OffsetOf(16_384).Should().Be(16_384 * 96.0);
    }

    [Fact]
    public void ASizeThatChanges_IsReadAgain_ByTheSpansAlreadyHanded()
    {
        var sheet = Sheet();
        var rows = sheet.Document.RowSpans;
        rows.OffsetOf(10).Should().Be(280);

        sheet.Resize(SheetAxis.Rows, 5, 100);
        rows.OffsetOf(10).Should().Be(280 + 72);

        sheet.Insert(SheetAxis.Rows, 0);
        rows.Count.Should().Be(101);
        rows.ExtentOf(6).Should().Be(100, "the resized row moved down with the insert");
        rows.OffsetOf(11).Should().Be(280 + 28 + 72);

        sheet.Undo();
        rows.Count.Should().Be(100);
        rows.ExtentOf(5).Should().Be(100);
    }

    // ---- the active cell kept in view --------------------------------------------------------------

    [Fact]
    public void EveryCommandThatMovesTheActiveCell_RaisesTheRevealVersion_AndAPressDoesNot()
    {
        var sheet = Sheet();
        ISheetSurfaceModel model = sheet;
        var clipboard = new HeldClipboard();
        var version = sheet.RevealVersion;

        void Raised(string because)
        {
            sheet.RevealVersion.Should().BeGreaterThan(version, because);
            version = sheet.RevealVersion;
        }

        model.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, clipboard);
        Raised("an arrow");
        model.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, clipboard);
        Raised("Enter");
        model.HandleKey("ArrowDown", KeyModifiers.Command, KeyboardConvention.Standard, clipboard);
        Raised("a jump to the data's edge");
        sheet.Paste("a\tb");
        Raised("a paste");
        sheet.Document.SetCell(new CellRef(0, 0), "x");
        sheet.Selection = new SheetRange(new CellRef(0, 0), new CellRef(3, 0));
        sheet.FillDown().Should().BeTrue();
        Raised("a fill");
        sheet.Undo();
        Raised("an undo");
        sheet.Redo();
        Raised("a redo");

        model.HandlePointer(PointerPhase.Down, new Point(200, 200), KeyModifiers.None, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Up, new Point(200, 200), KeyModifiers.None, 1, PointerKind.Mouse);
        sheet.RevealVersion.Should().Be(version, "a pressed cell is under the pointer already");
    }

    [Fact]
    public void TheCellToReveal_IsTheOneTheCommandLeft_NotOneALaterDragReaches()
    {
        var sheet = Sheet();
        ISheetSurfaceModel model = sheet;

        model.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.RevealCell.Should().Be(new CellRef(1, 0));

        model.HandlePointer(PointerPhase.Down, new Point(96 + 48, 28 * 3 + 14), KeyModifiers.None, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Move, new Point(96 * 3 + 48, 28 * 9 + 14), KeyModifiers.None, 1, PointerKind.Mouse);

        sheet.Selection.Focus.Should().Be(new CellRef(9, 3));
        sheet.ActiveCell.Should().Be(new CellRef(3, 1), "the cell the drag began on stays active");
        sheet.RevealCell.Should().Be(new CellRef(1, 0), "the version the key raised still asks for the cell it left");
    }

    [Fact]
    public void PageDownAndPageUp_MoveByTheRowsShownUnderTheHeaders()
    {
        var sheet = new SheetController(rows: 200, cols: 8);
        // A window whose cells take 20 rows of 28 under a 26-point header row.
        SheetScrolls.Place(sheet, height: 26 + 20 * 28);
        ISheetSurfaceModel model = sheet;
        var version = sheet.RevealVersion;

        model.HandleKey("PageDown", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();
        sheet.ActiveCell.Should().Be(new CellRef(20, 0), "A21");
        sheet.RevealVersion.Should().BeGreaterThan(version);

        model.HandleKey("PageDown", KeyModifiers.Shift, KeyboardConvention.Standard, null).Should().BeTrue();
        sheet.Selection.Should().Be(new SheetRange(new CellRef(20, 0), new CellRef(40, 0)), "Shift keeps the anchor");
        sheet.ActiveCell.Should().Be(new CellRef(20, 0), "and the active cell");
        model.HandleKey("PageDown", KeyModifiers.Shift, KeyboardConvention.Standard, null);
        sheet.Selection.Should().Be(new SheetRange(new CellRef(20, 0), new CellRef(60, 0)), "Shift stretches from the far end");

        model.HandleKey("PageUp", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();
        sheet.ActiveCell.Should().Be(new CellRef(0, 0), "a plain PageUp moves from the active cell, A21");
        model.HandleKey("PageUp", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.ActiveCell.Should().Be(new CellRef(0, 0), "the first row holds");
    }

    [Fact]
    public void PageDown_WithNoViewport_IsNotTaken()
    {
        ISheetSurfaceModel model = Sheet();

        model.HandleKey("PageDown", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeFalse("there is no page to measure");
    }

    private sealed class HeldClipboard : ITextClipboard
    {
        public string? Held;
        public void Write(string text) => Held = text;
        public Task<string?> ReadAsync() => Task.FromResult(Held);
    }
}
