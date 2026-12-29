using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What language services say inside the lines of a document (#1124): the cells a hint takes in its line, and how the
/// caret, the pointer, the selection, the clipboard and an edit pass it by, driven by keys and presses. On a grid of cells
/// 10 by 20, so a cell reads off a coordinate.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeInlayHintsTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeInlayHintsTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private static CodeInlayHint Name(int line, int column, string label) =>
        new(new CodePosition(line, column), label, CodeInlayHintKind.Parameter);

    private static CodeInlayHint Type(int line, int column, string label) => new(new CodePosition(line, column), label);

    /// <summary>Answers the same hints to every question that asks about their lines, at once, and keeps what it was
    /// asked.</summary>
    private sealed class Fixed(params CodeInlayHint[] hints) : ICodeInlayHintProvider
    {
        public List<CodeRange> Asked { get; } = [];

        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation)
        {
            Asked.Add(range);
            return Task.FromResult<IReadOnlyList<CodeInlayHint>?>(hints);
        }
    }

    /// <summary>Answers each question when the test says so.</summary>
    private sealed class Slow : ICodeInlayHintProvider
    {
        public List<(TaskCompletionSource<IReadOnlyList<CodeInlayHint>?> Answer, CancellationToken Token)> Asked { get; } = [];

        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation)
        {
            var answer = new TaskCompletionSource<IReadOnlyList<CodeInlayHint>?>();
            Asked.Add((answer, cancellation));
            return answer.Task;
        }
    }

    private static CodeEditorController Editor(string text, params ICodeInlayHintProvider[] providers)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp) { Grid = new CodeGrid(Point.Zero, new Size(10, 20)) };
        editor.InlayHints.Delay = TimeSpan.Zero;
        editor.InlayHints.ViewDelay = TimeSpan.Zero;
        foreach (var provider in providers) editor.InlayHints.Providers.Add(provider);
        editor.InlayHints.Enabled = true;
        return editor;
    }

    /// <summary>An editor whose hints were answered once, so every edit after shows what is carried.</summary>
    private static CodeEditorController Kept(string text, params CodeInlayHint[] hints)
    {
        var slow = new Slow();
        var editor = Editor(text, slow);
        slow.Asked[0].Answer.SetResult(hints);
        return editor;
    }

    private static void At(CodeEditorController editor, int line, int column) =>
        editor.Selection = new CodeRange(new CodePosition(line, column));

    private static bool Press(CodeEditorController editor, string key, KeyModifiers modifiers = KeyModifiers.None) =>
        editor.HandleKey(key, modifiers, KeyboardConvention.Standard, null);

    /// <summary>The cell the caret is drawn at.</summary>
    private static float Cell(CodeEditorController editor) => editor.CaretRect(editor.Caret).X / 10;

    /// <summary>Line <paramref name="line"/> with its hints in it, each in brackets, and the caret as a bar where it is
    /// drawn, by the side of a hint the engine draws it on.</summary>
    private static string Shown(CodeEditorController editor, int line)
    {
        var cells = editor.CellsOf(line);
        var text = editor.Document.Line(line);
        var shown = "";
        for (var column = 0; column <= text.Length; column++)
        {
            var caret = editor.Caret == new CodePosition(line, column);
            var at = cells.EndOf(column);
            if (caret && cells.CellOf(column) == at) (shown, caret) = (shown + "|", false);
            foreach (var hint in cells.Hints.Where(hint => hint.Position.Column == column))
            {
                shown += $"\u27E8{hint.Label}\u27E9";
                at += hint.Cells;
                if (caret && cells.CellOf(column) == at) (shown, caret) = (shown + "|", false);
            }
            caret.Should().BeFalse("the caret stands on one side of a hint, never inside it");
            if (column < text.Length) shown += text[column];
        }
        return shown;
    }

    // ---- the cells ---------------------------------------------------------------------------------------

    [Fact]
    public void AHint_TakesItsLabelsCellsAtItsSize_OneOfRoom_AndTheOnesItLeavesEmpty()
    {
        Name(0, 0, "amount:").Cells.Should().Be(7 + 1, "seven characters at nine tenths are six cells and a bit");
        (Name(0, 0, "amount:") with { SpaceAfter = true }).Cells.Should().Be(7 + 1 + 1);
        (Name(0, 0, "amount:") with { SpaceBefore = true, SpaceAfter = true }).Cells.Should().Be(7 + 1 + 2);
        Type(0, 0, "列").Cells.Should().Be(2 + 1, "a wide character takes two");
    }

    [Fact]
    public void WhatFollowsAHint_IsDrawnThatMuchFurther()
    {
        var hint = Name(0, 4, "amount:");
        var cells = Editor("Add(1);", new Fixed(hint)).CellsOf(0);

        cells.EndOf(4).Should().Be(4);
        cells.StartOf(4).Should().Be(4 + hint.Cells);
        cells.StartOf(5).Should().Be(5 + hint.Cells);
        cells.Width.Should().Be(7 + hint.Cells);
        cells.ElementAt(3).Should().Be(new CodeCell(3, 4, 3, 1), "the bracket before it is as wide as it was");
    }

    [Theory]
    [InlineData("a\tb", 1)]
    [InlineData("\t\tb", 1)]
    [InlineData("ab\tc\td", 0)]
    public void ATabAfterAHint_KeepsTheWidthItHad(string text, int column)
    {
        var plain = new CodeLineCells(text, 4);
        var hinted = new CodeLineCells(text, 4, [Type(0, column, "abc")]);

        for (var i = 0; i < plain.Count; i++) hinted.ElementAt(i).Width.Should().Be(plain.ElementAt(i).Width);
    }

    [Fact]
    public void OverTheRandomLinesOfASeed_EveryStretchIsThePlainOne_MovedByTheHintsBeforeIt()
    {
        var random = new Random(1124);
        string[] pieces = ["a", "b1", "_", " ", "\t", "(", ")", ",", "列", "👍🏽", "e\u0301"];
        for (var round = 0; round < 400; round++)
        {
            var text = string.Concat(Enumerable.Range(0, random.Next(0, 9)).Select(_ => pieces[random.Next(pieces.Length)]));
            var plain = new CodeLineCells(text, 4);
            var bounds = Enumerable.Range(0, plain.Count).Select(i => plain.ElementAt(i).Start).Append(text.Length).ToArray();
            var hints = Enumerable.Range(0, random.Next(0, 4))
                .Select(i => new CodeInlayHint(new CodePosition(0, bounds[random.Next(bounds.Length)]), new string('x', random.Next(1, 9)),
                    random.Next(2) == 0 ? CodeInlayHintKind.Type : CodeInlayHintKind.Parameter) { SpaceAfter = random.Next(2) == 0 })
                .OrderBy(hint => hint.Position.Column).ToArray();
            var cells = new CodeLineCells(text, 4, hints);

            int Until(int column, bool with) => hints
                .Where(hint => hint.Position.Column < column || (with && hint.Position.Column == column)).Sum(hint => hint.Cells);
            foreach (var column in bounds)
            {
                cells.StartOf(column).Should().Be(plain.CellOf(column) + Until(column, true), $"{round}, {text}, {column}");
                cells.EndOf(column).Should().Be(plain.CellOf(column) + Until(column, false), $"{round}, {text}, {column}");
                cells.CellOf(column).Should().BeInRange(cells.EndOf(column), cells.StartOf(column));
                cells.ColumnAt(cells.CellOf(column)).Should().BeOneOf([column, .. bounds.Where(other =>
                    plain.CellOf(other) == plain.CellOf(column))], "a press where the caret is lands there");
            }
            for (var cell = 0.25f; cell < cells.Width; cell += 0.5f)
            {
                var on = hints.Where(hint => cell > cells.EndOf(hint.Position.Column) && cell < cells.StartOf(hint.Position.Column)).ToArray();
                if (on.Length == 0) continue;
                cells.ColumnUnder(cell).Should().Be(-1, $"{round}, {text}, {cell}");
                cells.ColumnAt(cell).Should().Be(on[0].Position.Column, $"{round}, {text}, {cell}");
            }
            cells.Width.Should().Be(plain.Width + hints.Sum(hint => hint.Cells));
            cells.WithoutHints.Width.Should().Be(plain.Width);
        }
    }

    [Fact]
    public void TheWidestLine_CountsItsHints()
    {
        var hint = Type(1, 5, "IEnumerable<string>");
        var editor = Editor("a longer line here\nshort\nx", new Fixed(hint));

        editor.WidestLine.Should().Be(5 + hint.Cells);
        editor.InlayHints.Enabled = false;
        editor.WidestLine.Should().Be(18);
    }

    // ---- the caret ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, "Add(⟨h⟩|1);")]
    [InlineData("Add(-1);", 4, CodeInlayHintKind.Parameter, "Add(⟨h⟩|-1);")]
    [InlineData("var x = 1;", 5, CodeInlayHintKind.Type, "var x|⟨h⟩ = 1;")]
    [InlineData("f() {", 3, CodeInlayHintKind.Type, "f()|⟨h⟩ {")]
    [InlineData("var x = 1;", 4, CodeInlayHintKind.Type, "var ⟨h⟩|x = 1;")]
    [InlineData("Select(x => x)", 7, CodeInlayHintKind.Type, "Select(⟨h⟩|x => x)")]
    [InlineData(".Where(x)", 9, CodeInlayHintKind.Type, ".Where(x)|⟨h⟩")]
    [InlineData("x", 0, CodeInlayHintKind.Type, "⟨h⟩|x")]
    public void TheCaret_StandsByTheTextTheHintIsAbout(string text, int column, CodeInlayHintKind kind, string shown)
    {
        var editor = Editor(text, new Fixed(new CodeInlayHint(new CodePosition(0, column), "h", kind)));
        At(editor, 0, column);

        Shown(editor, 0).Should().Be(shown);
    }

    [Fact]
    public void WithSeveralAtOnePlace_TheyAreDrawnAsAnswered_AndTheCaretIsAfterTheLastAboutWhatFollows()
    {
        var editor = Editor("Select(x => x)", new Fixed(Name(0, 7, "selector:"), Type(0, 7, "int")));
        At(editor, 0, 7);

        Shown(editor, 0).Should().Be("Select(⟨selector:⟩⟨int⟩|x => x)");
    }

    [Fact]
    public void TheArrows_StepOverAHint_AndNoneOfThemStopsTwice()
    {
        var hint = Name(0, 4, "amount:");
        var editor = Editor("Add(1);", new Fixed(hint));
        At(editor, 0, 3);

        var columns = new List<(int, float)>();
        foreach (var key in new[] { "ArrowRight", "ArrowRight", "ArrowLeft", "ArrowLeft", "End", "Home" })
        {
            Press(editor, key).Should().BeTrue();
            columns.Add((editor.Caret.Column, Cell(editor)));
        }

        columns.Should().Equal((4, 4 + hint.Cells), (5, 5 + hint.Cells), (4, 4 + hint.Cells), (3, 3), (7, 7 + hint.Cells), (0, 0));
    }

    [Fact]
    public void DownAndUp_KeepTheColumnTheEyeFollows()
    {
        var hint = Name(0, 4, "amount:");
        var editor = Editor("Add(1);\nabcdefghijklmnopqrstuvwxyz\nAdd(1);", new Fixed(hint));
        At(editor, 0, 5);

        Press(editor, "ArrowDown");
        editor.Caret.Should().Be(new CodePosition(1, 5 + hint.Cells), "it goes straight down on screen");
        Press(editor, "ArrowUp");
        editor.Caret.Should().Be(new CodePosition(0, 5));
    }

    [Fact]
    public void BackspaceAndDelete_TakeTheTextOnEitherSide_AndNeverTheHint()
    {
        var editor = Kept("Add(1);", Name(0, 4, "amount:"));
        At(editor, 0, 4);

        Press(editor, "Delete");
        Shown(editor, 0).Should().Be("Add(⟨amount:⟩|);");
        editor.Type('2');
        editor.Type('2');
        Shown(editor, 0).Should().Be("Add(⟨amount:⟩22|);");
        Press(editor, "Backspace");
        Press(editor, "Backspace");
        Shown(editor, 0).Should().Be("Add(⟨amount:⟩|);");
        editor.Undo();
        editor.Document.Text.Should().NotContain("amount");
    }

    [Fact]
    public void AnIndent_IsCountedOnTheText()
    {
        // Seven cells, so a stop counted on what is drawn is another one.
        var editor = Kept("  1,", Name(0, 2, "count:"));
        At(editor, 0, 2);

        Press(editor, "Tab");
        editor.Document.Text.Should().Be("    1,", "to the stop at four");
        Press(editor, "Backspace");
        editor.Document.Text.Should().Be("1,", "back to the one before it");
    }

    [Fact]
    public void AColumnAPersonTypes_IsTheTexts()
    {
        var editor = Editor("Add(1);", new Fixed(Name(0, 4, "amount:")));

        editor.GoTo.Open(CodeGoToMode.Line);
        editor.GoTo.Query = ":1:6";
        editor.GoTo.Accept();

        editor.Caret.Should().Be(new CodePosition(0, 5));
    }

    // ---- the pointer and the selection -------------------------------------------------------------------

    [Theory]
    [InlineData(0.1f)]
    [InlineData(0.9f)]
    public void APressOnAHint_LandsAtItsColumn_AndNothingIsUnderIt(float along)
    {
        var hint = Name(0, 4, "amount:");
        var editor = Editor("Add(1);", new Fixed(hint));
        var on = new Point(10 * (4 + hint.Cells * along), 10);

        editor.PositionAt(on).Should().Be(new CodePosition(0, 4));
        editor.CharacterAt(on).Should().BeNull();
        editor.CharacterAt(new Point(10 * (4 + hint.Cells) + 5, 10)).Should().Be(new CodePosition(0, 4), "the character after it is where it is drawn");
        editor.CharacterAt(new Point(35, 10)).Should().Be(new CodePosition(0, 3));
    }

    [Fact]
    public void ASelection_LeavesOutTheHintsAtItsEnds_AndCoversTheOnesInside()
    {
        var name = Name(0, 4, "amount:");
        var type = Type(0, 5, ": int");
        var editor = Editor("Add(1);\nx", new Fixed(name, type));

        Rect Band(int from, int to)
        {
            editor.Selection = new CodeRange(new CodePosition(0, from), new CodePosition(0, to));
            return editor.SelectionBandsIn(0, 0).Single();
        }

        Band(0, 4).Should().Be(new Rect(0, 0, 40, 20));
        Band(4, 5).Should().Be(new Rect(10 * (4 + name.Cells), 0, 10, 20));
        Band(5, 6).Should().Be(new Rect(10 * (5 + name.Cells + type.Cells), 0, 10, 20), "the caret there is before the type, and the character after it");
        Band(3, 6).Should().Be(new Rect(30, 0, 10 * (3 + name.Cells + type.Cells), 20));
    }

    [Fact]
    public void ACopy_AFind_AndWhatAReaderHears_HaveNoHint()
    {
        var editor = Editor("Add(1);", new Fixed(Name(0, 4, "amount:")));
        editor.SelectAll();

        editor.CopyText().Should().Be("Add(1);");
        editor.FindAll(new CodeSearch("amount")).Should().BeEmpty();
        editor.FindAll(new CodeSearch("(1")).Should().ContainSingle();
        editor.Reading.Text.Should().Be("Add(1);");
        editor.Document.Text.Should().Be("Add(1);");
    }

    // ---- carried through edits ---------------------------------------------------------------------------

    [Theory]
    // A name with a type is typed on, and anything else typed there goes after the type.
    [InlineData("var x = 1;", 5, CodeInlayHintKind.Type, 5, 5, "y", "var xy|⟨h⟩ = 1;")]
    [InlineData("var x = 1;", 5, CodeInlayHintKind.Type, 5, 5, " ", "var x⟨h⟩ | = 1;")]
    [InlineData("var x = 1;", 5, CodeInlayHintKind.Type, 5, 5, ".y", "var x⟨h⟩.y| = 1;")]
    // What is typed at an argument is the argument's, and white space moves it along.
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 4, 4, "2", "Add(⟨h⟩2|1);")]
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 4, 4, "-", "Add(⟨h⟩-|1);")]
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 4, 4, " ", "Add( ⟨h⟩|1);")]
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 4, 5, "22", "Add(⟨h⟩22|);")]
    // Before it and after it the text moves it, or does not.
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 0, 0, "x.", "x.|Add(⟨h⟩1);")]
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 5, 5, "0", "Add(⟨h⟩10|);")]
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 0, 3, "Sum", "Sum|(⟨h⟩1);")]
    // One inside what is replaced goes with it.
    [InlineData("Add(1);", 4, CodeInlayHintKind.Parameter, 3, 6, "", "Add|;")]
    public void AnEdit_MovesAHintWithItsText(string text, int column, CodeInlayHintKind kind, int from, int to, string typed, string shown)
    {
        var editor = Kept(text, new CodeInlayHint(new CodePosition(0, column), "h", kind));

        editor.Apply(new CodeRange(new CodePosition(0, from), new CodePosition(0, to)), typed);

        Shown(editor, 0).Should().Be(shown);
    }

    [Fact]
    public void AnArgumentMovedToALineOfItsOwn_TakesItsNameAlong_AndAnUndoBringsItBack()
    {
        var editor = Kept("Add(1, 2);\nx", Name(0, 4, "a:"), Name(0, 7, "b:"), Type(1, 1, ": int"));
        At(editor, 0, 7);

        Press(editor, "Enter");
        Shown(editor, 0).Should().Be("Add(⟨a:⟩1, ");
        Shown(editor, 1).Trim().Should().Be("⟨b:⟩|2);");
        Shown(editor, 2).Should().Be("x⟨: int⟩");

        editor.Undo();
        Shown(editor, 0).Should().Be("Add(⟨a:⟩1, ⟨b:⟩|2);");
        Shown(editor, 1).Should().Be("x⟨: int⟩");
    }

    [Fact]
    public void AComposition_MovesTheHintAsTypingDoes()
    {
        var editor = Kept("var x = 1;", Type(0, 5, ": int"));
        At(editor, 0, 5);

        editor.SetComposition("か");
        Shown(editor, 0).Should().Be("var xか|⟨: int⟩ = 1;");
        editor.HandleText("化");
        Shown(editor, 0).Should().Be("var x化|⟨: int⟩ = 1;");
    }

    // ---- when they are asked, and about what -------------------------------------------------------------

    private static string Lines(int count) => string.Join("\n", Enumerable.Range(0, count).Select(line => $"line{line}"));

    private static CodeRange Whole(int first, int last) =>
        new(new CodePosition(first, 0), new CodePosition(last, $"line{last}".Length));

    [Fact]
    public void WithNoViewKnown_TheWholeDocumentIsAskedAbout()
    {
        var service = new Fixed();
        Editor(Lines(500), service);

        service.Asked.Should().Equal(Whole(0, 499));
    }

    [Fact]
    public void AView_IsAskedAboutWithAPageOnEachSide_AndAgainOnlyOnceItLeavesThem()
    {
        var service = new Fixed();
        var editor = Editor(Lines(500), service);
        service.Asked.Clear();

        // Lines 100 to 150 are in view: fifty rows, and the one the bottom edge stands on.
        editor.View = new Rect(0, 2000, 400, 1000);
        editor.InlayHints.Check();
        service.Asked.Should().Equal([Whole(49, 201)], "each side has as many lines as the view");

        service.Asked.Clear();
        editor.View = new Rect(0, 2020, 400, 1000);
        editor.View = new Rect(0, 980, 400, 1000);
        editor.View = new Rect(0, 3020, 400, 1000);
        service.Asked.Should().BeEmpty("every line in view was asked about");

        editor.View = new Rect(0, 3040, 400, 1000);
        service.Asked.Should().Equal(Whole(101, 253));

        service.Asked.Clear();
        editor.View = new Rect(0, 9000, 400, 60);
        service.Asked.Should().Equal([Whole(420, 483)], "a small view is asked about with thirty lines on each side");
    }

    [Fact]
    public void AFold_ThatBringsOtherLinesIntoView_AsksAboutThem()
    {
        var service = new Fixed();
        var editor = Editor("a\n" + string.Join("\n", Enumerable.Repeat("    b", 200)) + "\n" + Lines(100), service);
        editor.Folding.Enabled = true;
        editor.View = new Rect(0, 0, 400, 100);
        editor.InlayHints.Check();
        service.Asked[^1].End.Line.Should().Be(35);

        editor.Folding.Toggle(0);

        service.Asked[^1].End.Line.Should().BeGreaterThan(200, "the lines under the fold are in view now");
    }

    [Fact]
    public void OnceAnEditIsAnsweredWithNoPause_TheViewIsFollowedStill()
    {
        var service = new Fixed(Name(0, 0, "h"));
        var editor = Editor(string.Join("\n", Enumerable.Repeat("x", 300)), service);
        editor.View = new Rect(0, 0, 400, 100);
        editor.Type('a');
        service.Asked.Clear();

        editor.View = new Rect(0, 200 * 20, 400, 100);

        service.Asked.Should().ContainSingle().Which.End.Line.Should().BeGreaterThan(200);
    }

    [Fact]
    public async Task WhileKeysGoOn_NothingIsAsked_AndTheLastOneIsAnswered()
    {
        var service = new Fixed(Name(0, 0, "h"));
        var editor = Editor("x", service);
        service.Asked.Clear();
        var ui = new HeldUiThread();
        UiDispatcher.Current = ui;
        editor.InlayHints.Delay = TimeSpan.FromMilliseconds(40);
        for (var i = 0; i < 6; i++) editor.Type('a');
        service.Asked.Should().BeEmpty();

        await ui.RunUntil(() => service.Asked.Count > 0);
        await ui.RunFor(editor.InlayHints.Delay);
        service.Asked.Should().ContainSingle();
    }

    [Fact]
    public void AnAnswerAboutTheTextBefore_IsNotTaken()
    {
        var slow = new Slow();
        var editor = Editor("Add(1);", slow);

        editor.Apply(new CodeRange(CodePosition.Start), "x.");
        slow.Asked[0].Token.IsCancellationRequested.Should().BeTrue();
        slow.Asked[0].Answer.SetResult([Name(0, 4, "a:")]);
        editor.InlayHints.Items.Should().BeEmpty();

        slow.Asked[1].Answer.SetResult([Name(0, 6, "a:")]);
        Shown(editor, 0).Should().Be("x.|Add(⟨a:⟩1);");

        // Taken away while its answer is out, with nobody left to ask about the text there is.
        editor.InlayHints.Check();
        editor.InlayHints.Providers.Clear();
        editor.Apply(new CodeRange(CodePosition.Start), "y.");
        slow.Asked[2].Answer.SetResult([Name(0, 0, "late:")]);
        Shown(editor, 0).Should().Be("y.|x.Add(⟨a:⟩1);");
    }

    [Fact]
    public void SeveralServices_AreAllAsked_AndTheirHintsStandInTheirOrder()
    {
        var editor = Editor("Add(1, 2)\ny", new Fixed(Type(1, 1, ": y"), Name(0, 7, "b:"), Name(0, 4, "a:")),
            new Fixed(Type(0, 4, "int"), Type(0, 9, ": int")));

        Shown(editor, 0).Should().Be("|Add(⟨a:⟩⟨int⟩1, ⟨b:⟩2)⟨: int⟩");
        // Whatever order each answered in, they are the document's: the map and the widest line walk them once.
        editor.InlayHints.Items.Select(hint => hint.Label).Should().Equal("a:", "int", "b:", ": int", ": y");
    }

    private sealed class Throwing : ICodeInlayHintProvider
    {
        public bool Throws = true;

        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation) =>
            Throws ? throw new InvalidOperationException("the server is gone")
                : Task.FromResult<IReadOnlyList<CodeInlayHint>?>([Name(0, 0, "h")]);
    }

    [Fact]
    public void AServiceThatThrows_IsReported_AndLeavesTheOthersHints_OrTheOnesThereWere()
    {
        var service = new Throwing();
        var editor = Editor("Add(1)", service, new Fixed(Name(0, 4, "a:")));
        editor.InlayHints.Items.Select(hint => hint.Label).Should().Equal("a:");

        var failures = new List<Exception>();
        editor.InlayHints.Failed += failures.Add;
        editor.InlayHints.Providers.RemoveAt(1);
        editor.InlayHints.Check();
        failures.Should().ContainSingle().Which.Message.Should().Be("the server is gone");
        editor.InlayHints.Items.Select(hint => hint.Label).Should().Equal(["a:"], "a failure says nothing of the text");

        service.Throws = false;
        editor.InlayHints.Check();
        editor.InlayHints.Items.Select(hint => hint.Label).Should().Equal("h");
    }

    [Fact]
    public void AnotherDocument_HasNone_AndTurningThemOffTakesThemAway()
    {
        var slow = new Slow();
        var editor = Editor("Add(1)", slow);
        slow.Asked[0].Answer.SetResult([Name(0, 4, "a:")]);

        editor.Document = CodeDocument.FromText("Add(1)");
        editor.InlayHints.Items.Should().BeEmpty("it was said of the other one");
        slow.Asked[1].Answer.SetResult([Name(0, 4, "a:")]);
        editor.InlayHints.Items.Should().ContainSingle();

        editor.Highlighter.UseLanguage(CodeLanguages.TypeScript);
        slow.Asked.Should().HaveCount(3, "the same text is something else in another language");

        editor.InlayHints.Enabled = false;
        editor.InlayHints.Items.Should().BeEmpty();
        editor.Type('x');
        slow.Asked.Should().HaveCount(3, "nothing is asked while they are off");
    }

    /// <summary>A host may draw the editor from any session's news, and the first of them come before the change itself is
    /// heard.</summary>
    [Fact]
    public void AShorterDocument_HasNoneOfTheOnesBefore_WhoeverDrawsItFirst()
    {
        var slow = new Slow();
        var editor = Editor(Lines(50), slow);
        slow.Asked[0].Answer.SetResult([Type(40, 2, ": int")]);
        var drawn = new List<(int, int)>();
        editor.GoTo.Changed += () => drawn.Add((editor.WidestLine, editor.InlayHints.Items.Count));
        editor.GoTo.Open(CodeGoToMode.Line);
        drawn.Clear();

        editor.Document = CodeDocument.FromText("ab");

        drawn.Should().Equal([(2, 0)], "the field closes with the file it was opened over");
    }

    /// <summary>A key typed with the caret out of view brings it back, which shows lines nobody asked about.</summary>
    [Fact]
    public async Task AViewThatMovesAsAKeyIsTyped_AsksNothingBeforeTheTypingRests()
    {
        var service = new Fixed();
        var editor = Editor(Lines(500), service);
        editor.View = new Rect(0, 8000, 400, 200);
        editor.InlayHints.Check();
        service.Asked.Clear();
        var ui = new HeldUiThread();
        UiDispatcher.Current = ui;
        editor.InlayHints.Delay = TimeSpan.FromMilliseconds(40);

        editor.Type('a');
        editor.View = new Rect(0, 0, 400, 200);
        service.Asked.Should().BeEmpty("a hint would move the line under who types");

        await ui.RunUntil(() => service.Asked.Count > 0);
        service.Asked.Should().ContainSingle().Which.Start.Line.Should().Be(0, "it is about the view there is by then");
        editor.View = new Rect(0, 8000, 400, 200);
        await ui.RunUntil(() => service.Asked.Count > 1);
        service.Asked.Should().HaveCount(2, "and a view that moves by itself asks again");
    }

    [Fact]
    public void TheSameAnswer_IsNoChange()
    {
        var editor = Editor("Add(1)", new Fixed(Name(0, 4, "a:")));
        var changes = 0;
        editor.InlayHints.Changed += () => changes++;

        editor.InlayHints.Check();
        changes.Should().Be(0);
    }

    [Fact]
    public void AnAnswer_IsCutToWhatCanBeDrawn()
    {
        var editor = Editor("ab\ncd", new Fixed(
            Type(0, 1, ""), Type(0, 1, "  "), Type(0, 9, "outside"), Type(7, 0, "outside"),
            Type(0, 2, "two\nlines"), Type(1, 0, new string('x', 42) + "👍🏽" + "yy"), Type(1, 1, new string('x', 43))));

        editor.InlayHints.Items.Select(hint => hint.Label).Should()
            .Equal("two lines", new string('x', 42) + "\u2026", new string('x', 43));
    }
}
