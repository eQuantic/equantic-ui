using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a spreadsheet of 100 000 rows by 100 columns costs on Photon: a keystroke, which builds the
/// sheet again and with it the window of cells, and a scroll step inside the cells already built, which
/// builds nothing.
/// <para>
/// The guard is the WORK, counted, as the table's is (#1397, #1915): the cells a step builds and the layout nodes
/// its frame walks, which no runner's load can move. A time alarm stood beside it, read on the fastest step or key,
/// and went in #2510: a test decides on what happened, never on the clock (#2085). A busy macOS runner had measured a
/// scroll step at 21.6 ms against its 12 ms, and the twin's 5 ms on the summary ejected a pull request that touched no
/// sheet (#2508). What the counts do not see, work per node and work outside the tree, no clock on a shared runner
/// measured either without failing for reasons of its own.
/// </para>
/// </summary>
[Collection(PerfHarnessCollection.Name)]
public class SpreadsheetPerfTests
{
    private readonly ITestOutputHelper _output;

    public SpreadsheetPerfTests(ITestOutputHelper output) => _output = output;

    private static (PhotonHost Host, SheetController Sheet) Open()
    {
        var sheet = new SheetController(rows: 100_000, cols: 100);
        for (var row = 0; row < 200; row++)
            for (var column = 0; column < 4; column++)
                sheet.Document.SetCell(new CellRef(row, column), $"r{row}c{column}");
        var host = new PhotonHost(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill },
            PhotonTheme.Instance, ThemeMode.Light, 1440, 900)
        {
            SmoothScroll = false,
            ReducedMotion = true,
        };
        for (var t = 0; t < 4; t++) host.RenderFrame(new DisplayListBuilder(), t * 16);
        return (host, sheet);
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node)
            foreach (var below in Walk(child))
                yield return below;
    }

    /// <summary>The layout nodes a frame walked: every node of the tree it laid out, overlays included.</summary>
    private static int Walked(PhotonHost host) =>
        Walk(host.LastFrame!.Root).Count() + host.LastFrame!.OverlayRoots.Sum(root => Walk(root).Count());

    /// <summary>The cells the frame holds, by their configuration: the same objects when nothing built.</summary>
    private static List<TableViewCell> Cells(PhotonHost host) =>
        Walk(host.LastFrame!.Root).Select(n => n.Source).OfType<TableViewCell>().Where(c => !c.Mark).ToList();

    [Fact]
    public void AKeystroke_BuildsTheWindowAgain_AndLaysOutAScreenful()
    {
        var (host, sheet) = Open();
        var region = host.LastFrame!.TableRegions.Single();
        var at = region.Bounds.Center;
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        var time = 100f;
        for (var i = 0; i < 5; i++)
        {
            host.KeyDown(i % 2 == 0 ? "ArrowRight" : "ArrowLeft");
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }

        var window = Walked(host);
        const int keys = 40;
        var walked = new int[keys];
        for (var i = 0; i < keys; i++)
        {
            // Across and back inside the window: each moves the active cell and builds the sheet again.
            host.KeyDown(i % 2 == 0 ? "ArrowRight" : "ArrowLeft").Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            walked[i] = Walked(host);
        }
        var cells = Cells(host).Count;

        _output.WriteLine($"a keystroke at 100,000 × 100: {cells} cells in the window, {walked.Max()} layout nodes");
        cells.Should().BeLessThan(1_500, "the window and its overscan, never a row or a column whole");
        walked.Max().Should().BeLessThan(window * 2, "a keystroke lays out a screenful, as the frame before it did");
        sheet.Editing.Should().BeFalse();
    }

    [Fact]
    public void ACharacterTypedIntoAnEntry_LaysOutAScreenfulAndItsEditor()
    {
        var (host, sheet) = Open();
        var region = host.LastFrame!.TableRegions.Single();
        var at = region.Bounds.Center;
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        var time = 100f;
        for (var i = 0; i < 5; i++)
        {
            host.TextInput("w");
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }

        var window = Walked(host);
        const int keys = 40;
        var walked = new int[keys];
        for (var i = 0; i < keys; i++)
        {
            // Each character grows the entry, measures its line and builds the sheet with its editor.
            host.TextInput(i % 2 == 0 ? "a" : "b").Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            walked[i] = Walked(host);
        }

        _output.WriteLine($"a character into an entry at 100,000 × 100: {sheet.Entry.Document.Text.Length} characters, "
            + $"the editor over {sheet.EditorRange.ColCount} columns, {walked.Max()} layout nodes");
        sheet.Editing.Should().BeTrue();
        sheet.Entry.Document.Text.Length.Should().Be(45);
        // An absolute ceiling beside the relative one: the frame the nodes are compared with is already editing, so
        // an entry that laid out a whole row or column in every frame would raise both, and only the cells say so.
        Cells(host).Count.Should().BeLessThan(1_500, "the window and its overscan, never a row or a column whole");
        walked.Max().Should().BeLessThan(window * 2, "a character lays out a screenful and its editor, as the frame before it did");
    }

    [Fact]
    public void AScrollStepInsideTheBuiltCells_BuildsNothing_AndLaysOutWhatIsInView()
    {
        var (host, _) = Open();
        var region = host.LastFrame!.TableRegions.Single();
        var at = region.Bounds.Center;
        var time = 100f;
        for (var i = 0; i < 5; i++)
        {
            host.ScrollBy(at.X, at.Y, 0, 4, stepped: false);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            host.ScrollBy(at.X, at.Y, 0, -4, stepped: false);
            host.RenderFrame(new DisplayListBuilder(), time += 16);
        }
        var before = Cells(host);
        var window = Walked(host);

        const int steps = 40;
        var walked = new int[steps];
        for (var i = 0; i < steps; i++)
        {
            // Two points either way: well inside the three rows and columns of overscan.
            host.ScrollBy(at.X, at.Y, i % 2 == 0 ? 2 : -2, i % 2 == 0 ? 2 : -2, stepped: false).Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            walked[i] = Walked(host);
        }
        var after = Cells(host);

        _output.WriteLine($"a scroll step inside the window at 100,000 × 100: {after.Count} cells, {window} layout nodes");
        after.Should().HaveSameCount(before);
        after.Zip(before).Should().OnlyContain(pair => ReferenceEquals(pair.First, pair.Second),
            "a step inside the built cells moves them and builds none, the sheet included");
        walked.Should().AllBeEquivalentTo(window, "a step inside the window lays out the nodes in view, the same ones");
    }
}
