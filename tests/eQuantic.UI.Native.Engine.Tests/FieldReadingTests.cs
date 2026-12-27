using System.Text;
using eQuantic.UI.Code;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a reader that fetches a field's text itself is handed, and told of it between two frames (#2262): the whole text,
/// where an offset means the same place before and after the caret moved, and a page of it that stands still while the caret
/// moves inside when the whole is longer than a platform takes.
/// </summary>
public class FieldReadingTests
{
    private static string Numbered(int lines) =>
        string.Join("\n", Enumerable.Range(1, lines).Select(line => $"line {line}"));

    /// <summary>A code field's node as the semantics read it: its value is the lines around the caret.</summary>
    private static SemanticNode Code(string text, int anchor, int focus)
    {
        var controller = new CodeEditorController(text, CodeLanguages.PlainText);
        controller.Selection = new CodeRange(controller.Document.PositionOf(anchor), controller.Document.PositionOf(focus));
        return Code(controller);
    }

    private static SemanticNode Code(CodeEditorController controller)
    {
        var reading = controller.Reading;
        return new SemanticNode(SemanticRole.CodeField, 1, new Rect(0, 0, 10, 10), "Code", reading.Text, false,
            Selection: new TextSelection(reading.Anchor, reading.Focus), Whole: controller.ReadWhole());
    }

    private static SemanticNode Code(string text, int caret) => Code(text, caret, caret);

    // ---- The node --------------------------------------------------------------------------------

    [Fact]
    public void ACodeFieldsNode_SaysTheLinesAroundTheCaret_AndTheWholeTextTheyArePartOf()
    {
        var controller = new CodeEditorController(Numbered(40), CodeLanguages.PlainText);
        var host = new PhotonHost(new Focus(new CodeSurface(new Text("lines", TypeRole.BodyM), controller) { Label = "Code" }, autofocus: true),
            PhotonTheme.Instance, TestSettings.Light, 400, 300);
        SemanticNode Frame()
        {
            host.RenderFrame(new DisplayListBuilder());
            return host.Semantics().Single(node => node.Label == "Code");
        }

        Frame();
        for (var line = 2; line <= 26; line++) host.KeyDown("ArrowDown");
        var node = Frame();

        node.Value.Should().StartWith("line 16\n").And.EndWith("\nline 36", "a reader landing there hears the lines around it");
        var (text, selection) = FieldReading.Of(node);
        text.Should().Be(Numbered(40));
        text[selection!.Value.Focus..].Should().StartWith("line 26\n");
        text[FieldReading.ValueStart(node)..].Should().StartWith(node.Value!, "the value is a span of the whole");
    }

