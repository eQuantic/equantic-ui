using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What accepting an entry writes away from the caret (<see cref="CodeCompletionItem.AdditionalEdits"/>, #2947): the import of a name,
/// above the line it is written on, driven as a person drives the list.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeCompletionAwayTests : IDisposable
{
    private const string Import = "using System.Text.RegularExpressions;\n";
    private const string File = "using System;\nusing System.Xml;\n\nclass P\n{\n    object A = new ;\n    object B = new ;\n}";

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeCompletionAwayTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private static CodeRange At(int line, int column) => new(new CodePosition(line, column));

    private static CodeCompletionItem Regex(params CodeTextEdit[] edits) =>
        new("Regex") { AdditionalEdits = edits.Length > 0 ? edits : [new CodeTextEdit(At(1, 0), Import)] };

    private static CodeEditorController Editor(string text, CodePosition caret, params CodeCompletionItem[] items) =>
        Editor(text, caret, new ListCompletionProvider(items));

    private static CodeEditorController Editor(string text, CodePosition caret, ICodeCompletionProvider provider)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(provider);
        editor.Selection = new CodeRange(caret);
        return editor;
    }

    private static void Type(CodeEditorController editor, string text)
    {
        foreach (var c in text) editor.HandleText(c.ToString());
    }

    private static bool Press(CodeEditorController editor, string key) => editor.HandleKey(key, KeyModifiers.None, KeyboardConvention.Standard, null);

    [Fact]
    public void AnImport_IsWrittenAboveTheName_AsOneStep()
    {
        var editor = Editor(File, new CodePosition(5, 19), Regex());
        var heard = new List<CodeChange>();
        Type(editor, "Reg");
        editor.Changed += heard.Add;

        Press(editor, "Enter").Should().BeTrue();

        editor.Document.Text.Should().Be(File.Replace("using System.Xml", Import + "using System.Xml", StringComparison.Ordinal).Replace("A = new ", "A = new Regex", StringComparison.Ordinal));
        editor.Caret.Should().Be(new CodePosition(6, 24));
        editor.Completion.IsOpen.Should().BeFalse();
        heard.Should().ContainSingle("an app hears of one change").Which.Edits.Should().HaveCount(2);

        editor.Undo();
        editor.Document.Text.Should().Be(File.Replace("A = new ", "A = new Reg", StringComparison.Ordinal));
        editor.Caret.Should().Be(new CodePosition(5, 22));
        editor.Redo();
        editor.Document.Line(1).Should().Be("using System.Text.RegularExpressions;");
        editor.Caret.Should().Be(new CodePosition(6, 24));
    }

    [Fact]
    public void WithTwoCarets_TheNameGoesInAtEach_AndTheImportOnce()
    {
        var editor = Editor(File, new CodePosition(5, 19), Regex());
        editor.Selections = [At(5, 19), At(6, 19)];
        Type(editor, "Reg");

        Press(editor, "Enter");

        editor.Document.Text.Should().Be("using System;\n" + Import + "using System.Xml;\n\nclass P\n{\n    object A = new Regex;\n    object B = new Regex;\n}");
        editor.Selections.Should().BeEquivalentTo([At(6, 24), At(7, 24)]);
        editor.Undo();
        editor.Document.Text.Should().NotContain("RegularExpressions").And.Contain("A = new Reg;").And.Contain("B = new Reg;");
    }

    [Fact]
    public void ASnippet_StartsAtItsFirstStop_BelowWhatIsWrittenAboveIt()
    {
        var editor = Editor(File, new CodePosition(5, 19), Regex() with { Snippet = CodeSnippet.Parse("Regex(\"$1\", $2)$0") });
        Type(editor, "Reg");

        Press(editor, "Enter");
        Type(editor, "a+");
        Press(editor, "Tab");
        Type(editor, "b");

        editor.Document.Line(6).Should().Be("    object A = new Regex(\"a+\", b);");
        editor.Document.Line(1).Should().Be("using System.Text.RegularExpressions;");
        editor.Snippet.IsActive.Should().BeTrue();
    }

    /// <summary>A snippet at two carets starts one session over both, wherever the lines above went.</summary>
    [Fact]
    public void ASnippetAtTwoCarets_IsTypedInBoth()
    {
        var editor = Editor(File, new CodePosition(5, 19), Regex() with { Snippet = CodeSnippet.Parse("Regex(\"$1\")$0") });
        editor.Selections = [At(5, 19), At(6, 19)];
        Type(editor, "Reg");

        Press(editor, "Enter");
        Type(editor, "x");

        editor.Document.Line(6).Should().Be("    object A = new Regex(\"x\");");
        editor.Document.Line(7).Should().Be("    object B = new Regex(\"x\");");
    }

    /// <summary>The place was said of the document the list was asked for, when its first line held one letter.</summary>
    [Fact]
    public void WhatIsTypedMeanwhile_MovesTheImport_AndIsNotTakenByIt()
    {
        var editor = Editor("", new CodePosition(0, 0), Regex(new CodeTextEdit(At(0, 0), Import)));
        Type(editor, "Rege");

        Press(editor, "Enter");

        editor.Document.Text.Should().Be(Import + "Regex");
        editor.Caret.Should().Be(new CodePosition(1, 5));

        var after = Editor("a ", new CodePosition(0, 2), Regex(new CodeTextEdit(At(0, 3), ";")));
        Type(after, "Reg");
        Press(after, "Enter");
        after.Document.Text.Should().Be("a Regex;", "an edit right after the letter asked about goes after the word");
    }

    /// <summary>In a file with nothing in it the import and the name go in at one place, and the import is the one above.</summary>
    [Theory]
    [InlineData("", "")]
    [InlineData("", "Reg")]
    [InlineData("\nclass P;", "")]
    public void AtTheTopOfAFile_TheImportGoesBeforeTheName(string file, string typed)
    {
        var editor = Editor(file, new CodePosition(0, 0), Regex(new CodeTextEdit(At(0, 0), Import)));
        Type(editor, typed);
        if (typed.Length == 0) editor.Completion.Invoke();

        Press(editor, "Enter").Should().BeTrue();

        editor.Document.Text.Should().Be(Import + "Regex" + file);
        editor.Caret.Should().Be(new CodePosition(1, 5));
    }

    /// <summary>⌃Space before the first letter asks where the import goes, and every letter typed since goes in right there.</summary>
    [Theory]
    [InlineData("", 0)]
    [InlineData("\nclass P;", 0)]
    [InlineData("using System;\n", 1)]
    [InlineData("using System;\n\nclass P;", 1)]
    public void AListOpenedBeforeTheName_WritesTheImportAboveIt(string file, int line)
    {
        var editor = Editor(file, new CodePosition(line, 0), Regex(new CodeTextEdit(At(line, 0), Import)));
        editor.Completion.Invoke();
        Type(editor, "Rem");
        Press(editor, "Backspace");
        Type(editor, "g");

        Press(editor, "Enter").Should().BeTrue();

        editor.Document.Text.Should().Be(line == 0 ? Import + "Regex" + file : file.Insert(file.IndexOf('\n') + 1, Import + "Regex"));
        editor.Caret.Should().Be(new CodePosition(line + 1, 5));
        editor.Undo();
        editor.Document.Line(line).Should().Be("Reg");
    }

    /// <summary>The place is another caret's, which writes there what the primary writes.</summary>
    [Fact]
    public void AListOpenedBeforeTheName_WritesTheImportAboveAnotherCaretsToo()
    {
        var editor = Editor("using System;\n\nvar a = ;", new CodePosition(2, 8), Regex(new CodeTextEdit(At(1, 0), Import)));
        editor.Selections = [At(2, 8), At(1, 0)];
        editor.Completion.Invoke();
        Type(editor, "Reg");

        Press(editor, "Enter");

        editor.Document.Text.Should().Be("using System;\n" + Import + "Regex\nvar a = Regex;");
        editor.Selections.Should().Equal(At(3, 13), At(2, 5));
    }

    /// <summary>Of two carets so near that the entry at one takes the text of the other, each goes where it goes with no import,
    /// a line below.</summary>
    [Theory]
    [InlineData("var x = Reg,R;", 11, 13, false)]
    [InlineData("var x = Reg,R;", 11, 13, true)]
    [InlineData("var x = Reg;", 11, 9, false)]
    [InlineData("var x = Reg;", 11, 9, true)]
    public void TwoCaretsWithinOneEntry_StandWhereTheyDoWithNoImport(string line, int primary, int other, bool isSnippet)
    {
        CodeEditorController Accepted(CodeCompletionItem item)
        {
            var editor = Editor($"using System;\nusing System.Xml;\n{line}\nsecond line\nthird line", new CodePosition(2, primary),
                isSnippet ? item with { Snippet = CodeSnippet.Parse("Regex($1)$0") } : item);
            editor.Selections = [At(2, primary), At(2, other)];
            editor.Completion.Invoke();
            Press(editor, "Enter").Should().BeTrue();
            return editor;
        }

        var bare = Accepted(new CodeCompletionItem("Regex"));
        var imported = Accepted(Regex());

        imported.Document.Text.Should().Be(bare.Document.Text.Replace("using System.Xml", Import + "using System.Xml", StringComparison.Ordinal));
        imported.Selections.Should().Equal(bare.Selections.Select(selection => new CodeRange(
            selection.Anchor with { Line = selection.Anchor.Line + 1 }, selection.Focus with { Line = selection.Focus.Line + 1 })));
        imported.Snippet.IsActive.Should().Be(bare.Snippet.IsActive);
    }

    /// <summary>What goes in where the word ends goes after it, and the word is still what the entry replaces.</summary>
    [Fact]
    public void AnEditWhereTheWordEnds_GoesAfterTheEntry()
    {
        var editor = Editor("a ;\nb ;", new CodePosition(0, 2), Regex(new CodeTextEdit(At(0, 3), "()")));
        editor.Selections = [At(0, 2), At(1, 2)];
        Type(editor, "Re");

        Press(editor, "Enter").Should().BeTrue();

        editor.Document.Text.Should().Be("a Regex();\nb Regex;");
        editor.Selections.Should().Equal(At(0, 7), At(1, 7));
    }

    [Fact]
    public void ANameTypedWhole_IsAcceptedForItsImport()
    {
        var editor = Editor(File, new CodePosition(5, 19), Regex());
        Type(editor, "Regex");
        editor.Completion.AcceptChangesText.Should().BeTrue();

        Press(editor, "Enter");

        editor.Document.LineCount.Should().Be(9, "Enter took the entry, and broke no line");
        editor.Document.Line(6).Should().Be("    object A = new Regex;");
        editor.Caret.Should().Be(new CodePosition(6, 24));
    }

    [Fact]
    public void AnImportSaidLate_IsWaitedFor()
    {
        var provider = new Late();
        var editor = Editor(File, new CodePosition(5, 19), provider);
        Type(editor, "Reg");

        Press(editor, "Enter");
        editor.Document.Text.Should().NotContain("Regex", "a name with no import is not what was accepted");
        provider.Resolve.SetResult(Regex() with { WrittenOnceResolved = true });

        editor.Document.Line(1).Should().Be("using System.Text.RegularExpressions;");
        editor.Document.Line(6).Should().Be("    object A = new Regex;");
    }

    public static TheoryData<CodeTextEdit[]> NotWritable => new()
    {
        new[] { new CodeTextEdit(new CodeRange(new CodePosition(5, 17), new CodePosition(5, 20)), "x") }, // over the word
        new[] { new CodeTextEdit(At(40, 0), Import) },
        new[] { new CodeTextEdit(new CodeRange(new CodePosition(0, 0), new CodePosition(1, 3)), "x"), new CodeTextEdit(new CodeRange(new CodePosition(1, 0), new CodePosition(1, 5)), "y") },
    };

    [Theory]
    [MemberData(nameof(NotWritable))]
    public void EditsThatCannotBeWritten_AreTheProvidersFailure_AndNothingIsWritten(CodeTextEdit[] edits)
    {
        var editor = Editor(File, new CodePosition(5, 19), Regex(edits));
        var failures = new List<Exception>();
        editor.Completion.Failed += failures.Add;
        Type(editor, "Reg");

        Press(editor, "Enter").Should().BeTrue("the key was for the list");

        failures.Should().ContainSingle();
        editor.Document.Text.Should().Be(File.Replace("A = new ", "A = new Reg", StringComparison.Ordinal));
        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void ADocumentOfOneLine_TakesTheImportOnIt()
    {
        var editor = Editor("", new CodePosition(0, 0), Regex(new CodeTextEdit(At(0, 0), Import + "\n")));
        editor.SingleLine = true;
        Type(editor, "Reg");

        Press(editor, "Enter");

        editor.Document.Text.Should().Be("using System.Text.RegularExpressions;Regex");
        editor.Undo();
        editor.Document.Text.Should().Be("Reg");
    }

    /// <summary>The text is refused, and an import with no name is not what was accepted.</summary>
    [Fact]
    public void ADocumentOfOneLine_RefusesAnEntryOfTwo_AndItsImport()
    {
        var editor = Editor("", new CodePosition(0, 0), Regex(new CodeTextEdit(At(0, 0), Import)) with { InsertText = "Regex\n()" });
        editor.SingleLine = true;
        Type(editor, "Reg");

        Press(editor, "Enter");

        editor.Document.Text.Should().Be("Reg");
    }

    /// <summary>What is written above the caret pushes nothing down under the person's eyes.</summary>
    [Fact]
    public void TheCaretsLine_StaysAtItsHeightInTheView()
    {
        var lines = string.Concat(Enumerable.Repeat("    // a line\n", 60));
        var editor = Editor("using System;\nusing System.Xml;\n" + lines + "new ", new CodePosition(62, 4), Regex());
        editor.View = new Rect(0, 600, 400, 700);
        Type(editor, "Reg");
        var before = editor.CaretRect(editor.Caret).Y - editor.View.Y;

        Press(editor, "Enter");

        editor.Caret.Line.Should().Be(63);
        editor.VerticalScroll!.Offset.Should().Be(editor.CaretRect(editor.Caret).Y - before);
    }

    /// <summary>A snippet that goes on for lines moves the view by the lines above it alone.</summary>
    [Fact]
    public void ASnippetOfSeveralLines_MovesTheViewByWhatIsAboveIt()
    {
        var lines = string.Concat(Enumerable.Repeat("    // a line\n", 60));
        var editor = Editor("using System;\nusing System.Xml;\n" + lines + "new ", new CodePosition(62, 4), Regex() with { Snippet = CodeSnippet.Parse("Regex(\n$0\n)") });
        editor.View = new Rect(0, 600, 400, 700);
        Type(editor, "Reg");
        var line = editor.CaretRect(new CodePosition(1, 0)).Y - editor.CaretRect(new CodePosition(0, 0)).Y;

        Press(editor, "Enter");

        editor.VerticalScroll!.Offset.Should().Be(600 + line);
    }

    [Fact]
    public void ImportsFoldedAway_StayFolded()
    {
        const string text = "using System;\nusing System.Net;\nusing System.Xml;\n\nclass P\n{\n    object A = new ;\n}";
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Folding.Delay = TimeSpan.FromHours(1);
        editor.Folding.Providers.Add(new Folds(new CodeFold(0, 2), new CodeFold(5, 7)));
        editor.Folding.Check();
        editor.Folding.Fold(0).Should().BeTrue();
        editor.Folding.IsHidden(1).Should().BeTrue();
        editor.Completion.Providers.Add(new ListCompletionProvider([Regex(new CodeTextEdit(At(2, 0), Import))]));
        editor.Selection = new CodeRange(new CodePosition(6, 19));
        Type(editor, "Reg");

        Press(editor, "Enter");

        editor.Folding.IsFolded(0).Should().BeTrue();
        Enumerable.Range(0, editor.Document.LineCount).Where(editor.Folding.IsHidden).Should().Equal([1, 2, 3], "the line written among them is hidden with them");
        editor.Folding.Regions.Should().Contain(new CodeFold(6, 8), "and the ones below went down with their text");

        editor.Selection = new CodeRange(new CodePosition(7, 24));
        editor.Apply(At(2, 0), "// typed there\n");
        editor.Folding.IsFolded(0).Should().BeFalse("an edit of a person's shows where it goes");
    }

    [Fact]
    public void OneNameInTwoNamespaces_IsListedTwice_AndTheWordsNotAgain()
    {
        var editor = new CodeEditorController("", CodeLanguages.CSharp);
        editor.Completion.Providers.Add(new ListCompletionProvider([new CodeCompletionItem("Timer") { Detail = "System.Threading" }, new CodeCompletionItem("Timer") { Detail = "System.Timers" }]));
        editor.Completion.Providers.Add(new ListCompletionProvider([new CodeCompletionItem("Timer"), new CodeCompletionItem("Time")]));

        Type(editor, "Tim");

        editor.Completion.Items.Select(match => (match.Item.Label, match.Item.Detail)).Should().Equal(
            ("Time", null), ("Timer", "System.Threading"), ("Timer", "System.Timers"));
    }

    /// <summary>The answer for the word as it was is on screen when the next one lands: the entry somebody moved to is the one with its
    /// own words beside it, and an entry of that name with others is not it.</summary>
    [Theory]
    [InlineData(true, "System.Timers", "using System.Timers;\n")]
    [InlineData(false, "System.Threading", "using System.Threading;\n")]
    public void OfTwoEntriesOfOneName_TheOneSelectedStaysSo_WhenTheNextAnswerLands(bool moves, string selected, string import)
    {
        var provider = new Timers();
        var editor = Editor("", new CodePosition(0, 0), provider);
        Type(editor, "T");
        provider.Answer();
        Type(editor, "i");
        if (moves) editor.Completion.Move(1);

        provider.Answer();

        var completion = editor.Completion;
        completion.Items.Should().HaveCount(2);
        completion.Items[completion.Selected].Item.Detail.Should().Be(selected);
        completion.Accept().Should().BeTrue();
        editor.Document.Text.Should().Be(import + "Timer");
    }

    [Fact]
    public void AnEntryNoLongerOffered_IsNotTheOtherOfItsName()
    {
        var provider = new Timers();
        var editor = Editor("", new CodePosition(0, 0), provider);
        Type(editor, "T");
        provider.Answer();
        Type(editor, "i");
        editor.Completion.Move(1);

        provider.Answer(new CodeCompletionItem("Tide"), Timers.Of("System.Threading"));

        editor.Completion.Items[editor.Completion.Selected].Item.Label.Should().Be("Tide", "the list opens on its first again");
    }

    /// <summary>Answers when it is told to, and asks to be asked again at each letter, as a server that sends the best of a long
    /// list does.</summary>
    private sealed class Timers : ICodeCompletionProvider
    {
        private TaskCompletionSource<CodeCompletionList> _asked = new();

        public static CodeCompletionItem Of(string space) =>
            new("Timer") { Detail = space, AdditionalEdits = [new CodeTextEdit(At(0, 0), $"using {space};\n")] };

        public void Answer(params CodeCompletionItem[] items) =>
            _asked.SetResult(new CodeCompletionList(items.Length > 0 ? items : [Of("System.Threading"), Of("System.Timers")], IsIncomplete: true));

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context, CancellationToken cancellation) =>
            (_asked = new TaskCompletionSource<CodeCompletionList>()).Task;
    }

    private sealed class Folds(params CodeFold[] folds) : ICodeFoldProvider
    {
        public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) => Task.FromResult<IReadOnlyList<CodeFold>>(folds);
    }

    private sealed class Late : ICodeCompletionProvider
    {
        public TaskCompletionSource<CodeCompletionItem> Resolve { get; } = new();

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context, CancellationToken cancellation) =>
            Task.FromResult(new CodeCompletionList([new CodeCompletionItem("Regex") { WrittenOnceResolved = true }]));

        public Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation) => Resolve.Task;
    }
}
