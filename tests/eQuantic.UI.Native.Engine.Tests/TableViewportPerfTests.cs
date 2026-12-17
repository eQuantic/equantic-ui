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
/// What a table costs on Photon per scroll, over Excel's whole sheet: a step inside the cells already
/// built, which builds nothing, and a step that leaves them, which builds the window again.
/// <para>
/// The guard is the WORK a step does, counted, which no runner's load can move (#1397): the cells it
/// builds, and the layout nodes its frame walks. A step inside the window builds none and walks the
/// same nodes as the frame before it; a step that leaves the window builds the window and its
/// overscan, never a row or a column whole.
/// </para>
/// <para>
/// A time alarm stood beside it, read on the fastest step, and went in #2511: a test decides on what happened,
/// never on the clock (#2085), and a busy macOS runner had averaged 22.9 ms against its 12 ms on a pull request that
/// touched no table. What it caught that the cells and the nodes could not, work per node, is counted as well: every
/// frame measures each text it shows once, so a step that measured the visible cells' text again fails by its count.
/// </para>
/// </summary>
[Collection(PerfHarnessCollection.Name)]
public class TableViewportPerfTests
{
    private readonly ITestOutputHelper _output;

    public TableViewportPerfTests(ITestOutputHelper output) => _output = output;

    private sealed class Counter
    {
        public int Built;
    }

    /// <summary>A measurer that counts what it measures, the approximate one doing the measuring.</summary>
    private sealed class CountingMeasurer : ITextMeasurer
    {
        public int Count { get; private set; }

        public TextMeasurement Measure(string text, TypeStyle style, float typeScale, float maxWidth, int maxLines)
        {
            Count++;
            return ApproximateTextMeasurer.Instance.Measure(text, style, typeScale, maxWidth, maxLines);
        }
    }

    /// <summary>The texts a frame shows: the text nodes of the tree it laid out, overlays included.</summary>
    private static int Texts(PhotonHost host)
    {
        var frame = host.LastFrame!;
        return Count(frame.Root) + frame.OverlayRoots.Sum(Count);

        static int Count(LayoutNode node)
        {
            var count = node.Source is Text ? 1 : 0;
            foreach (var child in node.Children) count += Count(child);
            return count;
        }
    }

    /// <summary>Renders a frame, and holds what it measured to each text it shows, once.</summary>
    private static void Frame(PhotonHost host, CountingMeasurer measurer, float time)
    {
        var before = measurer.Count;
        host.RenderFrame(new DisplayListBuilder(), time);
        (measurer.Count - before).Should().Be(Texts(host), "a frame measures each text it shows once");
    }

    /// <summary>The layout nodes a frame walked: every node of the tree it laid out, overlays included.</summary>
    private static int Walked(PhotonHost host)
    {
        var frame = host.LastFrame!;
        return Count(frame.Root) + frame.OverlayRoots.Sum(Count);

        static int Count(LayoutNode node)
        {
            var count = 1;
            foreach (var child in node.Children) count += Count(child);
            return count;
        }
    }

    private static (PhotonHost Host, float X, float Y) Open(Counter counter, CountingMeasurer measurer)
    {
        var table = new TableView(new UniformTableSpans(1_048_576 + 1, 28), new UniformTableSpans(16_384 + 1, 96),
            (row, column) =>
            {
                counter.Built++;
                return new Text($"{row}:{column}", TypeRole.Caption, maxLines: 1);
            })
        {
            PinnedRows = 1,
            PinnedColumns = 1,
        };
        var host = new PhotonHost(table, PhotonTheme.Instance, ThemeMode.Light, 1440, 900, measurer)
        {
            SmoothScroll = false,
            ReducedMotion = true,
        };
        for (var t = 0; t < 4; t++) host.RenderFrame(new DisplayListBuilder(), t * 16);
        var region = host.LastFrame!.TableRegions.Single();
        return (host, region.Viewport.Scroll.Viewport.Width / 2 + 100, 400);
    }

    [Fact]
    public void AStepInsideTheBuiltCells_BuildsNothing_AndMeasuresWhatIsInView()
    {
        var counter = new Counter();
        var measurer = new CountingMeasurer();
        var (host, x, y) = Open(counter, measurer);
        var time = 100f;
        // Warm, and back where the counted steps start.
        for (var i = 0; i < 5; i++)
        {
            host.ScrollBy(x, y, 0, 4, stepped: false);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            host.ScrollBy(x, y, 0, -4, stepped: false);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }

        var built = counter.Built;
        var window = Walked(host);
        const int steps = 40;
        var walked = new int[steps];
        for (var i = 0; i < steps; i++)
        {
            // Two points either way: well inside the three rows of overscan.
            host.ScrollBy(x, y, i % 2 == 0 ? 2 : -2, i % 2 == 0 ? 2 : -2, stepped: false).Should().BeTrue();
            Frame(host, measurer, time += 16);
            walked[i] = Walked(host);
        }

        _output.WriteLine($"a scroll step inside the window at 1,048,576 × 16,384: {window} layout nodes, "
            + $"{Texts(host)} texts measured once each");
        counter.Built.Should().Be(built, "a step inside the built cells moves them and builds none");
        walked.Should().AllBeEquivalentTo(window, "a step inside the window lays out the nodes in view, the same ones");
    }

    [Fact]
    public void AStepThatLeavesTheBuiltCells_RebuildsOnlyTheWindow_AndMeasuresWhatIsInView()
    {
        var counter = new Counter();
        var measurer = new CountingMeasurer();
        var (host, x, y) = Open(counter, measurer);
        var time = 100f;
        for (var i = 0; i < 3; i++)
        {
            host.ScrollBy(x, y, 0, 900, stepped: false);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }

        var built = counter.Built;
        var window = Walked(host);
        const int steps = 20;
        var walked = new int[steps];
        for (var i = 0; i < steps; i++)
        {
            // A page down and across: every visible row and column leaves the cells built.
            host.ScrollBy(x, y, 1500, 900, stepped: false).Should().BeTrue();
            Frame(host, measurer, time += 16);
            Frame(host, measurer, time += 16);
            walked[i] = Walked(host);
        }
        var cellsEach = (counter.Built - built) / (double)steps;

        _output.WriteLine($"a window rebuild at 1,048,576 × 16,384: {cellsEach:F0} cells built, {walked.Max()} layout nodes, "
            + $"{Texts(host)} texts measured once each");
        cellsEach.Should().BeLessThan(1500, "a rebuild builds the window and its overscan, never a row or a column whole");
        walked.Max().Should().BeLessThan(window * 2, "a rebuilt window lays out a screenful, as the one it replaced did");
    }
}
