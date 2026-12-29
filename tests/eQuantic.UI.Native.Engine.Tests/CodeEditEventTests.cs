using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an edit tells the things that follow the text (a problem's squiggle, a language server): the
/// edits every change raises, undo and redo included, and where a range stands after one
/// (<see cref="CodeEdit.Carry"/>). Undo and redo raised no edit, which a change keeps for a document
/// replaced whole, so nothing could carry a range through them (#299).
/// </summary>
public class CodeEditEventTests
{
    private static CodePosition P(int line, int column) => new(line, column);

    private static CodeRange R(int line, int from, int to) => new(P(line, from), P(line, to));

    [Fact]
    public void Undo_RaisesTheEditItMade()
    {
        var editor = new CodeEditorController("");
        editor.HandleText("a");
        editor.HandleText("b");
        var raised = new List<CodeChange>();
        editor.Changed += raised.Add;

        editor.Undo().Should().BeTrue();

        var edit = raised.Should().ContainSingle().Which.Edits.Should().ContainSingle().Which;
        edit.Range.Should().Be(R(0, 0, 2));
        edit.RemovedText.Should().Be("ab");
        edit.InsertedText.Should().BeEmpty();
    }

    [Fact]
    public void Redo_RaisesTheEditItMade()
    {
        var editor = new CodeEditorController("");
        editor.HandleText("a");
        editor.HandleText("b");
        editor.Undo();
        var raised = new List<CodeChange>();
        editor.Changed += raised.Add;

        editor.Redo().Should().BeTrue();

        var edit = raised.Should().ContainSingle().Which.Edits.Should().ContainSingle().Which;
        edit.Range.Should().Be(new CodeRange(P(0, 0)));
        edit.RemovedText.Should().BeEmpty();
        edit.InsertedText.Should().Be("ab");
        edit.InsertedRange.Should().Be(R(0, 0, 2));
    }

    [Fact]
    public void ADocumentReplacedWhole_IsAChangeOfNoEdits()
    {
        var editor = new CodeEditorController("one");
        var raised = new List<CodeChange>();
        editor.Changed += raised.Add;

        editor.Document = CodeDocument.FromText("two");

        var change = raised.Should().ContainSingle().Which;
        change.Replaced.Should().BeTrue();
        change.Edits.Should().BeEmpty();
    }

    // ---- where an edit's text ends ----------------------------------------------------------------

    /// <summary>The end of a text is read off its line breaks and the document is cut at them, so both say the same for every
    /// kind of break, beside each other and at either end.</summary>
    [Theory]
    [InlineData("", 1)]
    [InlineData("one", 1)]
    [InlineData("\n", 2)]
    [InlineData("\r", 2)]
    [InlineData("\r\n", 2)]
    [InlineData("\n\r", 3)]
    [InlineData("\r\r\n\n", 4)]
    [InlineData("one\ntwo", 2)]
    [InlineData("one\rtwo\r\nthree\n", 4)]
    [InlineData("\r\none\r\n\r\ntwo\r", 5)]
    public void AnEditsText_EndsWhereTheDocumentOfItDoes(string text, int lines)
    {
        var document = CodeDocument.FromText(text);
        var edit = new CodeEdit(R(3, 5, 9), "gone", text, R(3, 5, 9), R(3, 5, 9), false);

        document.LineCount.Should().Be(lines);
        document.Lines.Should().OnlyContain(line => !line.Contains('\n') && !line.Contains('\r'));
        edit.InsertedRange.Should().Be(new CodeRange(P(3, 5),
            lines == 1 ? P(3, 5 + text.Length) : P(3 + document.End.Line, document.End.Column)));
    }

    /// <summary>A replacement of every match is one edit over all the lines the matches span, and each thing that follows the
    /// text asks where it ends. It is asked of the text, with nothing made of it (#3325).</summary>
    [Fact]
    public void TheEndOfALongText_IsReadWithNothingMadeOfIt()
    {
        var text = string.Join("\r\n", Enumerable.Repeat("total = value + amount", 20_000));
        var edit = new CodeEdit(R(0, 0, 0), "", text, R(0, 0, 0), R(0, 0, 0), false);
        edit.InsertedRange.End.Should().Be(P(19_999, 22));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10; i++) _ = edit.InsertedRange;

        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(text.Length, "the text alone is twice that");
    }

    /// <summary>A key at many carets is a step of as many edits, and joining it to the run before it reads the text of each one
    /// once: it was read again for every edit made before it, five thousand times for a hundred carets (#3325).</summary>
    [Fact]
    public void AKeyAtManyCarets_JoinsItsRunReadingEachTextOnce()
    {
        const int carets = 400;
        // From the last caret to the first, as a key writes at them: each at the column it had before the ones ahead of it.
        CodeStep Key(int typed)
        {
            var edits = new List<CodeEdit>();
            for (var caret = carets - 1; caret >= 0; caret--)
            {
                var at = new CodeRange(P(0, caret * (2 + typed) + typed));
                edits.Add(new CodeEdit(at, "", "x", at, new CodeRange(P(0, at.Start.Column + 1)), true));
            }
            var places = Enumerable.Repeat(new CodeRange(P(0, 0)), carets).ToList();
            return new CodeStep(edits, places, places);
        }

        var history = new CodeHistory();
        history.Record(Key(0));
        var second = Key(1);
        var before = GC.GetAllocatedBytesForCurrentThread();
        history.Record(second);

        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(carets * 1000,
            "each edit is made anew with its two letters, and nothing is made for a pair of them");
        history.Undo(CodeDocument.FromText(string.Concat(Enumerable.Repeat("xx..", carets))), out _, out var made)!
            .Text.Should().Be(string.Concat(Enumerable.Repeat("..", carets)), "the two keys are one step");
        made.Should().HaveCount(carets);
    }

    /// <summary>Over a thousand matches are replaced as one edit, and undone as one: a place to go back to after them moves by
    /// the lines it wrote, and stands where it stood once it is taken back.</summary>
    [Fact]
    public void ThePlacesToGoBackTo_MoveWithTheLinesOfAReplacementOfEveryMatch()
    {
        var editor = new CodeEditorController(
            string.Join("\n", Enumerable.Repeat("value = value", 600).Concat(Enumerable.Repeat("plain", 60))));
        foreach (var line in new[] { 610, 630, 650 }) editor.Selection = new CodeRange(P(line, 3));
        var places = editor.JumpList.Places.ToList();
        places.Should().Equal(new CodeRange(P(0, 0)), new CodeRange(P(610, 3)), new CodeRange(P(630, 3)), new CodeRange(P(650, 3)));
        editor.Find.Search = new CodeSearch("value");
        editor.Find.Replacement = "a\nb";

        editor.Find.ReplaceAll().Should().BeTrue();
        editor.Document.LineCount.Should().Be(660 + 1200);
        editor.JumpList.Places.Skip(1).Should().Equal(
            new CodeRange(P(1810, 3)), new CodeRange(P(1830, 3)), new CodeRange(P(1850, 3)));

        editor.Undo().Should().BeTrue();
        editor.JumpList.Places.Skip(1).Should().Equal(places.Skip(1));
    }

    // ---- carrying a range -------------------------------------------------------------------------

    private static CodeEdit Edit(CodeRange range, string removed, string inserted) =>
        new(range, removed, inserted, new CodeRange(range.Start), new CodeRange(range.Start), false);

    [Fact]
    public void ARangeAfterAnEditOnALaterLine_KeepsItsColumns()
    {
        var edit = Edit(new CodeRange(P(0, 0)), "", "one\ntwo\n");

        edit.Carry(R(3, 4, 6)).Should().Be(R(5, 4, 6));
    }

    [Fact]
    public void ARangeAfterAnEditOnItsLine_MovesWithTheEditsEnd()
    {
        var edit = Edit(R(0, 2, 5), "abc", "x\nyz");

        edit.Carry(R(0, 7, 9)).Should().Be(R(1, 4, 6));
    }

    [Fact]
    public void ARangeBeforeTheEdit_Stays()
    {
        var edit = Edit(R(2, 0, 3), "abc", "");

        edit.Carry(R(1, 1, 4)).Should().Be(R(1, 1, 4));
    }

    [Fact]
    public void AnEditOverTheRangesStart_StartsItWhereTheReplacementStarts()
    {
        var edit = Edit(R(0, 5, 10), "fives", "");

        edit.Carry(R(0, 8, 12)).Should().Be(R(0, 5, 7));
    }

    [Fact]
    public void AnEmptyRangeWhereTextIsInserted_StaysWithTheTextAfterIt()
    {
        var edit = Edit(new CodeRange(P(0, 3)), "", "abc");

        edit.Carry(new CodeRange(P(0, 3))).Should().Be(new CodeRange(P(0, 6)));
    }
}
