using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the editor does on EVERY frame or every key, counted against a file of the size an IDE opens.
/// <para>
/// Nothing here is a time. A test decides on what happened, never on the clock (#2085): the three ceilings that stood
/// here put healthy pull requests out of the merge queue on a busy runner (#2797). Each case counts what its regression
/// repeated, a line segmented or a line of the file made something of, and reads it from what the work ALLOCATED, which
/// a slow machine does not change: a line's cells are arrays as long as the line, and whatever is made for a line of the
/// file is at least one object. Each count has a floor beside it, the same counter over work that does segment a line or
/// build one, so a counter that stops counting fails.
/// </para>
/// </summary>
[Collection(PerfHarnessCollection.Name)]
public class CodeEditorPerfTests
{
    private readonly ITestOutputHelper _output;

    public CodeEditorPerfTests(ITestOutputHelper output) => _output = output;

    /// <summary>The bytes <paramref name="work"/> allocates on this thread.</summary>
    private static long Allocated(Action work)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        work();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>The bytes that segmenting <paramref name="line"/> once allocates: the unit the counts below are in, so what
    /// some work allocated over it is how many times it can have segmented the line, or one like it.</summary>
    private static long OneSegmenting(string line)
    {
        void Once() => _ = new CodeLineCells(line, CodeLanguages.CSharp.Rules.IndentWidth);
        Once(); // what the runtime keeps from the first call is no part of a line's cost
        return Allocated(Once);
    }

    /// <summary>
    /// The bracket under the caret is looked for on every frame the caret is on one, and its pair
    /// can be the last line of the file. Stepped the way the caret steps, the walk built every
    /// line's text elements on the way, 3000 of them here.
    /// </summary>
    [Fact]
    public void TheBracketWalkThroughALongFile_BuildsNoLinesTextElements()
    {
        const int lines = 3000;
        string Line(int i) => $"    var x{i} = compute(a, b); // e\u0301 \U0001F600 \u4E2D";
        CodeEditorController Open(int count) => new("{\n" + string.Join("\n", Enumerable.Range(0, count).Select(Line)) + "\n}", CodeLanguages.CSharp)
        {
            Selection = new CodeRange(CodePosition.Start),
        };
        Open(3).BracketAtCaret()!.Value.There.Line.Should().Be(4);
        var editor = Open(lines);
        var one = OneSegmenting(Line(lines));

        // The first walk, before anything has read the file's lines: a line's text elements are kept once they are built.
        CodePosition? pair = null;
        var walked = Allocated(() => pair = editor.BracketAtCaret()?.There) / one;
        // The floor: a hundred lines asked for their cells are a hundred lines built, and none of them was there already.
        var asked = Allocated(() =>
        {
            for (var line = 1; line <= 100; line++) editor.CellsOf(line);
        }) / one;

        _output.WriteLine($"a bracket walk over {lines} lines built the text elements of {walked}, and a hundred asked for built {asked}");
        pair!.Value.Line.Should().Be(lines + 1);
        walked.Should().BeLessThan(10, "the walk runs on every frame, and reads the text without its elements");
        asked.Should().BeGreaterThanOrEqualTo(90, "a hundred lines are built when they are asked for, or the count above says nothing");
    }

    /// <summary>
    /// A scroll step rebuilds the editor, and a build measured the whole file three times over: every
    /// selected line's band, every match of the search (found again from scratch, and each made a
    /// mark for the block to throw away), and every line's width, to find the widest. A select-all
    /// with a search on is what an IDE does on a large file, and it has to scroll.
    /// <para>
    /// The same steps run over a file ten times shorter, whose view shows as much: what the longer file's allocate beyond
    /// that, over the lines it is longer by, is what they made for a line out of view. The least that can be is a match in
    /// a list, 16 bytes. Each line ends in a letter past ASCII, so that measuring its width segments it.
    /// </para>
    /// </summary>
    [Fact]
    public void AScrollStepThroughALongSelectedSearchedFile_BuildsTheLinesInView()
    {
        const int longer = 5_000, shorter = 500;
        Steps(shorter); // what the runtime keeps from the first steps is no part of a line's cost
        var (few, _) = Steps(shorter);
        var (many, inView) = Steps(longer);
        var perLine = (many - few) / (double)(longer - shorter);

        _output.WriteLine($"a scroll step allocates {few / 1024} KB over {shorter} selected, searched lines and {many / 1024} KB over {longer}: "
            + FormattableString.Invariant($"{perLine:F2} bytes for each line more, and builds {inView} lines"));
        inView.Should().BeInRange(20, 200, "a scroll step builds the lines in view, and those are what is counted");
        few.Should().BeGreaterThan(inView * 100, "a step makes something for each line it builds, or what it allocates says nothing");
        perLine.Should().BeLessThan(4, "a scroll step makes nothing for a line out of view: no band, no match, no width");
    }