    [Fact]
    public void AFieldWhoseValueIsAllThereIs_CarriesNoWhole_AndIsReadByItsValue()
    {
        var short_ = Code("let x = 1", 3);
        var node = short_ with { Whole = null };

        FieldReading.Of(node).Should().Be(("let x = 1", new TextSelection(3, 3)));
        FieldReading.Of(node).Should().Be(FieldReading.Of(short_), "the whole and the value are the same text");
        FieldReading.ValueStart(node).Should().Be(0);

        var host = new PhotonHost(new CodeSurface(new Text("let x = 1", TypeRole.BodyM),
            new CodeEditorController("let x = 1", CodeLanguages.PlainText)) { Label = "Code" },
            PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Single(field => field.Label == "Code").Whole.Should().BeNull();
    }

    [Fact]
    public void ASheetsFields_HoldTheirWholeEntry()
    {
        var sheet = new SheetController();
        ISheetSurfaceModel grid = sheet;
        ICodeSurfaceModel bar = sheet.FormulaBar;
        ICodeSurfaceModel box = sheet.NameBox;
        bar.ReadWhole().Should().Be(WholeReading.Of(bar.Reading));
        box.ReadWhole().Should().Be(WholeReading.Of(box.Reading));
        box.ReadWhole().Text.Should().Be("A1");

        grid.HandleText("=1+2");

        bar.ReadWhole().Should().Be(new WholeReading("=1+2", 4, 4));
        bar.ReadWhole().Should().Be(WholeReading.Of(bar.Reading));
    }

    // ---- What changed ----------------------------------------------------------------------------

    [Fact]
    public void ACaretMovingDownALongDocument_IsAMove_CountedInTheOneText()
    {
        var text = Numbered(40);
        var places = Enumerable.Range(0, 40).Select(line => line == 0 ? 0 : text.IndexOf($"line {line + 1}", StringComparison.Ordinal)).ToList();

        for (var line = 1; line < 40; line++)
        {
            var change = FieldReading.Between(Code(text, places[line - 1]), Code(text, places[line]), FieldReading.AndroidLimit);

            change.Should().Be(new FieldChange(text, Edit: null, Carried: null, new TextSelection(places[line], places[line])),
                "the caret moved from line {0} to line {1}, and nothing was edited", line, line + 1);
        }
    }

    [Fact]
    public void AnEditAnywhereInALongDocument_IsAnEdit_CountedInTheOneText()
    {
        var before = Numbered(40);
        var at = before.IndexOf("line 26", StringComparison.Ordinal);
        var after = before.Insert(at, "x");

        FieldReading.Between(Code(before, at), Code(after, at + 1), FieldReading.AndroidLimit).Should().Be(
            new FieldChange(after, new FieldEdit(before, at, 0, 1), Carried: null, new TextSelection(at + 1, at + 1)));

        // Deleted ahead of the caret, which stays: the edit is told all the same, and no move is.
        FieldReading.Between(Code(after, at), Code(before, at), FieldReading.AndroidLimit).Should().Be(
            new FieldChange(before, new FieldEdit(after, at, 1, 0), Carried: null, Selection: null));

        // Far from the caret, as a replacement everywhere makes one.
        FieldReading.Between(Code(before, at), Code("X" + before, at + 1), FieldReading.AndroidLimit)!.Value.Edit.Should().Be(
            new FieldEdit(before, 0, 0, 1));
    }

    [Fact]
    public void NothingThatChanged_IsNoChange()
    {
        FieldReading.Between(Code(Numbered(40), 100), Code(Numbered(40), 100), FieldReading.AndroidLimit).Should().BeNull();
        FieldReading.Between(Code(Numbered(40), 100), Code(Numbered(40), 100), 40).Should().BeNull("a page is the same page");
    }

    // ---- What no row draws -----------------------------------------------------------------------

    /// <summary>An editor whose second line heads <paramref name="under"/> lines, folded, with the caret at
    /// <paramref name="caret"/>.</summary>
    private static CodeEditorController Folded(int under, CodePosition caret)
    {
        var hidden = string.Concat(Enumerable.Range(1, under).Select(line => $"    hidden {line}\n"));
        var editor = new CodeEditorController("before\nheader\n" + hidden + "after\nlast", CodeLanguages.PlainText);
        editor.Folding.Fold(1).Should().BeTrue();
        editor.Selection = new CodeRange(caret);
        return editor;
    }

    [Theory]
    [InlineData(5, 1_000_000)]      // a text no longer than the lines around the caret
    [InlineData(500, 1_000_000)]    // a text handed whole
    [InlineData(500, 400)]          // one the header and the line under the fold stand on two pages of
    public void ACaretThatStepsOverAFold_IsHeardOverWhatIsDrawn(int under, int limit)
    {
        var editor = Folded(under, new CodePosition(1, 2));
        var listener = new Listener(Code(editor), limit);
        string? Heard(CodeCommand command)
        {
            var before = Code(editor);
            editor.Execute(command);
            var now = Code(editor);
            var change = FieldReading.Between(before, now, limit)!.Value;
            change.Text.Length.Should().BeLessThanOrEqualTo(limit);
            change.Selection.Should().Be(FieldReading.PartOf(now, limit).Selection, "the reader remembers where the caret stands");
            (change.Heard ?? change.Text).Should().HaveLength(change.Text.Length);
            return listener.Hears(change);
        }

        Heard(CodeCommand.CursorDown).Should().Be("ader\naf", "the caret is on the line drawn under the header");
        editor.Selection.Focus.Line.Should().Be(under + 2);
        Heard(CodeCommand.CursorDown).Should().Be("ter\nla", "nothing is hidden there");
        Heard(CodeCommand.CursorUp).Should().Be("ter\nla");
        Heard(CodeCommand.CursorUp).Should().Be("ader\naf");
        Heard(CodeCommand.CursorUp).Should().Be("fore\nhe");

        // Unfolded, the lines are drawn and heard again.
        Heard(CodeCommand.CursorDown).Should().Be("fore\nhe");
        editor.Folding.Unfold(1).Should().BeTrue();
        Heard(CodeCommand.CursorDown).Should().Be("ader\n  ");
    }

    [Fact]
    public void ASelectionExtendedOverAFold_KeepsItsStart()
    {
        var editor = Folded(500, new CodePosition(1, 2));
        var before = Code(editor);
        editor.Execute(CodeCommand.CursorDownSelect);
        var now = Code(editor);

        var change = FieldReading.Between(before, now, FieldReading.AndroidLimit)!.Value;

        var (stood, stands) = (before.Whole!.Value.Focus, now.Whole!.Value.Focus);
        change.Selection.Should().Be(new TextSelection(stood, stands));
        change.Carried.Should().Be(new TextSelection(stood, stands - "ader\naf".Length), "the end that stays is where it was");
        change.Heard![change.Carried!.Value.Focus..stands].Should().Be("ader\naf");
    }

    [Fact]
    public void AFoldInAShortText_IsSaidBesideTheValue()
    {
        var editor = Folded(5, new CodePosition(1, 0));
        var host = new PhotonHost(new CodeSurface(new Text("lines", TypeRole.BodyM), editor) { Label = "Code" },
            PhotonTheme.Instance, TestSettings.Light, 400, 300);
        WholeReading? Whole()
        {
            host.RenderFrame(new DisplayListBuilder());
            return host.Semantics().Single(node => node.Label == "Code").Whole;
        }

        var whole = Whole()!.Value;
        whole.Text.Should().Be(editor.Document.Text, "a fold leaves the text what it is");
        whole.Hidden.Should().ContainSingle();
        whole.Text[whole.Hidden![0]].Should().StartWith("    hidden 1\n").And.EndWith("    hidden 5\n");
        Whole()!.Value.Should().Be(whole, "a frame that changed nothing reads the same node");

        editor.Folding.Unfold(1);
        Whole().Should().BeNull("every line is drawn, and the value holds them all");
    }

    [Fact]
    public void WhatIsHidden_IsWhatTheGridDrawsOnNoRow()
    {
        // Down to the last line, which no break ends, so the one before it goes with it.
        var editor = new CodeEditorController("a\nb\n  c\n  d", CodeLanguages.PlainText);
        editor.Folding.Fold(1).Should().BeTrue();
        var whole = editor.ReadWhole();
        whole.Hidden.Should().Equal([3..11]);
        whole.Text.Remove(3, 8).Should().Be("a\nb");

        // A diff's side brings its own rows, whose run of unchanged lines is behind one row that says so.
        editor = new CodeEditorController("a\nb\nc\nd\ne", CodeLanguages.PlainText);
        editor.Grid = editor.Grid with { Rows = new CodeRows(5, [], [new CodeCollapse(1, 2, Placeholder: true)]) };
        editor.ReadWhole().Hidden.Should().Equal([2..6]);
        editor.Grid = editor.Grid with { Rows = new CodeRows(5, [new CodeFiller(2, 3)], []) };
        editor.ReadWhole().Hidden.Should().BeNull("a filler is no line of the text, and every line is drawn");
    }

    [Theory]
    [InlineData(1_000_000)]
    [InlineData(800)]
    public void ACaretThatGoesAboutCodeThatFolds_IsHeardOverTheLinesDrawn_AndNoOther(int limit)
    {
        // Thirty blocks of a header, a block in it and a line after, so that folds stand inside folds.
        var text = string.Concat(Enumerable.Range(1, 30).Select(block =>
            $"block {block}\n  one {block}\n    deep {block}\n    deeper {block}\n  two {block}\nend {block}\n")) + "last";
        var editor = new CodeEditorController(text, CodeLanguages.PlainText);
        var listener = new Listener(Code(editor), limit);
        var random = new Random(2262);
        CodeCommand[] moves = [CodeCommand.CursorDown, CodeCommand.CursorDown, CodeCommand.CursorUp, CodeCommand.CursorRight,
            CodeCommand.CursorLeft, CodeCommand.CursorWordRight, CodeCommand.CursorLineEnd, CodeCommand.CursorPageDown,
            CodeCommand.CursorPageUp, CodeCommand.ToggleFold, CodeCommand.FoldRecursively];
        // The ends of the document are further apart than a page has room for.
        CodeCommand[] rare = [CodeCommand.FoldAll, CodeCommand.UnfoldAll, CodeCommand.CursorDocumentStart, CodeCommand.CursorDocumentEnd];
        var over = 0;
        for (var step = 0; step < 4000; step++)
        {
            var before = Code(editor);
            if (random.Next(100) == 0) editor.Execute(rare[random.Next(rare.Length)]);
            else editor.Execute(moves[random.Next(moves.Length)]);
            var (stood, stands) = (before.Whole!.Value.Focus, Code(editor).Whole!.Value.Focus);

            var change = FieldReading.Between(before, Code(editor), limit);

            if (stood == stands)
            {
                change.Should().BeNull("folding edits nothing");
                continue;
            }
            // What is drawn between the two places, one character at a time.
            var drawn = string.Concat(Enumerable.Range(Math.Min(stood, stands), Math.Abs(stands - stood))
                .Where(at => !editor.Folding.IsHidden(editor.Document.PositionOf(at).Line)).Select(at => text[at]));
            if (drawn.Length < Math.Abs(stands - stood)) over++;
            var heard = listener.Hears(change!.Value);
            if (limit > text.Length) heard.Should().Be(drawn, "step {0} went from {1} to {2}", step, stood, stands);
            // A page has room for what is next to the caret, and a move by pages can go over more than that.
            else if (stands > stood) drawn.Should().EndWith(heard, "step {0} went from {1} to {2}", step, stood, stands);
            else drawn.Should().StartWith(heard, "step {0} went from {1} to {2}", step, stood, stands);
            heard!.Length.Should().BeGreaterThanOrEqualTo(Math.Min(drawn.Length, limit / 8), "step {0}", step);
        }
        over.Should().BeGreaterThan(200, "the caret went over many folds");
    }

    // ---- Which fields are told of -----------------------------------------------------------------

    private static SemanticNode Holding(SemanticRole role, int id, string text, int? caret) =>
        new(role, id, new Rect(0, 0, 10, 10), "Field", text, false,
            Selection: caret is { } at ? new TextSelection(at, at) : null);

    private static IReadOnlyList<FieldTold> Told(SemanticNode before, SemanticNode now, int? focused) =>
        FieldReading.Told([before], [now], focused, FieldReading.AndroidLimit);

    [Fact]
    public void TheFieldThatHoldsTheKeyboard_IsToldOfWhole_WhereverItsEditIs()
    {
        var before = Holding(SemanticRole.CodeField, 7, "a b a", caret: 5);

        Told(before, before with { Value = "x b a" }, focused: 7).Should().ContainSingle()
            .Which.Change.Edit.Should().Be(new FieldEdit("a b a", 0, 1, 1), "a replacement everywhere edits far from the caret");
        Told(before, before with { Selection = new TextSelection(2, 2) }, focused: 7).Should().ContainSingle()
            .Which.Change.Selection.Should().Be(new TextSelection(2, 2));
        Told(before, before, focused: 7).Should().BeEmpty();
    }

    [Fact]
    public void AFieldThatShowsAnotherText_IsNotTypedInto()
    {
        // A formula bar at rest, as the person moves from a cell to the next, and an editor whose file the app replaced.
        var bar = Holding(SemanticRole.CodeField, 7, "5", caret: 0);
        Told(bar, bar with { Value = "7" }, focused: 3).Should().BeEmpty();
        Told(bar, bar with { Value = "7" }, focused: null).Should().BeEmpty();

        // The grid itself, whose value is what it announces, holds the keyboard and has no caret.
        var grid = Holding(SemanticRole.CodeField, 3, "A1, 5", caret: null);
        Told(grid, grid with { Value = "B1, 7" }, focused: 3).Should().BeEmpty();

        // And a control that is no field.
        var slider = Holding(SemanticRole.Slider, 4, "40", caret: null);
        Told(slider, slider with { Value = "41" }, focused: 4).Should().BeEmpty();
    }

    [Fact]
    public void AFieldGivenAnotherTextWithoutTheKeyboard_HasItsPlaceToldAgain_WithNothingToSay()
    {
        // Another file is opened in an editor while the keyboard is on the list of files: the caret keeps its line, which
        // starts elsewhere in this text.
        var before = Numbered(40);
        var after = string.Join("\n", Enumerable.Range(1, 40).Select(line => $"another line {line}"));
        var (stood, stands) = (before.IndexOf("line 21", StringComparison.Ordinal), after.IndexOf("another line 21", StringComparison.Ordinal));
        var listener = new Listener(Code(before, stood), FieldReading.AndroidLimit);

        var opened = Told(Code(before, stood), Code(after, stands), focused: 3).Should().ContainSingle().Subject.Change;
        opened.Should().Be(new FieldChange(after, Edit: null, Carried: new TextSelection(stands, stands), Selection: null));
        listener.Hears(opened).Should().BeNull("nobody typed it, and nobody moved the caret");

        // Then the person goes into the editor and presses the down arrow.
        var next = after.IndexOf("another line 22", StringComparison.Ordinal);
        var moved = Told(Code(after, stands), Code(after, next), focused: 1).Should().ContainSingle().Subject.Change;
        listener.Hears(moved).Should().Be("another line 21\n");
    }

    [Fact]
    public void AFormulaBarThatShowsTheNextCell_HasItsPlaceToldAgain_UnlessThatWouldBeHeard()
    {
        // The entry's caret stood at its end, and the bar at rest has it at the start.
        var bar = Holding(SemanticRole.CodeField, 7, "98", caret: 2);
        Told(bar, bar with { Value = "7", Selection = new TextSelection(0, 0) }, focused: 3).Should().ContainSingle()
            .Which.Change.Should().Be(new FieldChange("7", Edit: null, Carried: new TextSelection(0, 0), Selection: null));

        // A shell tells a place over one space, which lies between these two.
        bar = Holding(SemanticRole.CodeField, 7, "5", caret: 1);
        Told(bar, bar with { Value = "7", Selection = new TextSelection(0, 0) }, focused: 3).Should().BeEmpty();
    }

    [Fact]
    public void AFieldThatShowsWhatIsTypedElsewhere_IsTold()
    {
        // The formula bar while a cell is typed into: the keyboard is the grid's, and the caret moves with the text.
        var bar = Holding(SemanticRole.CodeField, 7, "=1", caret: 2);

        Told(bar, bar with { Value = "=1+", Selection = new TextSelection(3, 3) }, focused: 3).Should().ContainSingle()
            .Which.Change.Edit.Should().Be(new FieldEdit("=1", 2, 0, 1));
        Told(bar, bar with { Value = "=", Selection = new TextSelection(1, 1) }, focused: 3).Should().ContainSingle()
            .Which.Change.Edit.Should().Be(new FieldEdit("=1", 1, 1, 0));
    }

    [Fact]
    public void AFieldIsFollowedByItsId_WhereverItStandsInTheTree()
    {
        var other = Holding(SemanticRole.TextField, 9, "Ada", caret: null);
        var before = Holding(SemanticRole.TextField, 7, "Ada", caret: 3);
        var now = before with { Value = "Adam", Selection = new TextSelection(4, 4) };

        FieldReading.Told([before, other], [other, now], focused: 7, FieldReading.AndroidLimit)
            .Should().ContainSingle().Which.Index.Should().Be(1);
        FieldReading.Told([other], [other, now], focused: 7, FieldReading.AndroidLimit).Should().BeEmpty("it just arrived");
        FieldReading.Told([], [now], focused: 7, FieldReading.AndroidLimit).Should().BeEmpty();
    }

    // ---- The part a platform takes ---------------------------------------------------------------

    /// <summary>
    /// The events of a keystroke cross to Android in a buffer they share, and one that finds no room in it is dropped: the
    /// text before an edit goes in UTF-8, and the text of each event in UTF-16 (<c>AccessibilityEvent.writeToParcel</c>).
    /// </summary>
    [Fact]
    public void TwoKeystrokesInALongText_OfAnyScript_FitWhatAndroidCarriesAtOnce()
    {
        const int buffer = (1024 * 1024 - 2 * 4096) / 2;   // half of BINDER_VM_SIZE, what calls nobody waits for may take
        var text = string.Concat(Enumerable.Repeat(new string('\u6F22', 299) + "\n", 400));

        var change = FieldReading.Between(Code(text, 60_000), Code(text.Insert(60_000, "\u5B57"), 60_001),
            FieldReading.AndroidLimit)!.Value;

        change.Edit!.Value.Added.Should().Be(1);
        change.Text.Length.Should().BeGreaterThan(20_000, "a page is long enough to read on from");
        var keystroke = Encoding.UTF8.GetByteCount(change.Edit.Value.Before) + 2 * Encoding.Unicode.GetByteCount(change.Text);
        (2 * keystroke).Should().BeLessThan(buffer);
    }

    [Fact]
    public void ATextWithinTheLimit_IsHandedWhole() =>
        FieldReading.PartOf("line 1\nline 2", 9, 13).Should().Be(new FieldPart("line 1\nline 2", 0));

    [Fact]
    public void APage_StandsStillWhileTheCaretMovesInIt_StartsAtALine_AndKeepsTheCaretFromItsEnds()
    {
        var text = Numbered(400);
        const int limit = 160;
        var pages = new HashSet<int>();
        for (var caret = 0; caret <= text.Length; caret++)
        {
            var part = FieldReading.PartOf(text, caret, limit);
            pages.Add(part.Start);

            part.Text.Length.Should().BeLessThanOrEqualTo(limit);
            text[part.Start..].Should().StartWith(part.Text);
            if (part.Start > 0)
            {
                text[part.Start - 1].Should().Be('\n', "the page at {0} starts at a line", part.Start);
                (caret - part.Start).Should().BeGreaterThanOrEqualTo(limit / 8, "caret {0}", caret);
            }
            if (part.Start + part.Text.Length < text.Length)
                (part.Start + part.Text.Length - caret).Should().BeGreaterThanOrEqualTo(limit / 8, "caret {0}", caret);
        }
        pages.Count.Should().BeInRange(text.Length / limit, 2 * text.Length / limit + 1, "the pages stand half a limit apart");
    }

    [Fact]
    public void APageOfATextWithNoLines_SplitsNoSurrogatePair()
    {
        var emoji = string.Concat(Enumerable.Repeat("\U0001F600", 300));
        foreach (var text in (string[])[emoji, "a" + emoji])
            for (var caret = 0; caret <= text.Length; caret++)
            {
                var part = FieldReading.PartOf(text, caret, 102).Text;
                char.IsLowSurrogate(part[0]).Should().BeFalse("caret {0}", caret);
                char.IsHighSurrogate(part[^1]).Should().BeFalse("caret {0}", caret);
            }
    }

    /// <summary>
    /// TalkBack's rule for a caret that moved: it speaks what lies between where it was told the caret stood last and where
    /// it is told it stands now, out of the event's own text, says nothing where that text does not reach, and takes the
    /// move that comes with an edit as the edit's.
    /// </summary>
    private sealed class Listener(SemanticNode landed, int limit)
    {
        private int _last = FieldReading.PartOf(landed, limit).Selection!.Value.Focus;

        /// <summary>What it says of a caret that moved, or null when it says nothing of a move.</summary>
        public string? Hears(FieldChange change)
        {
            if (change.Carried is { } carried) _last = carried.Focus;
            if (change.Selection is not { } selection) return null;
            var (from, to) = (Math.Min(_last, selection.Focus), Math.Max(_last, selection.Focus));
            _last = selection.Focus;
            return change.Edit is null ? (change.Heard ?? change.Text)[from..to] : null;
        }
    }

    [Theory]
    [InlineData(1_000_000)]   // a text handed whole
    [InlineData(200)]         // a text many pages long
    public void AReaderThatRemembersThePlaceItWasTold_HearsWhatTheCaretMovedOver_FromPageToPage(int limit)
    {
        var random = new Random(2262);
        var text = Numbered(300);
        var caret = 0;
        var listener = new Listener(Code(text, caret), limit);
        var (slides, typed) = (0, 0);
        for (var step = 0; step < 4000; step++)
        {
            var before = Code(text, caret);
            var (was, at) = (text, caret);
            string? expected = null;
            if (random.Next(8) == 0)
            {
                var added = random.Next(2) == 0 ? "z" : "ab";
                text = text.Insert(caret, added);
                caret += added.Length;
                typed++;
            }
            else
            {
                // A character, a word or a line, down more often than up: from the start to the end and about.
                var distance = random.Next(3) switch { 0 => 1, 1 => 5, _ => 9 } * (random.Next(5) < 2 ? -1 : 1);
                caret = Math.Clamp(caret + distance, 0, text.Length);
                expected = text[Math.Min(at, caret)..Math.Max(at, caret)];
            }

            var change = FieldReading.Between(before, Code(text, caret), limit);

            if (was == text && at == caret)
            {
                change.Should().BeNull();
                continue;
            }
            change!.Value.Text.Length.Should().BeLessThanOrEqualTo(limit);
            if (change.Value.Carried is not null) slides++;
            listener.Hears(change.Value).Should().Be(expected, "step {0} went from {1} to {2}", step, at, caret);
            (change.Value.Edit is null).Should().Be(expected is not null);
            if (change.Value.Edit is not { } edit) continue;
            // The edit, made to the text it says was there, is the text that is there now.
            var made = edit.Before.Remove(edit.From, edit.Removed)
                .Insert(edit.From, change.Value.Text.Substring(edit.From, edit.Added));
            var both = Math.Min(made.Length, change.Value.Text.Length);
            made[..both].Should().Be(change.Value.Text[..both], "step {0} typed at {1}", step, at);
        }
        typed.Should().BeGreaterThan(300);
        if (limit == 200) slides.Should().BeGreaterThan(10, "the caret went through many pages");
        else slides.Should().Be(0);
    }

    [Fact]
    public void AnEditThatBringsTheTextWithinTheLimit_TellsWhereTheCaretIsCountedNow()
    {
        // The caret stands on the second page of 201 code units; one goes ahead of it, and the text is handed whole.
        var before = Fives(40) + "x";
        const int caret = 170;
        FieldReading.PartOf(before, caret, 200).Start.Should().Be(100);

        var change = FieldReading.Between(Code(before, caret), Code(before.Remove(182, 1), caret), 200)!.Value;

        change.Text.Should().Be(before.Remove(182, 1));
        (change.Edit!.Value.From, change.Edit.Value.Removed, change.Edit.Value.Added).Should().Be((182, 1, 0));
        change.Selection.Should().Be(new TextSelection(caret, caret), "it did not move in the text, and is counted elsewhere");
    }

    [Fact]
    public void AnEditOnAnotherPage_SaysNothing_AndCarriesThePlaceTheReaderRemembers()
    {
        // The caret stands on the page that starts at 100 of a text of 400, and four code units come at its start.
        var before = Fives(80);
        var after = "abc\n" + before;

        var stays = FieldReading.Between(Code(before, 170), Code(after, 174), 200)!.Value;
        stays.Edit.Should().BeNull("the reader is handed none of what was edited");
        stays.Selection.Should().BeNull("the caret stands before the same character");
        stays.Carried!.Value.Focus.Should().Be(FieldReading.PartOf(Code(after, 174), 200).Selection!.Value.Focus);

        // And one that also moved is a move from there, over the line it crossed.
        var moves = FieldReading.Between(Code(before, 170), Code(after, 179), 200)!.Value;
        moves.Edit.Should().BeNull();
        moves.Text[moves.Carried!.Value.Focus..moves.Selection!.Value.Focus].Should().Be("0034\n");
    }

    /// <summary>Lines of four digits: each is five code units with its break.</summary>
    private static string Fives(int lines) => string.Concat(Enumerable.Range(0, lines).Select(line => $"{line:0000}\n"));

    [Fact]
    public void ReadingALongDocumentEveryFrame_JoinsItOnce_UntilItIsEdited()
    {
        var controller = new CodeEditorController(Numbered(5000), CodeLanguages.PlainText);
        var first = controller.ReadWhole().Text;
        controller.Selection = new CodeRange(new CodePosition(4000, 2));

        controller.ReadWhole().Text.Should().BeSameAs(first, "a caret that moved is another place in the same text");

        controller.Insert("x");
        controller.ReadWhole().Text.Should().Be(controller.Document.Text).And.NotBe(first);
    }
}
