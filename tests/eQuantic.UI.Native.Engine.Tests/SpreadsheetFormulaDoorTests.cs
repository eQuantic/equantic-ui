using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;
using LayoutNode = eQuantic.UI.Native.Framework.LayoutNode;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula written with help through Photon's text door (#989, 7d, task 3.8): the keys, the presses, the text and
/// the composition a window reports reach a sheet holding the REAL <see cref="FormulaCalculator"/> through the host,
/// and what the controller then holds is what the frame draws. Point mode by an arrow and by a press, F4 and ⌘T, a name
/// completed with Tab and its hint, and a composition inside a formula's text. The engine's own tests drive the
/// controller directly (<see cref="SheetFormulaEditingTests"/>); these prove the door carries each of them there.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class SpreadsheetFormulaDoorTests : IDisposable
{
    // The sessions answer on the UI thread: with none, at once. And the scenarios are en-US's (a comma separates a
    // call's arguments) whatever culture the machine running them reads.
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

    public SpreadsheetFormulaDoorTests()
    {
        UiDispatcher.Current = null;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
    }

    public void Dispose()
    {
        UiDispatcher.Current = _outer;
        CultureInfo.CurrentCulture = _culture;
    }

    private static readonly IReadOnlyList<ColorToken> Tones = SheetTheme.ReferencesOf(PhotonTheme.Instance);

    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static float _clock = 100;

    /// <summary>A sheet with the formula calculator in a host, <paramref name="active"/> pressed, so the sheet holds
    /// the keyboard as a window's would.</summary>
    private static (PhotonHost Host, SheetController Sheet) Open(string active,
        KeyboardConvention convention = KeyboardConvention.Standard)
    {
        var sheet = new SheetController(40, 12, new FormulaCalculator());
        sheet.Entry.SignatureHelp.Delay = TimeSpan.Zero;
        var host = new PhotonHost(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill },
            PhotonTheme.Instance, TestSettings.Light, 900, 600)
        {
            SmoothScroll = false,
            KeyboardConvention = convention,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        Press(host, sheet, active);
        return (host, sheet);
    }

    /// <summary>The middle of a sheet's cell, through the component's own headers and its border.</summary>
    private static (float X, float Y) Center(SheetController sheet, string a1)
    {
        var cell = At(a1);
        var grid = sheet.Grid;
        return (1 + grid.HeaderWidth + cell.Col * 96f + 48f, 1 + grid.HeaderHeight + cell.Row * 28f + 14f);
    }

    private static void Press(PhotonHost host, SheetController sheet, string a1, KeyModifiers modifiers = KeyModifiers.None)
    {
        var (x, y) = Center(sheet, a1);
        host.PressDown(x, y, modifiers: modifiers);
        host.PressUp(x, y);
        Frame(host);
    }

    private static RealizeResult Frame(PhotonHost host)
    {
        _clock += 50;
        host.RenderFrame(new DisplayListBuilder(), _clock);
        // The sessions answer on the UI thread: a second frame draws what they answered.
        _clock += 50;
        return host.RenderFrame(new DisplayListBuilder(), _clock);
    }

    private static void Type(PhotonHost host, string text)
    {
        foreach (var character in text) host.TextInput(character.ToString());
        Frame(host);
    }

    private static void Key(PhotonHost host, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.KeyDown(key, modifiers);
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

    /// <summary>Every run of the cell's editor, its text and the index of its reference tone, -1 for one in no tone.</summary>
    private static List<(string Text, int Tone)> Runs(RealizeResult frame) =>
        [.. Drawn(frame).Select(node => node.Source).OfType<Text>().Where(text => text.Spans is not null)
            .SelectMany(text => text.Spans!)
            .Select(run => (run.Content, run.Color is { } colour ? Tones.ToList().IndexOf(colour) : -1))];

    [Fact]
    public void AnArrow_PointsAReference_AndShiftStretchesIt()
    {
        var (host, sheet) = Open("D5");
        Type(host, "=");

        Key(host, "ArrowDown");
        sheet.Entry.Document.Text.Should().Be("=D6");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        Key(host, "ArrowDown", KeyModifiers.Shift);
        sheet.Entry.Document.Text.Should().Be("=D6:D7");

        sheet.Pointed.Should().Be(new SheetRange(At("D6"), At("D7")));
        Runs(host.LastFrame!).Should().Contain(("D6:D7", 0), "the pointed reference is drawn in its tone");
        Key(host, "Enter");
        sheet.Document.GetCell(At("D5")).Should().Be("=D6:D7");
    }

    [Fact]
    public void APress_PointsTheCell_AndEnterCommitsIntoTheEditedOne()
    {
        var (host, sheet) = Open("D5");
        Type(host, "=1+");

        Press(host, sheet, "B3");

        sheet.Entry.Document.Text.Should().Be("=1+B3");
        sheet.EditMode.Should().Be(SheetEditMode.Point);
        sheet.Editing.Should().BeTrue("a press on a cell while pointing writes it and commits nothing");
        Key(host, "Enter");
        sheet.Document.GetCell(At("D5")).Should().Be("=1+B3");
    }

    [Fact]
    public void F4_CyclesTheReference_ThroughTheHost()
    {
        var (host, sheet) = Open("D5");
        Type(host, "=A1");

        Key(host, "F4");
        sheet.Entry.Document.Text.Should().Be("=$A$1");
        Key(host, "F4");
        sheet.Entry.Document.Text.Should().Be("=A$1");
    }

    [Fact]
    public void CommandT_CyclesTheReference_OnAnAppleKeyboard()
    {
        var (host, sheet) = Open("D5", KeyboardConvention.Apple);
        Type(host, "=A1");

        Key(host, "t", KeyModifiers.Command);

        sheet.Entry.Document.Text.Should().Be("=$A$1");
    }

    [Fact]
    public void Tab_WritesTheName_AndItsHintIsDrawn()
    {
        var (host, sheet) = Open("D5");
        Type(host, "=conc");
        Drawn(host.LastFrame!).Count(node => node.Source is Pressable { Role: PressableRole.Option })
            .Should().BeGreaterThan(0, "the list is drawn over the grid");

        Key(host, "ArrowDown");
        Key(host, "Tab");

        sheet.Entry.Document.Text.Should().Be("=CONCATENATE(");
        sheet.Editing.Should().BeTrue();
        var frame = host.LastFrame!;
        Drawn(frame).Count(node => node.Source is Pressable { Role: PressableRole.Option }).Should().Be(0);
        Drawn(frame).Select(node => node.Source).OfType<Text>().Should()
            .Contain(text => text.PlainContent!.StartsWith("CONCATENATE(text1"), "Tab writing the name opens its hint");
    }

    [Fact]
    public void TheHint_FollowsTheArgument_ThroughTheHost()
    {
        var (host, sheet) = Open("D5");
        Type(host, "=SUM(1,");

        sheet.Entry.SignatureHelp.ActiveParameter.Should().Be(1);
        Drawn(host.LastFrame!).Select(node => node.Source).OfType<Text>().Should()
            .Contain(text => text.PlainContent == "SUM(number1, [number2], ...)");
    }

    [Fact]
    public void ACompositionInsideAFormulasText_LeavesTheReferenceInItsTone()
    {
        var (host, sheet) = Open("A2");
        Type(host, "=");
        Key(host, "ArrowRight");
        sheet.Entry.Document.Text.Should().Be("=B2");
        Type(host, "&\"");

        host.SetMarkedText("あ").Should().BeTrue();
        Frame(host);
        host.CommitText("あ").Should().BeTrue();
        Type(host, "\"");

        sheet.Entry.Document.Text.Should().Be("=B2&\"あ\"");
        sheet.EditMode.Should().Be(SheetEditMode.Enter);
        var runs = Runs(host.LastFrame!);
        runs.Should().Contain(("B2", 0), "B2 keeps the first tone");
        runs.Where(run => run.Text.Contains('あ')).Should().NotBeEmpty()
            .And.OnlyContain(run => run.Tone == -1, "the text is in the cell's ink, no reference's tone");
    }
}
