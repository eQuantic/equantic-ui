using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// References follow the grid in the browser's twin as they do in .NET (#989, 7c): the scenarios of the
/// <c>spreadsheet-formulas</c> requirements, written as operation scripts, run over a <c>SheetController</c> with the
/// formula calculator in .NET and in the twin, in four cultures, and every cell's input, what it shows and its value are
/// compared after each step and after each undo and redo. The twin is built as an app's build builds it
/// (<see cref="FormulaTwin"/>): the package's sources through eqc, the engine from the runtime. Not rows of
/// <c>formulas.fixture.tsv</c>, whose workbook Excel saved and whose every row it must save again.
/// <para>
/// And agreement is not correctness (PROVING 9): a few of the answers both sides share are pinned to what the requirements
/// say, so a probe that read both sides wrong in the same way still fails.
/// </para>
/// </summary>
public class FormulaStructureTwinTests
{
    private static readonly string[] Cultures = ["en-US", "pt-BR", "de-DE", "fr-FR"];

    private const string Reach = "StructureProbe.Run().Count.ToString()";

    /// <summary>
    /// The scripts, one per scenario, each an operation and its arguments. Cells are A1 addresses; <c>insert</c> and
    /// <c>delete</c> take the axis, the 0-based line and the count, and <c>resize</c> the axis, the line and the size;
    /// <c>size</c> answers the sheet's lines, how many cells it holds and the size of a row and a column; <c>fill</c> drags the handle from the selection to a
    /// cell; <c>copy</c> and <c>cut</c> keep the clipboard's text for <c>paste</c>, and <c>pastetext</c> pastes other text.
    /// </summary>
    private const string Probe =
        """
        using System.Collections.Generic;
        using System.Globalization;
        using eQuantic.UI.Sheet;
        using eQuantic.UI.Sheet.Formulas;

        namespace Probe;

        public sealed class StructureScript
        {
            private SheetController _sheet = new SheetController(40, 12, new FormulaCalculator());
            private string _clipboard = "";

            private static CellRef Cell(string a1) => CellRef.ParseA1(a1)!.Value;

            private static SheetRange Range(string text)
            {
                var ends = text.Split(':');
                return ends.Length == 1 ? new SheetRange(Cell(ends[0])) : new SheetRange(Cell(ends[0]), Cell(ends[1]));
            }

            private static SheetAxis Axis(string text) => text == "rows" ? SheetAxis.Rows : SheetAxis.Cols;

            /// <summary>What one operation did, as the answer it gave.</summary>
            private string Do(string[] step)
            {
                var verb = step[0];
                if (verb == "set") return _sheet.SetCell(Cell(step[1]), step[2]).ToString();
                if (verb == "insert") return _sheet.Insert(Axis(step[1]), int.Parse(step[2]), int.Parse(step[3])).ToString();
                if (verb == "delete") return _sheet.Delete(Axis(step[1]), int.Parse(step[2]), int.Parse(step[3])).ToString();
                if (verb == "resize") { _sheet.Resize(Axis(step[1]), int.Parse(step[2]), float.Parse(step[3], CultureInfo.InvariantCulture)); return "ok"; }
                if (verb == "at") return _sheet.Document.Shown(Cell(step[1]));
                if (verb == "size")
                    return _sheet.Document.Rows + "x" + _sheet.Document.Cols + " " + _sheet.Document.Cells.Count + " "
                        + _sheet.Document.RowHeight(int.Parse(step[1])).ToString(CultureInfo.InvariantCulture) + " "
                        + _sheet.Document.ColWidth(int.Parse(step[2])).ToString(CultureInfo.InvariantCulture);
                if (verb == "fill")
                {
                    _sheet.Selection = Range(step[1]);
                    _sheet.BeginFill();
                    _sheet.UpdateFill(Cell(step[2]));
                    return _sheet.CommitFill().ToString();
                }
                if (verb == "filldown") { _sheet.Selection = Range(step[1]); return _sheet.FillDown().ToString(); }
                if (verb == "fillright") { _sheet.Selection = Range(step[1]); return _sheet.FillRight().ToString(); }
                if (verb == "ctrlenter")
                {
                    _sheet.Selection = Range(step[1]);
                    _sheet.BeginEdit(step[2], SheetEditMode.Enter);
                    return _sheet.FillSelectionWithEntry().ToString();
                }
                if (verb == "copy") { _sheet.Selection = Range(step[1]); _clipboard = _sheet.CopyText(); return _clipboard; }
                if (verb == "cut") { _sheet.Selection = Range(step[1]); _clipboard = _sheet.Cut(); return _clipboard; }
                if (verb == "paste") { _sheet.Selection = Range(step[1]); return _sheet.Paste(_clipboard).ToString(); }
                if (verb == "pastetext") { _sheet.Selection = Range(step[1]); return _sheet.Paste(step[2]).ToString(); }
                if (verb == "big") { _sheet = new SheetController(1048576, 16384, new FormulaCalculator()); return "ok"; }
                if (verb == "commit")
                {
                    _sheet.Selection = Range(step[1]);
                    _sheet.BeginEdit(step[2], SheetEditMode.Enter);
                    return _sheet.CommitEdit().ToString();
                }
                if (verb == "clear") { _sheet.Selection = Range(step[1]); return _sheet.ClearSelection().ToString(); }
                if (verb == "move") return _sheet.MoveRange(Range(step[1]), Cell(step[2])).ToString();
                if (verb == "undo") return _sheet.Undo().ToString();
                return _sheet.Redo().ToString();
            }

            /// <summary>Every cell of the corner of the sheet the scripts use that holds something: what it holds, what it
            /// shows and what it means, and the cell the sheet reports as circular.</summary>
            private string Cells()
            {
                var cells = "";
                for (var row = 0; row < 16; row++)
                {
                    for (var col = 0; col < 8; col++)
                    {
                        var cell = new CellRef(row, col);
                        var input = _sheet.Document.GetCell(cell);
                        if (input.Length == 0) continue;
                        var value = _sheet.Document.GetValue(cell);
                        cells += cell.ToA1() + "{" + input + "|" + _sheet.Document.Shown(cell) + "|" + value.Kind + "|"
                            + value.Number.ToString("G17", CultureInfo.InvariantCulture) + "|" + value.Error + "} ";
                    }
                }
                return _sheet.Circular is { } circular ? cells + "circular " + circular.ToA1() : cells;
            }

            /// <summary>The script's answers: for each step, what it said and what the sheet held after it.</summary>
            public void Run(string[][] script, List<string> answers)
            {
                for (var i = 0; i < script.Length; i++)
                    answers.Add(script[i][0] + " " + Do(script[i]) + " :: " + Cells());
            }
        }

        public static class StructureProbe
        {
            private static readonly string[][][] Scripts =
            [
                // An insert moves references; a band at a range's first row moves it, one after its last leaves it.
                [["set", "A5", "4"], ["set", "B1", "=A5"], ["set", "C1", "=$A$5"], ["set", "D1", "=SUM(A2:A10)"],
                    ["insert", "rows", "2", "2"], ["undo"], ["insert", "rows", "1", "1"], ["undo"], ["insert", "rows", "10", "1"], ["undo"], ["redo"]],
                // A deleted cell is #REF!, a range shrinks, one wholly deleted is #REF!, and an undo gives back the text.
                [["set", "A5", "4"], ["set", "B1", "=A5+1"], ["set", "D1", "=SUM(A2:A10)"], ["set", "E1", "=SUM(B2:B3)"],
                    ["delete", "rows", "4", "1"], ["undo"], ["redo"], ["undo"], ["delete", "rows", "3", "2"], ["delete", "rows", "1", "2"],
                    ["undo"], ["undo"], ["redo"], ["redo"], ["undo"]],
                // A formula moves with its row, and columns follow too.
                [["set", "A5", "4"], ["set", "C5", "=A5*2"], ["set", "A1", "=C2"], ["set", "A2", "=SUM(B:C)"], ["set", "A3", "=SUM(2:3)"],
                    ["insert", "rows", "2", "1"], ["insert", "cols", "1", "1"], ["delete", "cols", "3", "1"], ["undo"], ["undo"], ["undo"], ["redo"]],
                // A fill down and across keeps anchors and shifts what is relative; the chords do the same.
                [["set", "A1", "3"], ["set", "B1", "=A1*2"], ["set", "C1", "=$A$1*A1+A$1+$A1"],
                    ["fill", "B1", "B3"], ["fill", "C1", "D1"], ["undo"], ["filldown", "B1:B5"], ["fillright", "B1:E1"], ["undo"], ["redo"]],
                // Ctrl+Enter writes the formula as if copied to each cell, and a formula filled off the grid is #REF!.
                [["set", "A1", "1"], ["ctrlenter", "B1:B3", "=A1"], ["undo"], ["redo"], ["set", "B2", "=A1"], ["copy", "B2"], ["paste", "A1"], ["undo"]],
                // A copy puts on the clipboard what the cells show; the sheet's own paste relocates, any other text is typed.
                [["set", "A1", "7"], ["set", "C1", "=A1"], ["set", "D1", "=\"a\"&A1"], ["copy", "C1"], ["paste", "C5"], ["pastetext", "C6", "=A1"],
                    ["copy", "C1:D1"], ["paste", "F3"], ["undo"], ["undo"], ["redo"]],
                // A cut and its paste keep the formula, and a moved range takes its references along, in one step.
                [["set", "A1", "5"], ["set", "B1", "=A1"], ["set", "C1", "=A1*2"], ["move", "A1", "D4"], ["move", "C1", "C5"], ["undo"], ["undo"], ["redo"],
                    ["cut", "B1"], ["paste", "B7"], ["move", "D4:D5", "F6"], ["undo"]],
                // A move overwrites what it lands on, and a reference to a cell it overwrote is #REF!, undone with the move.
                [["set", "A1", "5"], ["set", "D4", "9"], ["set", "E1", "=D4"], ["move", "A1", "D4"], ["undo"], ["redo"]],
                // A copy ends as Excel's copy mode does: after an insert, or a committed entry, a paste of its text is text.
                [["set", "C1", "=A1"], ["copy", "C1"], ["insert", "rows", "20", "1"], ["paste", "C5"], ["copy", "C1"],
                    ["commit", "E2", "x"], ["paste", "C6"], ["copy", "C1"], ["paste", "C7"]],
                // Clearing a selection walks what the sheet holds, and undoes whole.
                [["set", "A1", "1"], ["set", "B2", "=A1+1"], ["set", "H12", "z"], ["clear", "A1:H16"], ["undo"], ["redo"]],
                // What Excel does with a range a move overwrites, measured in Excel for Mac: a cell onto the middle of a range
                // leaves it, onto a corner leaves it, and onto all of it makes it #REF!; a lone cell is #REF! at once.
                [["set", "D3", "1"], ["set", "D4", "2"], ["set", "D5", "3"], ["set", "F3", "1"], ["set", "F4", "2"], ["set", "F5", "3"],
                    ["set", "H3", "1"], ["set", "H4", "2"], ["set", "H5", "3"], ["set", "A1", "9"], ["set", "A2", "9"], ["set", "A5", "7"],
                    ["set", "A6", "8"], ["set", "A7", "9"], ["set", "B1", "=SUM(D3:D5)"], ["set", "C1", "=D4"], ["set", "E1", "=SUM(F3:F5)"],
                    ["set", "G1", "=SUM(H3:H5)"], ["move", "A1", "D4"], ["move", "A2", "F3"], ["move", "A5:A7", "H3"], ["undo"], ["undo"], ["undo"]],
                // A clear, an undo and a redo end the copy, so a paste of its text is text.
                [["set", "C1", "=A1"], ["copy", "C1"], ["clear", "C1"], ["paste", "C5"]],
                [["set", "C1", "=A1"], ["copy", "C1"], ["undo"], ["redo"], ["paste", "C5"]],
                // A cut is consumed by its first paste, and a copy serves every paste until an edit ends it.
                [["set", "C1", "=A1"], ["cut", "C1"], ["paste", "C5"], ["paste", "C6"], ["set", "D1", "=A1"], ["copy", "D1"], ["paste", "D5"], ["paste", "D6"]],
                // Whole columns and whole rows follow a move like any range: a whole column moved follows, one partly overwritten stays.
                [["big"], ["set", "A1", "4"], ["set", "F1", "=SUM(A:A)"], ["set", "F2", "=SUM(C:D)"], ["set", "G1", "=SUM(1:1)"],
                    ["move", "A1:A1048576", "D1"], ["undo"]],
                // The same on the sheet's own size, 40 rows: a column picked by its header spans them all, and so reads as A:A.
                [["set", "A1", "4"], ["set", "F1", "=SUM(A:A)"], ["set", "F2", "=SUM(C:D)"], ["set", "G1", "=SUM(D:D)"],
                    ["move", "A1:A40", "D1"], ["undo"]],
                // A cut spent by its first paste: a second paste of its text does nothing.
                [["set", "A1", "7"], ["set", "C1", "=A1"], ["cut", "C1"], ["paste", "C5"], ["paste", "C9"], ["undo"]],
                // Only what a formula reads makes a cycle: the branch it takes puts it on one, and takes it off.
                [["set", "B1", "=IF(TRUE,1,B1)"], ["set", "C1", "=B1*10"], ["set", "D1", "TRUE"], ["set", "A3", "=IF(D1,1,B3)"],
                    ["set", "B3", "=A3+1"], ["set", "C3", "=B3*10"], ["set", "D1", "FALSE"], ["undo"], ["redo"]],
                // A cycle through references that are computed, one of them over a range that holds a cell of another ring.
                [["set", "A1", "=A1"], ["set", "C1", "=C1+B1"], ["set", "B1", "=INDIRECT(\"C1\")+A1+7"], ["set", "A1", "1"], ["set", "C1", "2"], ["undo"]],
                [["set", "A1", "=B1"], ["set", "B1", "=SUM(OFFSET(A1,0,0,3,1))"], ["set", "A2", "=A1+1"], ["set", "B1", "2"], ["undo"]],
                // An insert that would push a cell off the sheet's last line is refused, and one with room for it and its undo keep
                // the sheet's lines and sizes. XFE1 would have A2's key.
                [["big"], ["set", "XFD1", "5"], ["set", "A2", "=XFD1+2"], ["set", "B1048576", "z"], ["insert", "cols", "0", "1"], ["insert", "rows", "0", "1"],
                    ["at", "XFD1"], ["at", "B1048576"], ["set", "XFD1", ""], ["set", "B1048576", ""], ["resize", "cols", "16383", "150"],
                    ["resize", "rows", "3", "44"], ["insert", "cols", "0", "1"], ["size", "3", "16383"], ["undo"], ["size", "3", "16383"],
                    ["delete", "rows", "2", "2"], ["size", "3", "16383"], ["undo"], ["size", "3", "16383"], ["redo"], ["size", "3", "16383"]],
                [["delete", "cols", "10", "9"], ["size", "0", "0"], ["delete", "cols", "10", "1"], ["undo"], ["size", "0", "0"], ["delete", "rows", "0", "99"],
                    ["size", "0", "0"], ["undo"], ["size", "0", "0"]],
                // A paste that makes the sheet longer, undone with the insert before it and done again.
                [["insert", "rows", "0", "1"], ["pastetext", "L41", "a\tb\nc\td"], ["size", "0", "0"], ["undo"], ["size", "0", "0"], ["undo"], ["size", "0", "0"],
                    ["redo"], ["size", "0", "0"], ["redo"], ["size", "0", "0"]],
                // A copy of a whole sheet, or a whole column, ends at the last cell that holds something, and its paste empties
                // what its empty cells land on; an empty cell copies as an empty line.
                [["big"], ["set", "B2", "=1+1"], ["set", "C9", "goes"], ["copy", "A1:XFD1048576"], ["copy", "B1:B1048576"], ["paste", "C1"], ["undo"],
                    ["set", "D20", "stays"], ["copy", "B1:B1048576"], ["pastetext", "D1", "2"], ["at", "D20"], ["copy", "H7"], ["paste", "C9"], ["copy", "B2:B4"], ["copy", "A1:C3"], ["set", "XFD1048576", "y"], ["copy", "A1:XFD1048576"], ["cut", "A1:XFD1048576"]],
            ];

            public static List<string> Run()
            {
                var answers = new List<string>();
                for (var i = 0; i < Scripts.Length; i++)
                {
                    answers.Add("script " + i);
                    new StructureScript().Run(Scripts[i], answers);
                }
                return answers;
            }
        }
        """;

