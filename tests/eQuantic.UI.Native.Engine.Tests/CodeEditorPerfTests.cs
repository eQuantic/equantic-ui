using System.Text.RegularExpressions;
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
/// Nothing here is a time. A test decides on what happened, never on the clock (#2085): three ceilings in milliseconds
/// stood here, and the arrows' put two healthy pull requests out of the merge queue in one day (#2797). Each case counts
/// what its regression repeated, a line segmented or a line of the file made something of, and reads it from what the work
/// ALLOCATED, which a slow machine does not change: a line's text elements are an array as long as the line, and what a
/// build makes for a line of the file is 16 bytes at the least. Each count has a floor beside it, the same counter over
/// work that does segment a line or build one, so a counter that stops counting fails. Work that allocates nothing is not
/// seen: a loop that steps over a line's elements and keeps none of them would pass.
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

    /// <summary>The bytes that building the text elements of <paramref name="line"/> once allocates.</summary>
    private static long OneLine(string line)
    {
        void Once() => _ = new CodeLineCells(line, CodeLanguages.CSharp.Rules.IndentWidth);
        Once(); // what the runtime keeps from the first call is no part of a line's cost
        var one = Allocated(Once);
        one.Should().BeGreaterThan(line.Length, "a line's text elements are arrays as long as it, or nothing here is counted");
        return one;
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
        var one = OneLine(Line(lines));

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
        Steps(longer); // what the runtime keeps from the first steps, and compiles after many, is no part of a line's cost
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
        var editor = new CodeEditor(text, "csharp") { Height = SizeValue.Fill, Search = new CodeSearch("needle") };
        editor.Editor.SelectAll();
        // A wheel's notch arrives at once: one that glides moves with the clock, and with no time handed to the frames it
        // never moved, so a step built nothing again and the alarm over it timed an editor that stood still (#2797).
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

    /// <summary>
    /// The first frame is built before layout has said how tall the view is, and it built the whole file: 20,000 lines
    /// allocated 738 MB, and the next frame threw them away (#2808). It builds what the tallest view could show now, as
    /// many lines of a file ten times longer, and no more than the height its component states.
    /// </summary>
    [Theory]
    [InlineData("fill", 280)]
    [InlineData("fixed", 45)]
    [InlineData("capped", 45)]
    [InlineData("diff", 280)]
    [InlineData("inline", 280)]
    public void AFilesFirstFrame_BuildsNoLineThatNoViewCouldShow(string kind, int most)
    {
        int First(int lines) => Built(Rendered(Bounded(kind, lines), 600).LastFrame!.Root);

        var (few, many) = (First(1_000), First(10_000));

        _output.WriteLine($"{kind}: the first frame builds {few} of 1,000 lines and {many} of 10,000");
        many.Should().Be(few, "what the first frame builds does not grow with the file");
        many.Should().BeInRange(20, kind == "diff" ? most * 2 : most);
    }

    /// <summary>The first frame a person sees has every line its view shows, in a window as tall as a screen gets.</summary>
    [Theory]
    [InlineData("fill")]
    [InlineData("diff")]
    [InlineData("inline")]
    public void AFilesFirstFrame_HasNoBlankLine_HoweverTallTheWindow(string kind)
    {
        const float tall = 4_000;
        var host = Rendered(Bounded(kind, 10_000), tall);
        var first = Built(host.LastFrame!.Root);
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());

        first.Should().BeGreaterThanOrEqualTo(Built(host.LastFrame!.Root), "the first frame holds what the measured one does");
    }

    /// <summary>
    /// An editor that grew with its code and scrolls it again has a new view, which goes where the editor was last asked to
    /// before it says where it stands. Its first frame holds the lines there, and not the top of the file alone.
    /// </summary>
    [Fact]
    public void AViewMountedAgain_OpensOnTheLinesTheEditorWasAskedFor()
    {
        var page = new Resized(File(10_000));
        var host = Rendered(page, 600);
        host.RenderFrame(new DisplayListBuilder());
        page.Editor!.Editor.RevealInCenter(new CodePosition(5_000, 0));
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());
        Holds(host.LastFrame!.Root, 5_000).Should().BeTrue("the editor went there");

        page.Show(SizeValue.Hug);
        host.RenderFrame(new DisplayListBuilder());
        Built(host.LastFrame!.Root).Should().Be(10_000, "it grew with its code");
        page.Show(SizeValue.Fill);
        host.RenderFrame(new DisplayListBuilder());

        Holds(host.LastFrame!.Root, 5_000).Should().BeTrue("the view stands there in its first frame");
        Built(host.LastFrame!.Root).Should().BeLessThan(300);
    }

    /// <summary>
    /// A pane closed to no height, as a splitter closes one, has a view that measures 0, and that is where it stands. Taken for
    /// a view not mounted yet, each build went back to the place last asked for, the frame said where the view was, and that
    /// asked for a build: the host drew frame after frame for as long as the pane was closed.
    /// </summary>
    [Fact]
    public void APaneClosedToNoHeight_ComesToRest_AndOpensWhereItStood()
    {
        var page = new Resized(File(10_000), pane: 600);
        var host = Rendered(page, 600);
        var editor = page.Editor!.Editor;
        editor.Folding.Delay = TimeSpan.Zero;
        editor.Occurrences.Delay = TimeSpan.Zero;
        host.SmoothScroll = false;
        void Draw()
        {
            for (var i = 0; i < 6; i++) host.RenderFrame(new DisplayListBuilder());
        }
        Draw();
        editor.RevealInCenter(new CodePosition(5_000, 0));
        Draw();
        var viewport = host.RenderFrame(new DisplayListBuilder()).ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical);
        host.ScrollBy(viewport.Bounds.X + 4, viewport.Bounds.Y + 20, 0, -20_000);
        Draw();
        var stood = editor.View.Y;
        host.NeedsRender.Should().BeFalse("nothing moves in the open pane");

        page.Open(0);
        Draw();
        host.NeedsRender.Should().BeFalse("nothing moves in a closed pane");

        page.Open(600);
        Draw();
        editor.View.Y.Should().Be(stood, "the pane opens where the person left it");
        Holds(host.LastFrame!.Root, (int)(stood / editor.Grid.Cell.Height) + 5).Should().BeTrue("and with its lines");
    }

    /// <summary>
    /// An app keeps an editor in a field and shows it again, in a tab. The view it is given then is a new one, so the first
    /// frame holds the lines at its top, and not those where the view before it stood.
    /// </summary>
    [Theory]
    [InlineData("fill")]
    [InlineData("diff")]
    [InlineData("inline")]
    public void AFileShownAgain_OpensOnTheLinesItsNewViewShows(string kind)
    {
        var page = new Tabbed(Bounded(kind, 10_000));
        var host = Rendered(page, 600);
        host.SmoothScroll = false;
        host.RenderFrame(new DisplayListBuilder());
        var viewport = host.RenderFrame(new DisplayListBuilder()).ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical);
        host.ScrollBy(viewport.Bounds.X + 4, viewport.Bounds.Y + 20, 0, 90_000);
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());
        Holds(host.LastFrame!.Root, 5).Should().BeFalse("the person scrolled away from the top");

        page.Show(false);
        host.RenderFrame(new DisplayListBuilder());
        page.Show(true);
        host.RenderFrame(new DisplayListBuilder());

        Holds(host.LastFrame!.Root, 5).Should().BeTrue("the view stands at the top in its first frame");
    }

    /// <summary>
    /// An app moves a file it keeps to the other side of a preview. The instance holds its new place before it leaves the old
    /// one, so nothing unmounts, and its new view says that it stands at the top (C# twin of <c>code-view-shown-again.spec.ts</c>).
    /// </summary>
    [Theory]
    [InlineData("fill")]
    [InlineData("diff")]
    [InlineData("inline")]
    public void AFileMovedWithinItsPage_ShowsTheLinesItsNewViewShows(string kind)
    {
        var page = new Sided(Bounded(kind, 10_000));
        var host = Rendered(page, 600);
        host.SmoothScroll = false;
        host.RenderFrame(new DisplayListBuilder());
        var viewport = host.RenderFrame(new DisplayListBuilder()).ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical);
        host.ScrollBy(viewport.Bounds.X + 4, viewport.Bounds.Y + 20, 0, 90_000);
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());
        Holds(host.LastFrame!.Root, 5).Should().BeFalse("the person scrolled away from the top");

        page.Swap();
        for (var i = 0; i < 2; i++) host.RenderFrame(new DisplayListBuilder());

        Holds(host.LastFrame!.Root, 5).Should().BeTrue("the new view stands at the top, and nobody scrolled it");
    }

    /// <summary>A page with one file beside a preview, which stand the other way round once swapped.</summary>
    private sealed class Sided(VisualNode file) : StatefulComponent
    {
        private bool _swapped;

        public void Swap() => SetState(() => _swapped = !_swapped);

        public override VisualNode Build(ComponentContext context)
        {
            var kept = new Flexible(file);
            var preview = new Text("a preview", TypeRole.BodyM);
            var sides = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill, Cross = CrossAlign.Stretch };
            sides.Add(_swapped ? kept : preview);
            sides.Add(_swapped ? preview : kept);
            return sides;
        }
    }

    /// <summary>A page with one file under a tab, kept as the app made it while another tab shows.</summary>
    private sealed class Tabbed(VisualNode file) : StatefulComponent
    {
        private bool _shown = true;

        public void Show(bool shown) => SetState(() => _shown = shown);

        public override VisualNode Build(ComponentContext context) => _shown ? file : new Text("another tab", TypeRole.BodyM);
    }

    private static bool Holds(LayoutNode node, int line) =>
        (node.Source is Text text && Regex.IsMatch(text.PlainContent, $@"\bx{line}\b")) || node.Children.Any(child => Holds(child, line));

    /// <summary>A page that changes how tall its editor is, or the pane it fills. The first editor it builds stays, and takes
    /// what the next ones say.</summary>
    private sealed class Resized(string code, float? pane = null) : StatefulComponent
    {
        private SizeValue _height = SizeValue.Fill;
        private float? _pane = pane;

        public CodeEditor? Editor { get; private set; }

        public void Show(SizeValue height) => SetState(() => _height = height);

        public void Open(float pane) => SetState(() => _pane = pane);

        public override VisualNode Build(ComponentContext context)
        {
            var built = new CodeEditor(code, "csharp") { Height = _height };
            Editor ??= built;
            return _pane is { } tall ? new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(tall) }, built) : built;
        }
    }

    /// <summary>With no viewport all of the code is on screen, on the first frame and after it.</summary>
    [Fact]
    public void AnUncappedEditor_BuildsAllOfItsCode()
    {
        var host = Rendered(new CodeEditor(File(1_000), "csharp"), 600);
        Built(host.LastFrame!.Root).Should().Be(1_000);
        host.RenderFrame(new DisplayListBuilder());
        Built(host.LastFrame!.Root).Should().Be(1_000);
    }

    private static string File(int lines) => string.Join("\n", Enumerable.Range(0, lines).Select(i => $"    var x{i} = compute(a, {i});"));

    private static VisualNode Bounded(string kind, int lines) => kind switch
    {
        "fixed" => new CodeEditor(File(lines), "csharp") { Height = SizeValue.Fixed(400) },
        "capped" => new CodeEditor(File(lines), "csharp") { MaxHeight = 400 },
        // Every unchanged line in view, so a side is as long as its file.
        "diff" => new CodeDiff(File(lines), "// changed\n" + File(lines), "csharp") { Height = SizeValue.Fill, Context = lines },
        "inline" => new CodeDiff(File(lines), "// changed\n" + File(lines), "csharp") { Height = SizeValue.Fill, Context = lines, Inline = true },
        _ => new CodeEditor(File(lines), "csharp") { Height = SizeValue.Fill },
    };

    /// <summary><paramref name="node"/> on a host whose first frame has been drawn, and no other.</summary>
    private static PhotonHost Rendered(VisualNode node, float height)
    {
        var host = new PhotonHost(node, PhotonTheme.Instance, TestSettings.Light, 800, height);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    /// <summary>What a step scrolls by, in dp: about three lines, a notch of a wheel.</summary>
    private const float StepOf = 60;

    /// <summary>The lines of the file a frame laid out: the texts that hold the word each line has once.</summary>
    private static int Built(LayoutNode node) =>
        (node.Source is Text text && text.PlainContent.Contains("compute", StringComparison.Ordinal) ? 1 : 0) + node.Children.Sum(Built);

    /// <summary>
    /// An arrow asks the line where the next text element starts. Segmenting the line anew for
    /// every press made a long line cost its whole length per key; the controller's cells are
    /// segmented once per change of the line. A press is counted when it allocates a byte for each unit
    /// of the line or more: the starts of its elements alone, the cheapest array of them, are over three.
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
        var one = OneLine(line);

        const int presses = 1000;
        var segmented = 0;
        for (var i = 0; i < presses; i++)
            if (Allocated(() => Arrow(editor)) >= line.Length) segmented++;
        var end = editor.Caret.Column;
        // The floor: a line that changed is segmented again, by the arrow after the change.
        editor.Insert("x");
        var changed = Allocated(() => Arrow(editor));

        _output.WriteLine($"{presses} arrows along a {line.Length}-unit line segmented it {segmented} times, and the one after a change allocated {changed} bytes, where the line's elements take {one}");
        end.Should().BeLessThan(line.Length - presses, "each arrow moves by an element, or none asked for one");
        segmented.Should().BeLessThanOrEqualTo(1, "an arrow must not cost the line's length");
        changed.Should().BeGreaterThanOrEqualTo(one, "a line that changed is segmented again, or the count above says nothing");
    }
}
