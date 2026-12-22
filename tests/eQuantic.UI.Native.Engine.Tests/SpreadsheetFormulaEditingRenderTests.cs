using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;
using LayoutNode = eQuantic.UI.Native.Framework.LayoutNode;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula written with help, as the family draws it on Photon (#989, 7d): the references coloured in the cell's editor
/// and the formula bar and outlined on the grid, the pointed range dashed, the completion list and the hint over the grid
/// under the cell, and the formula bar's list and hint under the bar, outside its field. Each asserted on the built and
/// laid-out frame, beside the same frame without the state (PROVING.md §8): a colour on screen can be there by
/// coincidence.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class SpreadsheetFormulaEditingRenderTests : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

    public SpreadsheetFormulaEditingRenderTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

    public void Dispose() => CultureInfo.CurrentCulture = _culture;

    private static readonly IReadOnlyList<ColorToken> Tones = SheetTheme.ReferencesOf(PhotonTheme.Instance);

    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static (PhotonHost Host, SheetController Sheet) Open(int rows = 40, string active = "D5", float barWidth = 0)
    {
        var sheet = new SheetController(rows, 12, new FormulaCalculator());
        sheet.Entry.SignatureHelp.Delay = TimeSpan.Zero;
        var page = new Column(gap: 4);
        var bars = new Row(gap: 4);
        if (barWidth > 0) bars.Add(new FormulaBar(sheet) { Width = SizeValue.Fixed(barWidth) });
        else bars.Add(new Flexible(new FormulaBar(sheet), 1));
        page.Add(bars);
        page.Add(new Flexible(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill }, 1));
        var host = new PhotonHost(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }, page),
            PhotonTheme.Instance, TestSettings.Light, 900, 600)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        sheet.Selection = new SheetRange(At(active));
        Frame(host, 16);
        return (host, sheet);
    }

    private static float _clock = 100;

    private static RealizeResult Frame(PhotonHost host, float time = -1)
    {
        _clock = time >= 0 ? time : _clock + 50;
        host.RenderFrame(new DisplayListBuilder(), _clock);
        // The sessions answer on the UI thread: a second frame draws what they answered.
        _clock += 50;
        return host.RenderFrame(new DisplayListBuilder(), _clock);
    }

    private static void Type(PhotonHost host, SheetController sheet, string text)
    {
        foreach (var character in text) sheet.HandleText(character.ToString());
        sheet.Refresh();
        Frame(host);
    }

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Descendants(child)) yield return below;
    }

    private static List<LayoutNode> Drawn(RealizeResult frame) =>
        [.. new[] { frame.Root }.Concat(frame.OverlayRoots).SelectMany(Descendants)];

    /// <summary>Every run drawn in a reference's tone, its text and its tone's index.</summary>
    private static List<(string Text, int Tone)> TonedRuns(RealizeResult frame) =>
        [.. Drawn(frame).Select(node => node.Source).OfType<Text>().Where(text => text.Spans is not null)
            .SelectMany(text => text.Spans!)
            .Where(run => run.Color is { } colour && Tones.Contains(colour))
            .Select(run => (run.Content, Tones.ToList().IndexOf(run.Color!.Value)))];

    /// <summary>How many dashes of a pointed range's outline are drawn in the tone of <paramref name="tone"/>: the small
    /// boxes filled with it.</summary>
    private static int Dashes(RealizeResult frame, int tone) =>
        Drawn(frame).Count(node => node.Source is Box { Style.Background: { } background } && background == Tones[tone]
            && node.Bounds.Width <= 4.5f && node.Bounds.Height <= 4.5f);

    /// <summary>Every outline drawn in a reference's tone on the grid, by tone.</summary>
    private static List<int> Outlines(RealizeResult frame) =>
        [.. Drawn(frame).Select(node => node.Source).OfType<Box>()
            .Where(box => box.Style.BorderColor is { } colour && Tones.Contains(colour) && box.Style.BorderWidth > 0)
            .Select(box => Tones.ToList().IndexOf((ColorToken)box.Style.BorderColor!))];

    [Fact]
    public void ThreeReferences_AreColouredInBothViews_AndOutlinedOnTheGrid()
    {
        var (host, sheet) = Open();
        Type(host, sheet, "=A1+B2:C3+$A$1");
        var frame = host.LastFrame!;

        var runs = TonedRuns(frame);
        runs.Where(run => run.Text is "A1" or "$A$1").Select(run => run.Tone).Should().OnlyContain(tone => tone == 0);
        runs.Where(run => run.Text == "B2:C3").Select(run => run.Tone).Should().OnlyContain(tone => tone == 1);
        runs.Count(run => run.Text == "B2:C3").Should().Be(2, "the cell's editor and the formula bar both colour it");
        Outlines(frame).Should().BeEquivalentTo([0, 1], "A1 once, whatever its anchors, and B2:C3");
        Tones[0].Light.Should().NotBe(PhotonTheme.Instance.TextPrimary.Light);

        // The same frame without a formula: the text in the cell's ink, nothing outlined.
        var (plainHost, plain) = Open();
        Type(plainHost, plain, "A1+B2:C3+$A$1");
        TonedRuns(plainHost.LastFrame!).Should().BeEmpty();
        Outlines(plainHost.LastFrame!).Should().BeEmpty();
    }

    [Fact]
    public void ThePointedRange_IsDashed_AndTheOthersSolid()
    {
        var (host, sheet) = Open(active: "B1");
        Type(host, sheet, "=A1+");
        sheet.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.HandleKey("ArrowDown", KeyModifiers.Shift, KeyboardConvention.Standard, null);
        sheet.Refresh();
        var frame = Frame(host);

        sheet.Entry.Document.Text.Should().Be("=A1+B2:B3");
        Dashes(frame, 1).Should().BeGreaterThan(10, "the pointed B2:B3 is dashed, in the second tone");
        Dashes(frame, 0).Should().Be(0);
        Outlines(frame).Should().Equal([0], "A1 is outlined solid, and B2:B3 is not outlined solid");
    }

    [Fact]
    public void APointedWholeColumn_BuildsTheDashesOfOneViewport()
    {
        var (host, sheet) = Open(rows: 1000, active: "C2");
        Type(host, sheet, "=");
        // The header of column A, in the grid under the bar.
        var grid = host.LastFrame!.SheetRegions.Single().Bounds;
        host.PressDown(grid.X + Spreadsheet.HeaderWidth + 48, grid.Y + 10);
        host.PressUp(grid.X + Spreadsheet.HeaderWidth + 48, grid.Y + 10);
        sheet.Refresh();
        var frame = Frame(host);

        sheet.Entry.Document.Text.Should().Be("=A:A");
        var dashes = Dashes(frame, 0);
        dashes.Should().BeGreaterThan(50, "the column's sides are dashed down the viewport");
        dashes.Should().BeLessThan(400, "and only down the viewport, never down a thousand rows (28 000 points of them)");
    }

    [Fact]
    public void Co_ListsTheNames_UnderTheCell_OverTheGrid()
    {
        var (host, sheet) = Open();
        Type(host, sheet, "=co");
        var frame = host.LastFrame!;

        var surface = Drawn(frame).Single(node => node.Source is SheetSurface);
        var offered = (SheetSurface)surface.Source!;
        offered.Options.Should().NotBeNull();
        offered.HighlightedOption.Should().Be(0);
        var rows = Drawn(frame).Where(node => node.Source is Pressable { Role: PressableRole.Option }).ToList();
        rows.Select(row => ((Pressable)row.Source!).Label).Should().StartWith(["CONCAT", "CONCATENATE", "COUNT"]);
        var editor = sheet.EditorBounds;
        rows[0].Bounds.Y.Should().BeGreaterThanOrEqualTo(surface.Bounds.Y + editor.Bottom - 0.5f, "the list stands under the cell");

        var (plainHost, plain) = Open();
        Type(plainHost, plain, "co");
        Drawn(plainHost.LastFrame!).Count(node => node.Source is Pressable { Role: PressableRole.Option }).Should().Be(0);
    }

    [Fact]
    public void TheHint_StandsUnderTheCell()
    {
        var (host, sheet) = Open();
        Type(host, sheet, "=SUM(1,");
        var frame = host.LastFrame!;

        var surface = Drawn(frame).Single(node => node.Source is SheetSurface);
        var notes = ((SheetSurface)surface.Source!).Notes;
        notes.Should().ContainSingle();
        notes[0].Top!.Value.Value.Should().BeGreaterThanOrEqualTo(sheet.EditorBounds.Bottom - 0.5f, "Excel stands its ScreenTip under the cell");
        Drawn(frame).Select(node => node.Source).OfType<Text>().Should()
            .Contain(text => text.PlainContent == "SUM(number1, [number2], ...)");
    }

    private static void TypeInTheBar(PhotonHost host, SheetController sheet, string text)
    {
        foreach (var character in text) sheet.FormulaBar.HandleText(character.ToString());
        sheet.Refresh();
        Frame(host);
    }

    [Fact]
    public void TheFormulaBarsList_OpensUnderTheBar_OutsideItsField_OverTheGrid()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=co");
        var frame = host.LastFrame!;

        var field = host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar);
        field.Role.Should().Be(SemanticRole.EditableComboBox);
        field.Expanded.Should().Be(true);
        var rows = frame.OverlayRoots.SelectMany(Descendants)
            .Where(node => node.Source is Pressable { Role: PressableRole.Option }).ToList();
        rows.Should().HaveCount(5, "the whole page of the list is drawn, outside the field's clip");
        var grid = frame.SheetRegions.Single().Bounds;
        rows.Should().OnlyContain(row => row.Bounds.Y >= field.Bounds.Bottom - 0.5f, "under the bar's field");
        rows.Should().Contain(row => grid.Contains(new Point(row.Bounds.X + 4, row.Bounds.Y + row.Bounds.Height / 2)),
            "over the grid");
        // Every row is pressable where it stands.
        foreach (var row in rows)
            frame.HitRegions.Should().Contain(hit => hit.Bounds.Contains(new Point(row.Bounds.X + 4, row.Bounds.Y + row.Bounds.Height / 2)));
    }

    [Fact]
    public void APressOnTheFormulaBarsList_WritesTheName_TheBarKeepingTheEntry()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=co");
        var selection = sheet.Selection;
        var row = host.LastFrame!.OverlayRoots.SelectMany(Descendants)
            .Single(node => node.Source is Pressable { Role: PressableRole.Option, Label: "COUNTA" });
        var grid = host.LastFrame!.SheetRegions.Single().Bounds;
        var at = new Point(row.Bounds.X + 4, row.Bounds.Y + row.Bounds.Height / 2);
        grid.Contains(at).Should().BeTrue("the row lies over a cell of the grid");

        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        sheet.Refresh();
        Frame(host);

        sheet.Entry.Document.Text.Should().Be("=COUNTA(");
        sheet.Editing.Should().BeTrue();
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
        sheet.Selection.Should().Be(selection, "the grid's selection has not moved");
    }

    /// <summary>The bar pressed, so it holds the window's keyboard, and <paramref name="text"/> typed through the host, as
    /// a window types it: the host's caret is then the bar's.</summary>
    private static void TypeThroughTheBar(PhotonHost host, SheetController sheet, string text)
    {
        var field = host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar).Bounds;
        host.PressDown(field.X + 10, field.Y + field.Height / 2);
        host.PressUp(field.X + 10, field.Y + field.Height / 2);
        Frame(host);
        foreach (var character in text) host.TextInput(character.ToString());
        sheet.Refresh();
        Frame(host);
    }

    /// <summary>The bar slides a long formula to keep its caret in view, and the list still stands under the word being
    /// completed, the distance slid taken off (#989).</summary>
    [Fact]
    public void TheFormulaBarsList_StandsUnderTheWord_WhenTheBarHasSlid()
    {
        var (host, sheet) = Open(barWidth: 300);
        TypeThroughTheBar(host, sheet, "=A1+A2+A3+A4+A5+A6+A7+A8+A9+A10+A11+A12+A13+A14+A15+A16+co");
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
        var frame = Frame(host);

        var field = host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar);
        var caret = host.CaretRect()!.Value;
        caret.X.Should().BeLessThan(field.Bounds.Right, "the bar slid its text to keep the caret in view");
        var rows = frame.OverlayRoots.SelectMany(Descendants)
            .Where(node => node.Source is Pressable { Role: PressableRole.Option }).ToList();
        rows.Should().NotBeEmpty();
        rows[0].Bounds.X.Should().BeLessThan(caret.X, "the list's labels stand under the word typed before the caret");
        rows[0].Bounds.X.Should().BeGreaterThan(caret.X - 80, "under the word typed, never where the text was before it slid");
    }

    /// <summary>The hint's left stands under the call it explains, not at the field's start (#989).</summary>
    [Fact]
    public void TheFormulaBarsHint_StandsUnderTheCallItExplains()
    {
        var (host, sheet) = Open();
        TypeThroughTheBar(host, sheet, "=A1+A2+A3+A4+A5+SUM(1,");
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
        var frame = Frame(host);

        var field = host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar);
        var caret = host.CaretRect()!.Value;
        var hint = frame.OverlayRoots.SelectMany(Descendants)
            .Single(node => node.Source is Text { PlainContent: "SUM(number1, [number2], ...)" });
        var call = sheet.FormulaBar.Grid.PointOf(0, "=A1+A2+A3+A4+A5+".Length).X;
        var start = field.Bounds.X + call;
        hint.Bounds.X.Should().BeGreaterThan(start - 20, "the hint's left stands under SUM, not at the field's start");
        hint.Bounds.X.Should().BeLessThan(caret.X, "and before the caret, where the call began");
    }

    /// <summary>Tab writing a function's name opens its hint under the bar too (#989).</summary>
    [Fact]
    public void TabInTheFormulaBar_OpensTheHint()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=co");
        sheet.FormulaBar.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.FormulaBar.HandleKey("Tab", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.Refresh();
        var frame = Frame(host);

        sheet.Entry.Document.Text.Should().Be("=CONCATENATE(");
        frame.OverlayRoots.SelectMany(Descendants).Select(node => node.Source).OfType<Text>().Should()
            .Contain(text => text.PlainContent!.StartsWith("CONCATENATE(text1"));
    }

    /// <summary>The live spec's sentence, with a list showing: the bar's list AND its hint stand under the bar, whatever the
    /// window above it, the hint not over the field where a bar at the top of the window has no room, and neither over the
    /// other (#989).</summary>
    [Fact]
    public void TheFormulaBarsHint_StandsUnderTheBar_WhileItsListShows()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=SUM(co");
        var frame = host.LastFrame!;

        var field = host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar);
        var rows = frame.OverlayRoots.SelectMany(Descendants)
            .Where(node => node.Source is Pressable { Role: PressableRole.Option }).ToList();
        rows.Should().NotBeEmpty("the list shows");
        var hint = frame.OverlayRoots.SelectMany(Descendants)
            .Where(node => node.Source is Text { PlainContent: { } text } && text.StartsWith("SUM(number1", StringComparison.Ordinal))
            .ToList();
        hint.Should().ContainSingle("the hint of SUM shows beside the list");

        hint[0].Bounds.Y.Should().BeGreaterThanOrEqualTo(field.Bounds.Bottom - 0.5f, "under the bar, as the spec says, where the window above it has no room");
        rows.Should().OnlyContain(row => row.Bounds.Y >= field.Bounds.Bottom - 0.5f);
        rows.Should().OnlyContain(row => row.Bounds.Intersect(hint[0].Bounds).IsEmpty, "neither stands over the other");
    }

    /// <summary>The window's own sequence, through the host: the bar holds the keyboard, a press on a cell moves it to the grid
    /// (the bar's blur), and the hint of the call being written stays while the press points into it (#989).</summary>
    [Fact]
    public void APressOnACell_FromTheFormulaBar_KeepsTheHint_ThroughTheHost()
    {
        var (host, sheet) = Open();
        TypeThroughTheBar(host, sheet, "=SUM(");
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue();
        var grid = host.LastFrame!.SheetRegions.Single().Bounds;

        // A cell clear of the hint, which stands over the first rows.
        host.PressDown(grid.X + Spreadsheet.HeaderWidth + 150, grid.Y + 300);
        host.PressUp(grid.X + Spreadsheet.HeaderWidth + 150, grid.Y + 300);
        sheet.Refresh();
        Frame(host);

        sheet.Entry.Document.Text.Should().StartWith("=SUM(").And.HaveLength(8, "the cell pressed is written into the call");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeTrue("the hint of the call stays");
        Drawn(host.LastFrame!).Select(node => node.Source).OfType<Text>().Should()
            .Contain(text => text.PlainContent == "SUM(number1, [number2], ...)");
    }

    /// <summary>The platform takes the keyboard from the bar (another app's window, the iPad's hide-keyboard key), or a press
    /// lands on something else: the hint of the call goes with the keyboard, as the cell's does, though a press on the grid
    /// would have pointed into the call. It stays only for the press that does (#989).</summary>
    [Fact]
    public void TheKeyboardLeavingTheBar_ClosesTheHint_ThroughTheHost()
    {
        var (host, sheet) = Open();
        TypeThroughTheBar(host, sheet, "=SUM(");
        const string hint = "SUM(number1, [number2], ...)";
        Drawn(host.LastFrame!).Select(node => node.Source).OfType<Text>().Should().Contain(text => text.PlainContent == hint);

        host.EndEditing();
        sheet.Refresh();
        Frame(host);

        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse();
        Drawn(host.LastFrame!).Select(node => node.Source).OfType<Text>().Should().NotContain(text => text.PlainContent == hint);
        sheet.Editing.Should().BeTrue("the entry stays open, as Excel keeps it while another window has the keyboard");
    }

    /// <summary>A page's field takes the keyboard from the bar, which closes the hint of the call, and a press on a cell then
    /// points a reference into the call: the hint stays closed, as it does from the cell's view (#989).</summary>
    [Fact]
    public void APressOnACell_AfterTheKeyboardWentElsewhere_DoesNotBringTheHintBack_ThroughTheHost()
    {
        var (host, sheet) = Open();
        TypeThroughTheBar(host, sheet, "=SUM(");
        host.EndEditing();
        sheet.Refresh();
        Frame(host);
        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse();
        var grid = host.LastFrame!.SheetRegions.Single().Bounds;

        host.PressDown(grid.X + Spreadsheet.HeaderWidth + 150, grid.Y + 300);
        host.PressUp(grid.X + Spreadsheet.HeaderWidth + 150, grid.Y + 300);
        sheet.Refresh();
        Frame(host);

        sheet.Entry.Document.Text.Should().StartWith("=SUM(").And.HaveLength(8, "the cell pressed is written into the call");
        sheet.Entry.SignatureHelp.IsOpen.Should().BeFalse("the press did not take the keyboard from the bar");
        Drawn(host.LastFrame!).Select(node => node.Source).OfType<Text>().Should()
            .NotContain(text => text.PlainContent == "SUM(number1, [number2], ...)");
    }

    /// <summary>The hint stands over the grid, and a press on its text is the hint's: it reaches no cell, whose press
    /// would point it into the formula (<c>=SUM(B2</c>) or, with a list showing and no row under the press, commit it. The
    /// web's panel is an element that takes the press and the pointer; Photon's is a layer of boxes, and only a control
    /// in it registers (#989).</summary>
    [Fact]
    public void APressOnTheFormulaBarsHint_IsTheHints_NotTheGrids()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=SUM(");
        var frame = host.LastFrame!;
        var grid = frame.SheetRegions.Single().Bounds;
        var hint = frame.OverlayRoots.SelectMany(Descendants)
            .Single(node => node.Source is Text { PlainContent: "SUM(number1, [number2], ...)" });
        var at = new Point(hint.Bounds.X + hint.Bounds.Width / 2, hint.Bounds.Y + hint.Bounds.Height / 2);
        grid.Contains(at).Should().BeTrue("the hint stands over a cell of the grid");
        var selection = sheet.Selection;
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);

        // Where the grid says something else than the arrow under the hint (a header's resize grip), the hint's pointer is
        // the arrow: found on the same grid with nothing over it.
        var (barePointer, _) = Open();
        var grip = Enumerable.Range((int)hint.Bounds.X, (int)hint.Bounds.Width)
            .SelectMany(x => Enumerable.Range((int)hint.Bounds.Y, (int)hint.Bounds.Height).Select(y => new Point(x, y)))
            .Where(point => barePointer.CursorAt(point.X, point.Y) != CursorShape.Default).Cast<Point?>().FirstOrDefault();
        grip.Should().NotBeNull("the grid answers something else than the arrow somewhere under the hint");
        host.CursorAt(grip!.Value.X, grip.Value.Y).Should().Be(CursorShape.Default, "over the hint the pointer is the hint's, not the grid's");
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        sheet.Refresh();
        Frame(host);

        sheet.Entry.Document.Text.Should().Be("=SUM(", "no cell was pointed into the formula");
        sheet.Editing.Should().BeTrue();
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
        sheet.Selection.Should().Be(selection);

        // The same press with no hint over the cell: the grid points it, so the press above is not a cell that cannot.
        var (bareHost, bare) = Open();
        TypeInTheBar(bareHost, bare, "=SUM(");
        var bareFrame = bareHost.LastFrame!;
        bareFrame.OverlayRoots.SelectMany(Descendants).Single(node => node.Source is Text { PlainContent: "SUM(number1, [number2], ...)" });
        bareHost.PressDown(at.X, at.Y + 400);
        bareHost.PressUp(at.X, at.Y + 400);
        bare.Refresh();
        bare.Entry.Document.Text.Should().NotBe("=SUM(", "a press on a cell, where no hint stands, points it");
    }

    /// <summary>The list's padding, where no row is, is the list's as its rows are: a press there is not the grid's, whose
    /// press would commit the half-typed name (#989).</summary>
    [Fact]
    public void APressOnTheFormulaBarsList_AwayFromARow_IsTheListsAndCommitsNothing()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=co");
        var frame = host.LastFrame!;
        var grid = frame.SheetRegions.Single().Bounds;
        var overlay = frame.OverlayRoots.SelectMany(Descendants).ToList();
        var rows = overlay.Where(node => node.Source is Pressable { Role: PressableRole.Option }).ToList();
        // Right of every row, where the list's scrollbar column stands, inside the list's own box.
        var at = new Point(rows[0].Bounds.Right + 3, rows[0].Bounds.Y + rows[0].Bounds.Height / 2);
        overlay.Should().Contain(node => node.Source is Box && node.Bounds.Contains(at) && node.Bounds.Width < grid.Width / 2,
            "the point is inside the list's box");
        rows.Should().OnlyContain(row => !row.Bounds.Contains(at), "no row stands there");
        grid.Contains(at).Should().BeTrue();

        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        sheet.Refresh();
        Frame(host);

        sheet.Entry.Document.Text.Should().Be("=co", "the half-typed name is not committed by a press on the list");
        sheet.Editing.Should().BeTrue();
        sheet.EntryView.Should().Be(SheetEntryView.FormulaBar);
    }

    [Fact]
    public void TheFormulaBarsHint_StandsUnderTheBar_OutsideItsField()
    {
        var (host, sheet) = Open();
        TypeInTheBar(host, sheet, "=SUM(1,");
        var frame = host.LastFrame!;

        var field = host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar);
        var hint = frame.OverlayRoots.SelectMany(Descendants)
            .Where(node => node.Source is Text { PlainContent: "SUM(number1, [number2], ...)" }).ToList();
        hint.Should().ContainSingle();
        hint[0].Bounds.Y.Should().BeGreaterThanOrEqualTo(field.Bounds.Bottom - 0.5f);
    }
}