    private static FormulaTwin Twin() => new(Reach, ("StructureProbe.cs", Probe));

    /// <summary>What .NET answers in English, for every row that reads one of the answers: a twin is an app built whole.</summary>
    private static readonly Lazy<string[]> InEnglish = new(() =>
    {
        using var twin = Twin();
        return twin.DotNetAnswers("StructureProbe", ["en-US"])["en-US"];
    });

    [SkippableFact]
    public void TheScenarios_HoldTheSameInTheTwin_AsInDotNet_AfterEveryStepAndEveryUndo()
    {
        using var twin = Twin();
        var inDotNet = twin.DotNetAnswers("StructureProbe", Cultures);
        var inTwin = twin.TwinAnswers("StructureProbe", Cultures);

        foreach (var culture in Cultures)
        {
            inDotNet[culture].Length.Should().BeGreaterThan(80, $".NET answered every step in {culture}");
            inTwin[culture].Should().HaveCount(inDotNet[culture].Length, $"the twin answered every step in {culture}");
            var diverging = inDotNet[culture]
                .Select((expected, index) => (Index: index, Expected: expected, Actual: inTwin[culture][index]))
                .Where(step => step.Expected != step.Actual)
                .Select(step => $"{culture} #{step.Index}\n  .NET: {step.Expected}\n  twin: {step.Actual}")
                .ToList();
            string.Join("\n", diverging).Should().BeEmpty($"every step leaves the sheet as .NET leaves it, in {culture}");
        }
    }

