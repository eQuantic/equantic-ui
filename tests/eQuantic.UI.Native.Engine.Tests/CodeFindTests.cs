using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The find and replace of the code editor's engine, with no screen (#1120): what a search matches, the walk through
/// the matches, what a replacement writes and where it leaves the caret, and the commands that drive it. The bar's
/// own tests press its keys.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeFindTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    // What folds is asked for behind the dispatcher, and another test's host may have left its own.
    public CodeFindTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>An editor whose host draws the find bar, as the ready-made one does.</summary>
    private static CodeEditorController Editor(string text)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Find.HasBar = true;
        return editor;
    }

    private static string Show(CodeRange range) =>
        $"{range.Start.Line}:{range.Start.Column}-{range.End.Line}:{range.End.Column}";

    private static string Found(string text, CodeSearch search) => string.Join(" ", Editor(text).FindAll(search).Select(Show));

    private static CodeRange On(int line, int from, int to) => new(new CodePosition(line, from), new CodePosition(line, to));

    // ---- what a search matches ----------------------------------------------------------------------------

    [Theory]
    [InlineData("item", false)]
    [InlineData(@"it\w*m", true)]
    public void AWholeWordCutsNoWordAtEitherEdge(string text, bool regex) =>
        Found("item items item2 (item)", new CodeSearch(text, WholeWord: true, IsRegex: regex))
            .Should().Be("0:0-0:4 0:18-0:22");

    /// <summary>A match that cuts a word takes nothing from one that does not: the one over it, the longer one the
    /// same pattern has, and the one after it on the next line.</summary>
    [Theory]
    [InlineData("xbar bar bar", "bar bar", false, "0:5-0:12")]
    [InlineData("xbar bar bar", "bar (bar)", true, "0:5-0:12")]
    [InlineData("xa\na\na", "a\na", false, "1:0-2:1")]
    [InlineData("item", "it|item", true, "0:0-0:4")]
    [InlineData("a.b a.bc", "a.b?", true, "0:0-0:3 0:4-0:6")]
    [InlineData("items item", "(?x) item # the name", true, "0:6-0:10")]
    [InlineData("_a a", "^|a", true, "0:0-0:0 0:3-0:4")]
    public void AMatchThatCutsAWord_HidesNoneThatDoesNot(string text, string looked, bool regex, string expected) =>
        Found(text, new CodeSearch(looked, WholeWord: true, IsRegex: regex)).Should().Be(expected);

    /// <summary>What is wrong with a pattern is said of the pattern as it was typed, whole word or not.</summary>
    [Theory]
    [InlineData("(a")]
    [InlineData("a)(b")]
    public void AWholeWordsPattern_IsWrongWhereItWasTyped(string pattern) =>
        new CodeSearch(pattern, WholeWord: true, IsRegex: true).Error
            .Should().NotBeNull().And.Be(new CodeSearch(pattern, IsRegex: true).Error);

    [Fact]
    public void TheCaseIsIgnoredUnlessItIsAskedFor()
    {
        Found("Total total", new CodeSearch("total")).Should().Be("0:0-0:5 0:6-0:11");
        Found("Total total", new CodeSearch("total", MatchCase: true)).Should().Be("0:6-0:11");
        Found("Total total", new CodeSearch("t[o]tal", MatchCase: true, IsRegex: true)).Should().Be("0:6-0:11");
    }

    [Theory]
    [InlineData("a b\nbb c\nc", @"^\w+", "0:0-0:1 1:0-1:2 2:0-2:1")]
    [InlineData("a b\nbb c\nc", @"\w+$", "0:2-0:3 1:3-1:4 2:0-2:1")]
    [InlineData("void f {\n  \n}\nx", @"\{\n\s*\}", "0:7-2:1")]
    [InlineData("a\n\nb", "^$", "1:0-1:0")]
    [InlineData("a\nb", "a\\\nb", "0:0-1:1")]
    [InlineData("a.b axb", @"a\.b", "0:0-0:3")]
    public void APatternReadsTheLinesAsLines(string text, string pattern, string expected) =>
        Found(text, new CodeSearch(pattern, IsRegex: true)).Should().Be(expected);

    [Fact]
    public void PlainTextIsNoPattern_AndMayRunOverALinesEnd()
    {
        Found("a.b axb", new CodeSearch("a.b")).Should().Be("0:0-0:3");
        Found("ab\nba\nab", new CodeSearch("b\nb")).Should().Be("0:1-1:1");
        Found("anything", new CodeSearch("")).Should().BeEmpty();
    }

    [Fact]
    public void APatternThatDoesNotParse_SaysWhyAndMatchesNothing()
    {
        var editor = Editor("(a)");
        editor.Find.Search = new CodeSearch("(a", IsRegex: true);

        editor.Find.Error.Should().Contain("Not enough )'s");
        editor.Find.Matches.Should().BeEmpty();
        editor.Find.Next().Should().BeFalse();
        new CodeSearch("(a").Error.Should().BeNull("the same text is no pattern, and is looked for as it is");

        editor.Find.Search = new CodeSearch("(a)", IsRegex: true);
        editor.Find.Error.Should().BeNull();
        editor.Find.Matches.Should().ContainSingle();
    }

    /// <summary>A pattern that backtracks without end stops at its limit and says so, with nothing marked: the first
    /// matches of a run cut short are not the matches.</summary>
    [Fact]
    public void APatternPastItsLimit_SaysSoAndMatchesNothing()
    {
        var editor = Editor("aab\n" + new string('a', 40));
        editor.Find.Search = new CodeSearch("(a+)+b", IsRegex: true);

        editor.Find.Matches.Should().BeEmpty();
        editor.Find.Error.Should().NotBeNullOrEmpty();
        editor.Find.Replacement = "x";
        editor.Find.ReplaceAll().Should().BeFalse();
        editor.Find.Replace().Should().BeFalse();
    }

    // ---- the walk -----------------------------------------------------------------------------------------

    [Fact]
    public void AStepLeavesAMatchOfNoWidth()
    {
        var editor = Editor("one\ntwo\nthree");
        editor.Find.Search = new CodeSearch("^", IsRegex: true);

        editor.Find.Next();
        Show(editor.Selection).Should().Be("1:0-1:0");
        editor.Find.Next();
        Show(editor.Selection).Should().Be("2:0-2:0");
        editor.Find.Next();
        Show(editor.Selection).Should().Be("0:0-0:0", "past the last it goes on from the first");
        editor.Find.Previous();
        Show(editor.Selection).Should().Be("2:0-2:0", "and back from the first to the last");
        editor.Find.Previous();
        Show(editor.Selection).Should().Be("1:0-1:0");
    }

    [Fact]
    public void TheMatchTheSelectionIsOnIsTheCurrentOne()
    {
        var editor = Editor("one two one");
        editor.Find.Search = new CodeSearch("one");

        editor.Find.Current.Should().Be(-1, "the caret is beside the first, which nobody chose");
        editor.Find.Next();
        editor.Find.Current.Should().Be(0);
        editor.Find.Next();
        editor.Find.Current.Should().Be(1);
        editor.Selection = On(0, 8, 10);
        editor.Find.Current.Should().Be(-1, "part of a match is not the match");
    }

    [Fact]
    public void AStepUnfoldsWhatHidesTheMatch()
    {
        var editor = Editor("void F()\n{\n    needle();\n}\nend");
        editor.Folding.Delay = TimeSpan.Zero;
        editor.Folding.Check();
        editor.Folding.Fold(1).Should().BeTrue();
        editor.Folding.Collapses.Should().NotBeEmpty();
        editor.Selection = new CodeRange(editor.Document.End);

        editor.Find.Search = new CodeSearch("needle");
        editor.Find.Next().Should().BeTrue();

        Show(editor.Selection).Should().Be("2:4-2:10");
        editor.Folding.Collapses.Should().BeEmpty("a match nobody can see was not found");
    }

    // ---- opening ------------------------------------------------------------------------------------------

    [Fact]
    public void OpeningLooksForTheSelection_EscapedInAPattern()
    {
        var editor = Editor("x a.b #1 y");
        editor.Selection = On(0, 2, 8);
        editor.Find.Search = new CodeSearch("", IsRegex: true);

        editor.Find.Open();

        editor.Find.Search.Should().Be(new CodeSearch(@"a\.b #1", IsRegex: true));
        editor.Find.Current.Should().Be(0, "its one match is the selection");
    }

    [Fact]
    public void OpeningWithNoSelection_OrOneOverLines_KeepsWhatWasLookedFor()
    {
        var editor = Editor("one\ntwo");
        editor.Find.Search = new CodeSearch("two");
        editor.Find.Open();
        editor.Find.Search.Text.Should().Be("two");

        editor.Selection = new CodeRange(new CodePosition(0, 0), new CodePosition(1, 1));
        editor.Find.Open();
        editor.Find.Search.Text.Should().Be("two");
    }

    [Fact]
    public void TheReplaceFieldStaysWhileTheBarIsOpen_AndGoesWithIt()
    {
        var editor = Editor("one");
        editor.Execute(CodeCommand.FindReplace).Should().BeTrue();
        editor.Find.IsReplacing.Should().BeTrue();
        editor.Execute(CodeCommand.Find).Should().BeTrue();
        editor.Find.IsReplacing.Should().BeTrue("⌘F with the bar open goes back to its field");

        editor.Find.Close().Should().BeTrue();
        editor.Find.IsReplacing.Should().BeFalse();
        editor.Find.Close().Should().BeFalse("it was closed");
        editor.Execute(CodeCommand.Find);
        editor.Find.IsReplacing.Should().BeFalse();
    }

    /// <summary>What was over the code goes as its keyboard leaves for the bar, a composition in flight with it, as it
    /// goes for the go-to field.</summary>
    [Fact]
    public void OpeningClosesWhatWasOverTheCode()
    {
        var editor = Editor("one ");
        editor.Selection = new CodeRange(editor.Document.End);
        editor.SetComposition("か");
        editor.Composition.Should().NotBeNull();

        editor.Find.Open();

        editor.Composition.Should().BeNull();
        editor.Document.Text.Should().Be("one ");
    }

    // ---- replacing ----------------------------------------------------------------------------------------

    [Fact]
    public void ReplacingOneSelectsItFirst_ThenWritesAndGoesOn()
    {
        var editor = Editor("a.Name b.Name");
        editor.Find.Search = new CodeSearch(@"(\w+)\.Name", IsRegex: true);
        editor.Find.Replacement = "Name($1)";

        editor.Find.Replace().Should().BeTrue();
        editor.Document.Text.Should().Be("a.Name b.Name", "what changes is seen first");
        Show(editor.Selection).Should().Be("0:0-0:6");

        editor.Find.Replace().Should().BeTrue();
        editor.Document.Text.Should().Be("Name(a) b.Name");
        Show(editor.Selection).Should().Be("0:8-0:14");
    }

    [Fact]
    public void AReplacementThatHoldsTheTextIsNotReplacedBeforeTheWalkWraps()
    {
        var editor = Editor("a a");
        editor.Find.Search = new CodeSearch("a");
        editor.Find.Replacement = "aa";

        editor.Find.Replace();
        editor.Find.Replace();
        editor.Find.Replace();

        editor.Document.Text.Should().Be("aa aa");
        Show(editor.Selection).Should().Be("0:0-0:1", "each a that was there was replaced once, and the walk wrapped");
    }

    [Theory]
    [InlineData(@"(?<first>\w+) (\w+)", "${first}-$1-$&-$$", true, "one-two-one two-$")]
    [InlineData(@"\s", @"\n\t\\", true, "one\n\t\\two")]
    [InlineData(" ", @"$0\n", false, @"one$0\ntwo")]
    public void AReplacementReadsSubstitutionsInAPatternAlone(string text, string replacement, bool regex, string expected)
    {
        var editor = Editor("one two");
        editor.Find.Search = new CodeSearch(text, IsRegex: regex);
        editor.Find.Replacement = replacement;

        editor.Find.ReplaceAll().Should().BeTrue();

        editor.Document.Text.Should().Be(expected);
    }

    [Fact]
    public void ReplacingAllIsOneStepBack_WithTheCaretWhereItsTextWent()
    {
        var editor = Editor(string.Join("\n", Enumerable.Repeat("let total = total;", 6)));
        var before = editor.Document.Text;
        editor.Selection = new CodeRange(new CodePosition(3, 14));
        editor.Find.Search = new CodeSearch("total");
        editor.Find.Replacement = "sum";
        var heard = 0;
        editor.Changed += _ => heard++;

        editor.Find.ReplaceAll().Should().BeTrue();

        editor.Document.Text.Should().Be(before.Replace("total", "sum", StringComparison.Ordinal));
        heard.Should().Be(1);
        Show(editor.Selection).Should().Be("3:13-3:13", "inside a match, the caret stays one, after what was written");

        editor.Undo().Should().BeTrue();
        editor.Document.Text.Should().Be(before);
        Show(editor.Selection).Should().Be("3:14-3:14");
    }

    [Fact]
    public void AReplacementThatWritesNothing_LeavesEveryCaretWhereItIs()
    {
        var editor = Editor("one\ntwo\nthree");
        editor.Find.Open();
        editor.Find.Search = new CodeSearch("^", IsRegex: true);
        editor.Execute(CodeCommand.SelectAllMatches).Should().BeTrue();

        editor.Find.ReplaceAll().Should().BeFalse("nothing is written at the start of a line");

        editor.Selections.Select(Show).Should().BeEquivalentTo("0:0-0:0", "1:0-1:0", "2:0-2:0");
        editor.History.CanUndo.Should().BeFalse();
    }

    /// <summary>Up to a thousand matches are an edit each and more are one edit over their stretch: the text and the
    /// caret are the same either way.</summary>
    [Theory]
    [InlineData(1000, 1000)]
    [InlineData(1001, 1)]
    public void HoweverManyMatches_TheTextIsTheSame(int lines, int edits)
    {
        var editor = Editor("head\n" + string.Join("\n", Enumerable.Repeat("    Compute(total); Compute(1)", lines / 2))
            + (lines % 2 == 1 ? "\nCompute()" : "") + "\ntail");
        var before = editor.Document.Text;
        editor.Selection = new CodeRange(new CodePosition(2, 21));
        editor.Find.Search = new CodeSearch(@"Comp(\w+)\(", IsRegex: true);
        editor.Find.Replacement = @"Calc$1\n(";
        var made = new List<int>();
        editor.Changed += change => made.Add(change.Edits.Count);

        editor.Find.Matches.Should().HaveCount(lines);
        editor.Find.ReplaceAll().Should().BeTrue();

        editor.Document.Text.Should().Be(before.Replace("Compute(", "Calcute\n(", StringComparison.Ordinal));
        made.Should().Equal(edits);
        // Two matches a line over it and one before the caret on its own: three breaks above.
        Show(editor.Selection).Should().Be("6:1-6:1");

        editor.Undo().Should().BeTrue();
        editor.Document.Text.Should().Be(before);
        Show(editor.Selection).Should().Be("2:21-2:21");
    }

    /// <summary>
    /// Past a thousand matches a replacement of them all is one edit over the whole stretch, and each fold read all of its
    /// text again to know where it had gone: five thousand folds took thirteen seconds. Reading the text makes every line
    /// of it, so what the replacement allocates, over what one reading does, says how many times it was read.
    /// </summary>
    [Fact]
    public void ReplacingAllInAFileOfManyFolds_ReadsTheTextAFewTimes_AndNotOnceAFold()
    {
        static long Allocated(Action work)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            work();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        const int lines = 4_000;
        var editor = Editor(string.Join("\n", Enumerable.Range(0, lines).Select(i => i % 2 == 0 ? $"call{i}(total)" : $"    then{i}(total)")));
        editor.Folding.Regions.Should().HaveCount(lines / 2);
        editor.Find.Search = new CodeSearch("total");
        editor.Find.Replacement = "sum";

        var replaced = Allocated(() => editor.Find.ReplaceAll().Should().BeTrue());

        var text = editor.Document.Text;
        text.Should().NotContain("total");
        var one = Allocated(() => _ = CodeDocument.FromText(text).Lines.Count);
        one.Should().BeGreaterThan(text.Length, "a reading makes every line of the text, or nothing here is counted");
        (replaced / one).Should().BeLessThan(100, "the text is read for the edit, and not again for each of 2,000 folds");
    }

    [Fact]
    public void AReadOnlyEditorFindsAndReplacesNothing()
    {
        var editor = Editor("one one");
        editor.ReadOnly = true;
        editor.Find.Search = new CodeSearch("one");
        editor.Find.Replacement = "two";

        editor.CanExecute(CodeCommand.FindReplace).Should().BeFalse();
        editor.Execute(CodeCommand.FindReplace).Should().BeFalse();
        editor.Find.Open(replacing: true);
        editor.Find.IsReplacing.Should().BeFalse();
        editor.Find.Replace().Should().BeFalse();
        editor.Find.ReplaceAll().Should().BeFalse();
        editor.Find.Next().Should().BeTrue();
        editor.Document.Text.Should().Be("one one");
    }

    // ---- the commands -------------------------------------------------------------------------------------

    [Fact]
    public void EveryMatchSelected_IsACaretEach()
    {
        var editor = Editor("one two one two one");
        editor.Find.Open();
        editor.Find.Search = new CodeSearch("one");
        editor.Find.Next();
        editor.Find.Next();

        editor.Execute(CodeCommand.SelectAllMatches).Should().BeTrue();

        editor.Selections.Select(Show).Should().BeEquivalentTo("0:0-0:3", "0:8-0:11", "0:16-0:19");
        Show(editor.Selection).Should().Be("0:8-0:11", "the match it was on stays the primary");
        editor.HandleText("1");
        editor.Document.Text.Should().Be("1 two 1 two 1");
    }

    /// <summary>A command answers what <see cref="CodeEditorController.CanExecute"/> said it would, with the bar closed,
    /// open and replacing, with something looked for and with nothing.</summary>
    [Fact]
    public void EveryCommandAnswersWhatItSaidItWould()
    {
        CodeCommand[] commands =
        [
            CodeCommand.Find, CodeCommand.FindReplace, CodeCommand.FindNext, CodeCommand.FindPrevious,
            CodeCommand.ToggleFindMatchCase, CodeCommand.ToggleFindWholeWord, CodeCommand.ToggleFindRegex,
            CodeCommand.ReplaceOne, CodeCommand.ReplaceAll, CodeCommand.SelectAllMatches,
        ];
        foreach (var command in commands)
            foreach (var bar in new[] { "closed", "open", "replacing" })
                foreach (var text in new[] { "", "one", "absent" })
                    foreach (var readOnly in new[] { false, true })
                    foreach (var drawn in new[] { false, true })
                    {
                        var editor = Editor("one two one");
                        editor.Find.HasBar = drawn;
                        editor.ReadOnly = readOnly;
                        if (bar != "closed") editor.Find.Open(replacing: bar == "replacing");
                        editor.Find.Search = new CodeSearch(text);

                        var said = editor.CanExecute(command);
                        editor.Execute(command).Should().Be(said, $"{command}, {bar}, '{text}', read-only {readOnly}, a bar to draw {drawn}");
                    }
    }

    /// <summary>
    /// Where the host draws no bar (a diff's side, a cell being edited), no key opens one or takes a selection for
    /// something to look for. A search the app gave it is still walked by F3.
    /// </summary>
    [Fact]
    public void AHostWithNoBar_AnswersNoKeyOfTheFinds_UntilItIsGivenASearch()
    {
        var editor = Editor("one two one");
        editor.Find.HasBar = false;
        editor.Selection = On(0, 0, 3);

        bool Press(string key, KeyModifiers modifiers = KeyModifiers.None) =>
            editor.HandleKey(key, modifiers, KeyboardConvention.Standard, null);

        Press("f", KeyModifiers.Command).Should().BeFalse();
        Press("h", KeyModifiers.Command).Should().BeFalse();
        Press("F3").Should().BeFalse();
        editor.Find.IsOpen.Should().BeFalse();

        editor.Find.Search = new CodeSearch("one");
        Press("F3").Should().BeTrue();
        Show(editor.Selection).Should().Be("0:8-0:11");
    }

    /// <summary>With the bar closed, F3 looks for the selection and goes on to the next one of it.</summary>
    [Fact]
    public void TheNextMatchOfASelection_NeedsNoOpenBar()
    {
        var editor = Editor("one two one");
        editor.Selection = On(0, 0, 3);

        editor.HandleKey("F3", KeyModifiers.None, KeyboardConvention.Standard, null).Should().BeTrue();

        Show(editor.Selection).Should().Be("0:8-0:11");
        editor.Find.IsOpen.Should().BeFalse();
    }
}
