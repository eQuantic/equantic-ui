using System.Diagnostics;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The formatting of the code editor's engine, with no screen (#1122): which provider answers, that an answer is one undo
/// step written as small as what it changes, and that the carets and the view stay on their code.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeFormattingTests : IDisposable
{
    private const string Text = "class A\n{\nint  total=1;\n  int other = 2;\n}";
    private const string Formatted = "class A\n{\n    int total = 1;\n    int other = 2;\n}";

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeFormattingTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private sealed class Provider(Func<CodeFormattingRequest, Task<IReadOnlyList<CodeTextEdit>?>> answer) : ICodeFormattingProvider
    {
        public Provider(Func<CodeFormattingRequest, IReadOnlyList<CodeTextEdit>?> answer) : this(request => Task.FromResult(answer(request)))
        {
        }

        public List<CodeFormattingRequest> Asked { get; } = [];

        public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation)
        {
            Asked.Add(request);
            return answer(request);
        }
    }

    private static CodeRange On(int line, int from, int to) => new(new CodePosition(line, from), new CodePosition(line, to));

    /// <summary>A formatter that answers the whole text again, as most do.</summary>
    private static Provider Whole(string formatted) =>
        new(request => [new CodeTextEdit(new CodeRange(CodePosition.Start, request.Document.End), formatted)]);

    private static CodeEditorController Editor(string text, params ICodeFormattingProvider[] providers)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        foreach (var provider in providers) editor.Formatting.Providers.Add(provider);
        return editor;
    }

    private static bool Format(CodeEditorController editor) =>
        editor.HandleKey("F", KeyModifiers.Shift | KeyModifiers.Alt, KeyboardConvention.Standard, null);

    private static bool FormatSelection(CodeEditorController editor) =>
        editor.HandleKey("k", KeyModifiers.Command, KeyboardConvention.Standard, null)
        && editor.HandleKey("f", KeyModifiers.Command, KeyboardConvention.Standard, null);

    // ---- the document ---------------------------------------------------------------------------------------

    [Fact]
    public void TheDocumentIsFormatted_AsOneUndoStep()
    {
        var provider = Whole(Formatted);
        var editor = Editor(Text, provider);
        Format(editor).Should().BeTrue();
        editor.Document.Text.Should().Be(Formatted);
        provider.Asked.Should().ContainSingle().Which.Should().Match<CodeFormattingRequest>(asked =>
            asked.Range == null && asked.IndentWidth == 4 && asked.InsertSpaces);
        editor.Undo();
        editor.Document.Text.Should().Be(Text);
    }

    [Fact]
    public void FormattedAlready_WritesNothing_AndLeavesNothingToUndo()
    {
        var edits = 0;
        var none = Editor(Formatted, new Provider(_ => (IReadOnlyList<CodeTextEdit>?)[]));
        var same = Editor(Formatted, Whole(Formatted));
        foreach (var editor in new[] { none, same })
        {
            editor.Changed += _ => edits++;
            Format(editor).Should().BeTrue();
            editor.CanExecute(CodeCommand.Undo).Should().BeFalse();
            editor.Formatting.IsFormatting.Should().BeFalse();
        }
        edits.Should().Be(0);
    }

    [Fact]
    public void OneItIsNotFor_IsPassedOver_AndTheFirstThatAnswersIsTaken()
    {
        var first = new Provider(_ => (IReadOnlyList<CodeTextEdit>?)null);
        var third = Whole("never");
        var editor = Editor(Text, first, Whole(Formatted), third);
        Format(editor);
        editor.Document.Text.Should().Be(Formatted);
        first.Asked.Should().ContainSingle();
        third.Asked.Should().BeEmpty();
    }

    [Fact]
    public void OneThatFails_IsReported_AndTheNextIsAsked()
    {
        var failed = new List<string>();
        var editor = Editor(Text, new Provider(new Func<CodeFormattingRequest, IReadOnlyList<CodeTextEdit>?>(_ => throw new InvalidOperationException("down"))), Whole(Formatted));
        editor.Formatting.Failed += error => failed.Add(error.Message);
        Format(editor);
        editor.Document.Text.Should().Be(Formatted);
        failed.Should().Equal("down");
    }

    [Fact]
    public void InAReadOnlyEditor_AndWithNoProvider_TheKeysAreTheApps()
    {
        var provider = Whole(Formatted);
        var read = Editor(Text, provider);
        read.ReadOnly = true;
        Format(read).Should().BeFalse();
        read.CanExecute(CodeCommand.FormatDocument).Should().BeFalse();
        provider.Asked.Should().BeEmpty();

        var alone = Editor(Text);
        Format(alone).Should().BeFalse();
        alone.CanExecute(CodeCommand.FormatSelection).Should().BeFalse();
    }

    [Fact]
    public void AnAnswerAfterAnEdit_IsDropped()
    {
        var late = new TaskCompletionSource<IReadOnlyList<CodeTextEdit>?>();
        var editor = Editor(Text, new Provider(_ => late.Task));
        Format(editor);
        editor.Formatting.IsFormatting.Should().BeTrue();
        editor.Insert("x");
        editor.Formatting.IsFormatting.Should().BeFalse();
        late.SetResult([new CodeTextEdit(On(0, 0, 5), "struct")]);
        editor.Document.Text.Should().Be("x" + Text);
    }

    [Fact]
    public void EditsThatOverlap_OrStandOutside_WriteNothing()
    {
        var failed = 0;
        foreach (var edits in new CodeTextEdit[][]
                 {
                     [new(On(0, 0, 5), "a"), new(On(0, 3, 7), "b")],
                     [new(On(0, 0, 5), "a"), new(On(40, 0, 1), "b")],
                 })
        {
            var editor = Editor(Text, new Provider(_ => (IReadOnlyList<CodeTextEdit>?)edits));
            editor.Formatting.Failed += _ => failed++;
            Format(editor);
            editor.Document.Text.Should().Be(Text);
        }
        failed.Should().Be(2);
    }

    // ---- the selection --------------------------------------------------------------------------------------

    /// <summary>A formatter of ranges: the lines of the range indented by four.</summary>
    private static Provider Ranges() => new(request =>
    {
        var edits = new List<CodeTextEdit>();
        for (var line = request.Range!.Value.Start.Line; line <= request.Range.Value.End.Line; line++)
        {
            var text = request.Document.Line(line);
            edits.Add(new CodeTextEdit(On(line, 0, text.Length - text.TrimStart().Length), "    "));
        }
        return edits;
    });

    [Fact]
    public void EverySelectionIsFormatted_AsOneUndoStep_AndNothingBetweenThem()
    {
        const string text = "a\nb\nc\nd\ne";
        var provider = Ranges();
        var editor = Editor(text, provider);
        editor.Selections = [new CodeRange(new CodePosition(3, 0), new CodePosition(4, 1)), On(0, 0, 1)];
        FormatSelection(editor).Should().BeTrue();
        editor.Document.Text.Should().Be("    a\nb\nc\n    d\n    e");
        provider.Asked.Select(asked => asked.Range!.Value.Start.Line).Should().Equal(0, 3);
        editor.Selections.Should().HaveCount(2, "a formatting takes no caret away");
        editor.Undo();
        editor.Document.Text.Should().Be(text);
    }

    [Fact]
    public void WithNothingSelected_TheCaretsLineIsFormatted()
    {
        var editor = Editor("a\nb\nc", Ranges());
        editor.Selection = new CodeRange(new CodePosition(1, 1));
        FormatSelection(editor);
        editor.Document.Text.Should().Be("a\n    b\nc");
        editor.Caret.Should().Be(new CodePosition(1, 5));
    }

    [Fact]
    public void SelectionsOnOneLine_AreOneQuestion()
    {
        var provider = Ranges();
        var editor = Editor("abc def\nb", provider);
        editor.Selections = [new CodeRange(new CodePosition(0, 1)), new CodeRange(new CodePosition(0, 5))];
        FormatSelection(editor);
        provider.Asked.Should().ContainSingle();
        editor.Document.Line(0).Should().Be("    abc def");
    }

    /// <summary>A formatter that answers at once, as one that runs in the app does, is asked about the selection after the
    /// one before is over and not inside it: a caret on each of a few thousand lines ran out of the thread's stack.</summary>
    [Fact]
    public void ManySelections_AnsweredAtOnce_AreAskedFromTheSameDepth()
    {
        var depths = new List<int>();
        var provider = new Provider(request =>
        {
            depths.Add(new StackTrace().FrameCount);
            var line = request.Range!.Value.Start.Line;
            return [new CodeTextEdit(On(line, 0, 0), " ")];
        });
        var editor = Editor(string.Join("\n", Enumerable.Repeat("a", 60)), provider);
        editor.Selections = [.. Enumerable.Range(0, 60).Select(line => new CodeRange(new CodePosition(line, 1)))];
        FormatSelection(editor).Should().BeTrue();
        editor.Document.Text.Should().Be(string.Join("\n", Enumerable.Repeat(" a", 60)));
        depths.Should().HaveCount(60);
        depths[^1].Should().BeLessThan(depths[0] + 10);
    }

    /// <summary>A formatter that answers whole lines, whatever part of them it is asked about.</summary>
    private static Provider Lines() => new(request =>
    {
        var edits = new List<CodeTextEdit>();
        for (var line = request.Range!.Value.Start.Line; line <= request.Range.Value.End.Line; line++)
        {
            var text = request.Document.Line(line);
            edits.Add(new CodeTextEdit(On(line, 0, text.Length), "    " + text.Trim()));
        }
        return edits;
    });

    /// <summary>Two selections of one line are answered with that line twice, and it is written once.</summary>
    [Fact]
    public void SelectionsWhoseAnswersMeet_AreAskedAboutAgain_AsTheRangeTheySpan()
    {
        var provider = Lines();
        var failed = new List<string>();
        var editor = Editor("a = b\nc\nd", provider);
        editor.Formatting.Failed += error => failed.Add(error.Message);
        editor.Selections = [On(0, 0, 1), On(0, 4, 5), On(2, 0, 1)];
        FormatSelection(editor).Should().BeTrue();
        failed.Should().BeEmpty();
        editor.Document.Text.Should().Be("    a = b\nc\n    d");
        provider.Asked.Select(asked => asked.Range).Should().Equal(On(0, 0, 1), On(0, 4, 5), On(0, 0, 5), On(2, 0, 1));
        editor.Undo();
        editor.Document.Text.Should().Be("a = b\nc\nd");
    }

    /// <summary>The range two selections span may meet the answer of one before them, which it is joined to as well.</summary>
    [Fact]
    public void ARangeJoined_IsJoinedAgain_WhereItsAnswerMeetsAnother()
    {
        // The whole text again for a range of two lines, and the line alone for a range in one.
        var lines = Lines();
        var provider = new Provider(request => request.Range!.Value is var range && range.Start.Line != range.End.Line
            ? [new CodeTextEdit(new CodeRange(CodePosition.Start, request.Document.End), "all")]
            : lines.FormatAsync(request, default).Result);
        var editor = Editor("a\nb\nc d\ne", provider);
        editor.Selections = [On(0, 0, 1), new CodeRange(new CodePosition(1, 0), new CodePosition(2, 1)), On(2, 2, 3)];
        FormatSelection(editor);
        editor.Document.Text.Should().Be("all");
        provider.Asked.Select(asked => asked.Range!.Value.Start.Line).Should().Equal(0, 1, 0, 2, 0);
    }

    /// <summary>Two answers that insert at one place would both be written there: a line would be indented twice.</summary>
    [Fact]
    public void AnswersThatWriteAtOnePlace_WriteThereOnce()
    {
        var editor = Editor("abc def", Ranges());
        editor.Selections = [On(0, 0, 3), On(0, 4, 7)];
        FormatSelection(editor);
        editor.Document.Text.Should().Be("    abc def");
    }

    // ---- where the carets and the view stay -----------------------------------------------------------------

    [Theory]
    [InlineData(2, 7)]
    [InlineData(2, 11)]
    [InlineData(3, 9)]
    [InlineData(4, 1)]
    public void TheCaretStaysOnItsText_WhenTheWholeIsAnsweredAgain(int line, int column)
    {
        var editor = Editor(Text, Whole(Formatted));
        editor.Selection = new CodeRange(new CodePosition(line, column));
        var ahead = Letters(editor.Document, editor.Caret);
        Format(editor);
        editor.Document.Text.Should().Be(Formatted);
        Letters(editor.Document, editor.Caret).Should().Be(ahead);
    }

    /// <summary>What is written before a position, the blanks left out: what a formatter does not change.</summary>
    private static string Letters(CodeDocument document, CodePosition position) =>
        string.Concat(document.TextIn(new CodeRange(CodePosition.Start, position)).Where(c => !char.IsWhiteSpace(c)));

    [Fact]
    public void TheCaretsLine_StaysAtTheHeightItStoodAt()
    {
        var lines = Enumerable.Range(0, 60).Select(i => $"call{i}();").ToList();
        var text = string.Join("\n", lines);
        // Twenty blank lines come before the caret's.
        var formatted = string.Join("\n", lines.SelectMany((line, i) => i is > 0 and <= 20 ? new[] { "", line } : [line]));
        var editor = Editor(text, Whole(formatted));
        editor.Grid = editor.Grid with { Cell = new Size(8, 20) };
        editor.View = new Rect(0, 600, 400, 300);
        editor.Selection = new CodeRange(new CodePosition(40, 3));
        var before = editor.CaretRect(editor.Caret).Y - editor.View.Y;
        Format(editor);
        editor.Caret.Should().Be(new CodePosition(60, 3));
        editor.VerticalScroll!.Offset.Should().Be(editor.CaretRect(editor.Caret).Y - before);
    }

    // ---- what is folded -------------------------------------------------------------------------------------

    private const string Nested = "class A\n{\n  void B()\n  {\n     go( 1 );\n\n\n     go(2);\n  }\n  void C()\n  {\n  end();\n  }\n}";

    private static List<string> Shown(CodeEditorController editor) =>
        [.. Enumerable.Range(0, editor.Document.LineCount).Where(line => !editor.Folding.IsHidden(line)).Select(editor.Document.Line)];

    /// <summary>The lines inside a fold are written again, one is taken out, and the fold stays, before the regions are
    /// asked again and after.</summary>
    [Theory]
    [InlineData("class A\n{\n    void B()\n    {\n        go(1);\n\n        go(2);\n    }\n    void C()\n    {\n        end();\n    }\n}",
        "class A|{|    void B()|    {|    }|    void C()|    {|        end();|    }|}")]
    [InlineData("class A {\n    void B() {\n        go(1);\n        go(2);\n    }\n    void C() {\n        end();\n    }\n}",
        "class A {|    void B() {|    }|    void C() {|        end();|    }|}")]
    public void WhatIsFoldedStaysFolded_WhateverIsWrittenInsideIt(string formatted, string shown)
    {
        foreach (var delay in new[] { TimeSpan.Zero, TimeSpan.FromHours(1) })
        {
            var editor = Editor(Nested, Whole(formatted));
            editor.Folding.Delay = delay;
            editor.Folding.Fold(4).Should().BeTrue();
            editor.Folding.IsHidden(4).Should().BeTrue();
            Format(editor);
            editor.Document.Text.Should().Be(formatted);
            Shown(editor).Should().Equal(shown.Split('|'));

            editor.Insert("x");
            Shown(editor)[1..].Should().Equal(shown.Split('|')[1..], "the carets stand outside the fold");
        }
    }

    /// <summary>Past the size written edit by edit, one edit goes over every line, and the folds stay all the same.</summary>
    [Fact]
    public void InALargeFormatting_TheFoldsStayToo_AndNoCaretIsHidden()
    {
        string Text(string indent) => string.Join("\n", Enumerable.Range(0, 1500).Select(i => $"void M{i}()\n{{\n{indent}go({i});\n}}"));
        var editor = Editor(Text("  "), Whole(Text("    ")));
        editor.Folding.Delay = TimeSpan.FromHours(1);
        editor.Folding.FoldAll();
        editor.Folding.Unfold(1);
        editor.Selection = new CodeRange(new CodePosition(2, 3));
        var clock = Stopwatch.StartNew();
        Format(editor);
        clock.ElapsedMilliseconds.Should().BeLessThan(3_000);
        editor.Document.Text.Should().Be(Text("    "));
        editor.Folding.Collapses.Should().HaveCount(1499);
        editor.Folding.IsHidden(2).Should().BeFalse();
        editor.Folding.IsHidden(6).Should().BeTrue();
    }

    [Fact]
    public void AnEditAfterAFormatting_ShowsTheLinesItReaches_AsBefore()
    {
        var editor = Editor(Nested, Whole(Nested.Replace("go( 1 )", "go(1)")));
        editor.Folding.Fold(4);
        Format(editor);
        editor.Folding.IsHidden(4).Should().BeTrue();
        editor.Undo();
        editor.Folding.IsHidden(4).Should().BeFalse("an undo is an edit like any other");
    }

    /// <summary>⌥ makes the key type another letter on a Mac, and a host reports the key beside it (#2629).</summary>
    [Fact]
    public void OnAMac_TheKeyTypedWithOption_FormatsToo()
    {
        var editor = Editor(Text, Whole(Formatted));
        editor.HandleKey("Ï", KeyModifiers.Shift | KeyModifiers.Alt, KeyboardConvention.Apple, null, "f").Should().BeTrue();
        editor.Document.Text.Should().Be(Formatted);
    }

    // ---- what is written ------------------------------------------------------------------------------------

    /// <summary>What was written, in the document's order, as the editor tells it.</summary>
    private static List<CodeTextEdit> Written(CodeEditorController editor)
    {
        var written = new List<CodeTextEdit>();
        editor.Changed += change =>
        {
            foreach (var edit in change.Edits) written.Insert(0, new CodeTextEdit(edit.Range, edit.InsertedText));
        };
        return written;
    }

    [Fact]
    public void OnlyWhatDiffersIsWritten()
    {
        var editor = Editor(Text, Whole(Formatted));
        var written = Written(editor);
        Format(editor);
        written.Should().Equal(
            new CodeTextEdit(On(2, 0, 0), "    "),
            new CodeTextEdit(On(2, 4, 5), ""),
            new CodeTextEdit(On(2, 10, 10), " "),
            new CodeTextEdit(On(2, 11, 11), " "),
            new CodeTextEdit(On(3, 2, 2), "  "));
    }

    /// <summary>A brace goes up to the line before it, an import goes to its place and a comma is added: the caret stays on
    /// its word through all of it.</summary>
    [Theory]
    [InlineData("void A()\n{\n  go();\n}", "void A() {\n    go();\n}", 2, 3)]
    [InlineData("using B;\nusing A;\n\nvar x = [\n  one,\n  two\n];", "using A;\nusing B;\n\nvar x = [\n    one,\n    two,\n];", 5, 4)]
    public void TheCaretStaysOnItsWord_WhateverElseIsWritten(string text, string formatted, int line, int column)
    {
        var editor = Editor(text, Whole(formatted));
        editor.Selection = new CodeRange(new CodePosition(line, column));
        var rest = editor.Document.Line(line)[column..];
        Format(editor);
        editor.Document.Text.Should().Be(formatted);
        editor.Document.Line(editor.Caret.Line)[editor.Caret.Column..].TrimEnd(',').Should().Be(rest);
    }

    /// <summary>Whatever the two texts are, what is written is exactly the answer: over seeded texts of lines indented,
    /// split, joined, dropped and added, for the whole of a document and for a stretch in the middle of one.</summary>
    [Fact]
    public void WhatIsWrittenIsTheAnswer_WhateverTheTextsAre()
    {
        for (var seed = 0; seed < 600; seed++)
        {
            var random = new Random(seed);
            string Some() => string.Join("\n", Enumerable.Range(0, random.Next(1, 9)).Select(_ =>
                new string(' ', random.Next(0, 4))
                + string.Concat(Enumerable.Range(0, random.Next(0, 4)).Select(_ => "ab {;\t"[random.Next(6)]))
                + new string(' ', random.Next(0, 2))));
            var text = Some();
            var answer = Some();
            var document = CodeDocument.FromText(text);
            CodePosition Anywhere()
            {
                var line = random.Next(document.LineCount);
                return new CodePosition(line, random.Next(document.Line(line).Length + 1));
            }
            var picked = seed % 2 == 0 ? new CodeRange(CodePosition.Start, document.End) : new CodeRange(Anywhere(), Anywhere());
            var range = new CodeRange(picked.Start, picked.End);
            var expected = document.TextIn(new CodeRange(CodePosition.Start, range.Start)) + answer
                + document.TextIn(new CodeRange(range.End, document.End));

            var editor = Editor(text, new Provider(_ => (IReadOnlyList<CodeTextEdit>?)[new CodeTextEdit(range, answer)]));
            editor.Formatting.Failed += error => throw new InvalidOperationException($"seed {seed}", error);
            Format(editor);
            editor.Document.Text.Should().Be(expected, $"seed {seed}");
        }
    }

    /// <summary>A file of 50,000 lines with one in five to indent again. An edit a line, each copying the list of lines, took
    /// nineteen seconds for a replacement (#1120).</summary>
    [Fact]
    public void AFileOfFiftyThousandLines_IsFormattedInOneBreath()
    {
        var text = string.Join("\n", Enumerable.Range(0, 50_000).Select(i => i % 5 == 0 ? $"  call{i}( {i} );" : $"    call{i}({i});"));
        var formatted = string.Join("\n", Enumerable.Range(0, 50_000).Select(i => $"    call{i}({i});"));
        var editor = Editor(text, Whole(formatted));
        editor.Selection = new CodeRange(new CodePosition(40_001, 6));
        var clock = Stopwatch.StartNew();
        Format(editor);
        clock.Stop();
        editor.Document.Text.Should().Be(formatted);
        editor.Caret.Should().Be(new CodePosition(40_001, 6));
        clock.ElapsedMilliseconds.Should().BeLessThan(3_000);
    }

    /// <summary>A caret on each line of a file that is indented whole, by the document's key and by the selection's, which
    /// asks about each line. Each caret carried through each of the edits took seven seconds for half as many
    /// (#1122).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFileWithACaretOnEachLine_IsFormattedInOneBreath(bool selections)
    {
        const int lines = 10_000;
        var editor = Editor(string.Join("\n", Enumerable.Repeat("a b", lines)), new Provider(request =>
        {
            var first = request.Range?.Start.Line ?? 0;
            var last = request.Range?.End.Line ?? request.Document.LineCount - 1;
            return [.. Enumerable.Range(first, last - first + 1).Select(line => new CodeTextEdit(On(line, 0, 0), "    "))];
        }));
        editor.Selections = [.. Enumerable.Range(0, lines).Select(line => new CodeRange(new CodePosition(line, 1)))];
        var clock = Stopwatch.StartNew();
        (selections ? FormatSelection(editor) : Format(editor)).Should().BeTrue();
        clock.Stop();
        editor.Document.Line(lines - 1).Should().Be("    a b");
        editor.Selections.Should().HaveCount(lines);
        editor.Selections.Select(caret => caret.Focus.Column).Distinct().Should().Equal(5);
        clock.ElapsedMilliseconds.Should().BeLessThan(3_000);
    }
}