    /// <summary>Agreement is not correctness: what both sides hold after a step is what the requirements say.</summary>
    [SkippableTheory]
    [InlineData(0, 4, "B1{=A7|4|Number|4|None}")]
    [InlineData(0, 4, "C1{=$A$7|")]
    [InlineData(0, 4, "D1{=SUM(A2:A12)|")]
    [InlineData(0, 6, "D1{=SUM(A3:A11)|")]
    [InlineData(0, 8, "D1{=SUM(A2:A10)|")]
    [InlineData(1, 4, "B1{=#REF!+1|#REF!|Error|0|Reference}")]
    [InlineData(1, 5, "B1{=A5+1|5|Number|5|None}")]
    [InlineData(1, 8, "D1{=SUM(A2:A8)|")]
    [InlineData(1, 9, "E1{=SUM(#REF!)|#REF!|Error|0|Reference}")]
    [InlineData(2, 5, "C6{=A6*2|8|Number|8|None}")]
    [InlineData(3, 3, "B3{=A3*2|")]
    [InlineData(3, 4, "D1{=$A$1*B1+B$1+$A1|")]
    [InlineData(4, 1, "B3{=A3|")]
    [InlineData(4, 6, "A1{=#REF!|#REF!|Error|0|Reference}")]
    [InlineData(5, 3, "copy 7 :: ")]
    [InlineData(5, 4, "C5{=A5|")]
    [InlineData(5, 5, "C6{=A1|7|Number|7|None}")]
    [InlineData(6, 3, "B1{=D4|5|Number|5|None}")]
    [InlineData(6, 4, "C5{=D4*2|10|Number|10|None}")]
    [InlineData(7, 3, "E1{=#REF!|#REF!|Error|0|Reference}")]
    [InlineData(7, 4, "E1{=D4|9|Number|9|None}")]
    [InlineData(10, 18, "B1{=SUM(D3:D5)|13|Number|13|None}")]
    [InlineData(10, 18, "C1{=#REF!|#REF!|Error|0|Reference}")]
    [InlineData(10, 19, "E1{=SUM(F3:F5)|14|Number|14|None}")]
    [InlineData(10, 20, "G1{=SUM(#REF!)|#REF!|Error|0|Reference}")]
    [InlineData(10, 23, "C1{=D4|2|Number|2|None}")]
    [InlineData(11, 3, "C5{0|0|Number|0|None}")]
    [InlineData(12, 4, "C5{0|0|Number|0|None}")]
    [InlineData(13, 2, "C5{=A1|0|Number|0|None}")]
    [InlineData(13, 3, "paste False")]
    [InlineData(13, 6, "D5{=A5|")]
    [InlineData(13, 7, "D6{=A6|")]
    [InlineData(14, 5, "F1{=SUM(D:D)|4|Number|4|None}")]
    [InlineData(14, 5, "F2{=SUM(C:D)|")]
    [InlineData(14, 5, "G1{=SUM(1:1)|")]
    [InlineData(14, 6, "F1{=SUM(A:A)|4|Number|4|None}")]
    [InlineData(15, 4, "F1{=SUM(D:D)|4|Number|4|None}")]
    [InlineData(15, 4, "F2{=SUM(C:D)|")]
    [InlineData(15, 4, "G1{=SUM(#REF!)|#REF!|Error|0|Reference}")]
    [InlineData(15, 5, "F1{=SUM(A:A)|4|Number|4|None}")]
    [InlineData(16, 3, "C5{=A1|7|Number|7|None}")]
    [InlineData(16, 4, "paste False")]
    [InlineData(8, 3, "C5{0|0|Number|0|None}")]
    [InlineData(8, 6, "C6{0|0|Number|0|None}")]
    [InlineData(8, 8, "C7{=A7|0|Number|0|None}")]
    [InlineData(9, 4, "B2{=A1+1|2|Number|2|None}")]
    [InlineData(17, 1, "C1{=B1*10|10|Number|10|None}")]
    [InlineData(17, 5, "C3{=B3*10|20|Number|20|None}")]
    [InlineData(17, 6, "C3{=B3*10|0|Number|0|None} circular ")]
    [InlineData(17, 7, "C3{=B3*10|20|Number|20|None}")]
    [InlineData(18, 2, "circular ")]
    [InlineData(18, 4, "B1{=INDIRECT(\"C1\")+A1+7|10|Number|10|None}")]
    [InlineData(19, 2, "A2{=A1+1|0|Number|0|None} circular ")]
    [InlineData(19, 3, "A2{=A1+1|3|Number|3|None}")]
    public void TheAnswersTheTwoSidesShare_AreWhatTheRequirementsSay(int script, int step, string fragment)
    {
        var answers = InEnglish.Value;

        var at = Array.IndexOf(answers, "script " + script) + 1 + step;

        answers[at].Should().Contain(fragment, $"script {script}, step {step}");
    }
}
