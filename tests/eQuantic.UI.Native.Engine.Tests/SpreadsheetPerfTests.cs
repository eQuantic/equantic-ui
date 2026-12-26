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
/// sheet (#2508). What the alarm caught that the cells and nodes cannot is counted instead: work per node, as what each
/// frame measures is held to the texts it shows, and work outside the tree, as the questions each frame asks the
/// sheet's own spans (<see cref="SheetSpans.Asked"/>) are held far below a walk over the rows. The window sits ninety
/// thousand rows down, where such a walk could not hide.
/// </para>
/// </summary>
[Collection(PerfHarnessCollection.Name)]
public class SpreadsheetPerfTests
{
    private readonly ITestOutputHelper _output;

    public SpreadsheetPerfTests(ITestOutputHelper output) => _output = output;

    /// <summary>A measurer that counts what it measures, the approximate one doing the measuring.</summary>
    private sealed class CountingMeasurer : ITextMeasurer
    {
        public int Count { get; private set; }

        public TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            Count++;
            return ApproximateTextMeasurer.Instance.Measure(text, style, typeScale, maxWidth, maxLines);
        }
    }

    /// <summary>The texts a frame shows: the text nodes of the tree it laid out, overlays included.</summary>
    private static int Texts(PhotonHost host) =>
        Walk(host.LastFrame!.Root).Count(node => node.Source is Text)
        + host.LastFrame!.OverlayRoots.Sum(root => Walk(root).Count(node => node.Source is Text));

    /// <summary>Where the sheet's data and its window sit, deep under its first rows: a window found by a walk over the
    /// rows from the first would ask its spans ninety thousand questions more there.</summary>
    private const int Deep = 90_000;

    /// <summary>
    /// What a key, a character or a step may ask the sheet's spans (#2510): a frame that finds its window by a search
    /// and places the cells in it asks about three thousand (2,915 for a step, 2,920 for a key, 3,110 for a character),
    /// and one that walked the rows from the first to find its window would ask ninety thousand more.
    /// </summary>
    private const int Questions = 10_000;

    /// <summary>The questions the sheet's two axes have been asked: what finding the window costs outside the tree.</summary>
    private static int Asked(SheetController sheet) => sheet.Document.RowSpans.Asked + sheet.Document.ColumnSpans.Asked;

    private static (PhotonHost Host, SheetController Sheet, CountingMeasurer Measurer) Open()
    {
        var sheet = new SheetController(rows: 100_000, cols: 100);
        for (var row = 0; row < 200; row++)
            for (var column = 0; column < 4; column++)
                sheet.Document.SetCell(new CellRef(Deep + row, column), $"r{row}c{column}");
        // The window brought down to the data, as a selection made from code brings its cell into view.
        sheet.Selection = new SheetRange(new CellRef(Deep + 20, 1));
        var measurer = new CountingMeasurer();
        var host = new PhotonHost(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill },
            PhotonTheme.Instance, TestSettings.Light with { ReducedMotion = true }, 1440, 900, measurer)
        {
            SmoothScroll = false,
        };
        for (var t = 0; t < 4; t++) host.RenderFrame(new DisplayListBuilder(), t * 16);
        return (host, sheet, measurer);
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
        var (host, sheet, measurer) = Open();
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
        var reads = new (int Measured, int Texts)[keys];
        var questions = new int[keys];
        for (var i = 0; i < keys; i++)
        {
            // Across and back inside the window: each moves the active cell and builds the sheet again.
            var measured = measurer.Count;
            var asking = Asked(sheet);
            host.KeyDown(i % 2 == 0 ? "ArrowRight" : "ArrowLeft").Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            walked[i] = Walked(host);
            reads[i] = (measurer.Count - measured, Texts(host));
            questions[i] = Asked(sheet) - asking;
        }
        var cells = Cells(host).Count;

        _output.WriteLine($"a keystroke at 100,000 × 100: {cells} cells in the window, {walked.Max()} layout nodes, "
            + $"{reads[0].Measured} measurements for {reads[0].Texts} texts");
        cells.Should().BeLessThan(1_500, "the window and its overscan, never a row or a column whole");
        walked.Max().Should().BeLessThan(window * 2, "a keystroke lays out a screenful, as the frame before it did");
        Rebuilt(reads, "a keystroke");
        questions.Should().OnlyContain(asked => asked < Questions, "a keystroke finds its window without a walk over the rows");
        sheet.Editing.Should().BeFalse();
    }

    [Fact]
    public void ACharacterTypedIntoAnEntry_LaysOutAScreenfulAndItsEditor()
    {
        var (host, sheet, measurer) = Open();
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
        var reads = new (int Measured, int Texts)[keys];
        var questions = new int[keys];
        for (var i = 0; i < keys; i++)
        {
            // Each character grows the entry, measures its line and builds the sheet with its editor.
            var measured = measurer.Count;
            var asking = Asked(sheet);
            host.TextInput(i % 2 == 0 ? "a" : "b").Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            walked[i] = Walked(host);
            reads[i] = (measurer.Count - measured, Texts(host));
            questions[i] = Asked(sheet) - asking;
        }

        _output.WriteLine($"a character into an entry at 100,000 × 100: {sheet.Entry.Document.Text.Length} characters, "
            + $"the editor over {sheet.EditorRange.ColCount} columns, {walked.Max()} layout nodes");
        sheet.Editing.Should().BeTrue();
        sheet.Entry.Document.Text.Length.Should().Be(45);
        // An absolute ceiling beside the relative one: the frame the nodes are compared with is already editing, so
        // an entry that laid out a whole row or column in every frame would raise both, and only the cells say so.
        Cells(host).Count.Should().BeLessThan(1_500, "the window and its overscan, never a row or a column whole");
        walked.Max().Should().BeLessThan(window * 2, "a character lays out a screenful and its editor, as the frame before it did");
        Rebuilt(reads, "a character");
        questions.Should().OnlyContain(asked => asked < Questions, "a character finds its window without a walk over the rows");
    }

    [Fact]
    public void AScrollStepInsideTheBuiltCells_BuildsNothing_AndLaysOutWhatIsInView()
    {
        var (host, sheet, measurer) = Open();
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
        var reads = new (int Measured, int Texts)[steps];
        var questions = new int[steps];
        for (var i = 0; i < steps; i++)
        {
            // Two points either way: well inside the three rows and columns of overscan.
            var measured = measurer.Count;
            var asking = Asked(sheet);
            host.ScrollBy(at.X, at.Y, i % 2 == 0 ? 2 : -2, i % 2 == 0 ? 2 : -2, stepped: false).Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), time += 16);
            walked[i] = Walked(host);
            reads[i] = (measurer.Count - measured, Texts(host));
            questions[i] = Asked(sheet) - asking;
        }
        var after = Cells(host);

        _output.WriteLine($"a scroll step inside the window at 100,000 × 100: {after.Count} cells, {window} layout nodes, "
            + $"{reads[0].Measured} measurements for {reads[0].Texts} texts");
        after.Should().HaveSameCount(before);
        after.Zip(before).Should().OnlyContain(pair => ReferenceEquals(pair.First, pair.Second),
            "a step inside the built cells moves them and builds none, the sheet included");
        walked.Should().AllBeEquivalentTo(window, "a step inside the window lays out the nodes in view, the same ones");
        reads.Should().OnlyContain(read => read.Measured <= read.Texts,
            "a step inside the built cells measures each text it shows at most once");
        questions.Should().OnlyContain(asked => asked < Questions, "a step finds its window without a walk over the rows");
    }

    /// <summary>
    /// What a frame that built the sheet again measured, held to its texts (#2510): measured at 248 for 151 texts after a
    /// key and 255 for 152 after a character, every frame alike, where a step that builds nothing measures each text
    /// once. Never more than twice what it shows, so a layout that measured each text one time more fails, and the same
    /// at every key, so a measurement that grew from frame to frame fails as well.
    /// </summary>
    private static void Rebuilt((int Measured, int Texts)[] reads, string what)
    {
        reads.Should().OnlyContain(read => read.Measured <= read.Texts * 2,
            $"{what} measures each text it shows at most twice");
        reads.Select(read => read.Measured).Should().AllBeEquivalentTo(reads[0].Measured,
            $"{what} measures as much as the one before it");
    }
}