    /// <summary>What a scroll step allocates over a selected, searched file of <paramref name="lines"/> lines, and the lines
    /// the last one built.</summary>
    private static (long Each, int Built) Steps(int lines)
    {
        var text = string.Join("\n", Enumerable.Range(0, lines).Select(i => $"    var needle{i} = compute(a, {i}); // \u00e9"));
        var editor = new CodeEditor(text, "csharp") { Height = SizeValue.Fill, Search = "needle" };
        editor.Editor.SelectAll();
        // A wheel's notch arrives at once: one that glides moves with the clock, and with no time handed to the frames it
        // never moved, so a step built nothing again and the alarm over it timed twenty frames of a still editor (#2797).
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 800, 600) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        var viewport = host.RenderFrame(new DisplayListBuilder()).ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical);
        // Over the gutter, which the vertical viewport holds and the sideways one does not.
        var (x, y) = (viewport.Bounds.X + 4, viewport.Bounds.Y + 20);
        // One frame says where the view stands, and the next draws the lines the editor built for it.
        void Step()
        {
            host.ScrollBy(x, y, 0, StepOf);
            host.RenderFrame(new DisplayListBuilder());
            host.RenderFrame(new DisplayListBuilder());
        }

        // Warm: the first steps measure the lines they bring into view.
        for (var i = 0; i < 5; i++) Step();
        var from = editor.Editor.View.Y;
        const int steps = 20;
        var allocated = Allocated(() =>
        {
            for (var i = 0; i < steps; i++) Step();
        });
        (editor.Editor.View.Y - from).Should().BeApproximately(steps * StepOf, 1, "each step has to scroll, or nothing is built again");
        return (allocated / steps, Built(host.LastFrame!.Root));
    }

    /// <summary>What a step scrolls by, in dp: about three lines, a notch of a wheel.</summary>
    private const float StepOf = 60;

    /// <summary>The lines of the file a frame laid out: the texts that hold the word each line has once.</summary>
    private static int Built(LayoutNode node) =>
        (node.Source is Text text && text.PlainContent.Contains("compute", StringComparison.Ordinal) ? 1 : 0) + node.Children.Sum(Built);

    /// <summary>
    /// An arrow asks the line where the next text element starts. Segmenting the line anew for
    /// every press made a long line cost its whole length per key; the controller's cells are
    /// segmented once per change of the line.
    /// </summary>
    [Fact]
    public void ArrowsAlongALongLine_SegmentItOnce()
    {
        var line = string.Concat(Enumerable.Repeat("abc e\u0301 \U0001F600 \u4E2D ", 250));
        CodeEditorController Open(string text)
        {
            var opened = new CodeEditorController(text, CodeLanguages.CSharp);
            opened.Selection = new CodeRange(opened.Document.End);
            return opened;
        }
        void Arrow(CodeEditorController pressed) => pressed.Move(CodeMotion.Character, CodeDirection.Backward);
        Arrow(Open("abc"));
        var editor = Open(line);
        var one = OneSegmenting(line);

        const int presses = 1000;
        long segmented = 0;
        for (var i = 0; i < presses; i++)
            segmented += Allocated(() => Arrow(editor)) / one;
        var end = editor.Caret.Column;
        // The floor: a line that changed is segmented again.
        var changed = Allocated(() =>
        {
            editor.Insert("x");
            Arrow(editor);
        }) / one;

        _output.WriteLine($"{presses} arrows along a {line.Length}-unit line segmented it {segmented} times, and a change and an arrow {changed}");
        end.Should().BeLessThan(line.Length - presses, "each arrow moves by an element, or none asked for one");
        segmented.Should().BeLessThanOrEqualTo(1, "an arrow must not cost the line's length");
        changed.Should().BeGreaterThanOrEqualTo(1, "a line that changed is segmented again, or the count above says nothing");
    }
}
