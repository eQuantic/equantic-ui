using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The field guide (<c>samples/DefaultUIDashboard/Screens/FieldGuide.cs</c>, #1558) read on Photon at the offsets the browser
/// reads it at, against the SAME table: <c>tests/e2e/fixtures/field-guide-collapse.json</c>, written once. The browser holds
/// the web to it in <c>tests/e2e/tests/field-guide-collapse.spec.ts</c>, in chromium and in firefox, so a number that is right
/// on one target and not on the other fails one side, and a number changed in the file fails both. Without it two suites
/// would each hold numbers written by someone who read the arithmetic, and agree by having read it the same way.
/// <para>
/// Every top is from the top of the scroll view, the viewport's start. What is read is the render tree's own: the bar is the
/// header that collapses, the toolbar the header nested in it, a section's header the header holding the family's name, and
/// the draw commands for what only the frame knows, the title's scale (the matrix of the bars a text draws in a test with no
/// text service) and the background's opacity (the layer opened over the cover). The three modes of the flexible space are
/// read on a bar of the same arithmetic, since the screen draws the default.
/// </para>
/// </summary>
public class TheFieldGuideCollapseTableTests
{
    private const float Width = 900f;
    private const float Height = 700f;
    private const float Tolerance = 0.01f;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "field-guide-collapse.json"));
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.Clone();
    }

    public static TheoryData<float> Offsets() =>
        [.. Table.GetProperty("offsets").EnumerateArray().Select(row => row.GetProperty("offset").GetSingle())];

    private static JsonElement RowAt(float offset) =>
        Table.GetProperty("offsets").EnumerateArray().Single(row => row.GetProperty("offset").GetSingle() == offset);

    // ---- the frame ------------------------------------------------------------------------------

    /// <summary>The guide in its host, scrolled to <paramref name="offset"/> and drawn: the tree and the commands of that frame.</summary>
    private static (LayoutNode Root, DrawCommand[] Commands, Rect View) Draw(float offset)
    {
        var host = new PhotonHost(new FieldGuide(), Theme, TestSettings.Light, Width, Height) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        // The realized frame reports the true viewport, and the windows build against it.
        host.RenderFrame(new DisplayListBuilder(), 16);
        if (offset > 0)
        {
            host.ScrollBy(300, 200, 0, offset);
            host.RenderFrame(new DisplayListBuilder(), 32);
            host.RenderFrame(new DisplayListBuilder(), 48);
        }

        var builder = new DisplayListBuilder();
        var frame = host.RenderFrame(builder, 64);
        return (frame.Root, builder.Build().Commands.ToArray(), host.LastFrame!.ScrollRegions.Single().Bounds);
    }

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node)
    {
        foreach (var child in node.Children)
        {
            yield return child;
            foreach (var below in Descendants(child)) yield return below;
        }
    }

    private static string? FirstTextOf(LayoutNode node) =>
        Descendants(node).Select(below => below.Source).OfType<Text>().Select(text => text.Content).FirstOrDefault();

    /// <summary>The bar: the outermost header that collapses, the one that publishes a fraction.</summary>
    private static LayoutNode BarOf(LayoutNode root) =>
        Descendants(root).First(node => node.Source is Pinned && node.CollapseFraction is not null);

    /// <summary>The toolbar: the header nested in the bar, which collapses nothing itself.</summary>
    private static LayoutNode ToolbarOf(LayoutNode bar) => Descendants(bar).First(node => node.Source is Pinned);

    /// <summary>A section's header: the pinned node of a family, by the name it holds.</summary>
    private static LayoutNode? HeaderOf(LayoutNode root, string family) =>
        Descendants(root).FirstOrDefault(node => node.Source is Pinned && node.CollapseFraction is null && FirstTextOf(node) == family);

    /// <summary>The scale the title is drawn at: the matrix of the bars its text draws, found inside the text's own bounds.</summary>
    private static float TitleScaleOf(LayoutNode bar, DrawCommand[] commands)
    {
        var title = Descendants(bar).Single(node => node.Source is Text text && text.Content == FieldGuide.Title).Bounds;
        const float slack = 0.5f;
        var drawn = commands.Where(c => c.Kind == DrawCommandKind.FillRRect
            && c.Shape.Rect.X >= title.X - slack && c.Shape.Rect.Right <= title.Right + slack
            && c.Shape.Rect.Y >= title.Y - slack && c.Shape.Rect.Bottom <= title.Bottom + slack).ToList();
        drawn.Should().NotBeEmpty("the title's text draws");
        drawn.Select(c => c.Transform.M11).Distinct().Should().ContainSingle("a title is scaled as one");
        return drawn[0].Transform.M11;
    }

    /// <summary>The opacity the cover is drawn at: the layer opened over the fill that covers the bar, or 1 where there is none
    /// (a box at full opacity opens no layer).</summary>
    private static float BackgroundOpacityOf(LayoutNode bar, DrawCommand[] commands)
    {
        for (var i = 0; i < commands.Length - 1; i++)
        {
            if (commands[i].Kind != DrawCommandKind.BeginLayer) continue;
            var next = commands[i + 1];
            if (next.Kind == DrawCommandKind.FillRRect
                && MathF.Abs(next.Shape.Rect.Y - bar.Bounds.Y) < Tolerance && MathF.Abs(next.Shape.Rect.Height - bar.Bounds.Height) < Tolerance)
                return commands[i].StrokeWidth;
        }

        return 1f;
    }

    // ---- the table, on Photon ----------------------------------------------------------------------

    [Fact]
    public void TheTable_SaysTheScreensOwnConstants()
    {
        var toolbar = Theme.Navigation?.AppBarHeight ?? 56;

        Table.GetProperty("barHeight").GetSingle().Should().Be(FieldGuide.ExpandedHeight);
        Table.GetProperty("toolbarHeight").GetSingle().Should().Be(toolbar);
        Table.GetProperty("collapseExtent").GetSingle().Should().Be(FieldGuide.ExpandedHeight - toolbar);
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void OnPhoton_TheBarAndTheToolbar_AreWhereTheBrowserHasThem(float offset)
    {
        var row = RowAt(offset);
        var (root, _, view) = Draw(offset);
        var bar = BarOf(root);
        var toolbar = ToolbarOf(bar);

        (bar.Bounds.Y - view.Y).Should().BeApproximately(row.GetProperty("barTop").GetSingle(), Tolerance, "the bar's top");
        bar.Bounds.Height.Should().BeApproximately(Table.GetProperty("barHeight").GetSingle(), Tolerance);
        bar.Bounds.Width.Should().BeApproximately(view.Width, Tolerance);
        (toolbar.Bounds.Y - view.Y).Should().BeApproximately(row.GetProperty("toolbarTop").GetSingle(), Tolerance, "the toolbar stays at the viewport's start");
        toolbar.Bounds.Height.Should().BeApproximately(Table.GetProperty("toolbarHeight").GetSingle(), Tolerance);
        bar.CollapseFraction.Should().BeApproximately(row.GetProperty("fraction").GetSingle(), 1e-4f, "the fraction the bar publishes");
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void OnPhoton_ASectionsHeader_IsWhereTheBrowserHasIt(float offset)
    {
        var pinned = RowAt(offset).GetProperty("pinned");
        var (root, _, view) = Draw(offset);

        var header = HeaderOf(root, pinned.GetProperty("family").GetString()!);

        header.Should().NotBeNull("the header the table says is pinned is built");
        (header!.Bounds.Y - view.Y).Should().BeApproximately(pinned.GetProperty("top").GetSingle(), Tolerance);
    }

    [Fact]
    public void OnPhoton_ASectionsHeader_IsPushedOffByTheNextOne_AtItsSectionsEnd()
    {
        var pushed = Table.GetProperty("pushedOff");
        var (root, _, view) = Draw(pushed.GetProperty("offset").GetSingle());

        var header = HeaderOf(root, pushed.GetProperty("header").GetProperty("family").GetString()!)!;
        var next = HeaderOf(root, pushed.GetProperty("next").GetProperty("family").GetString()!)!;

        (header.Bounds.Y - view.Y).Should().BeApproximately(pushed.GetProperty("header").GetProperty("top").GetSingle(), Tolerance);
        (next.Bounds.Y - view.Y).Should().BeApproximately(pushed.GetProperty("next").GetProperty("top").GetSingle(), Tolerance);
        (next.Bounds.Y - header.Bounds.Y).Should().BeApproximately(header.Bounds.Height, Tolerance, "the next header is right under the one it pushes");
    }

    [Theory]
    [MemberData(nameof(Offsets))]
    public void OnPhoton_TheTitleAndTheBackground_ReadTheNumbersTheBrowserDoes(float offset)
    {
        var row = RowAt(offset);
        var (root, commands, _) = Draw(offset);
        var bar = BarOf(root);

        TitleScaleOf(bar, commands).Should().BeApproximately(row.GetProperty("titleScale").GetSingle(), 1e-3f, "the title's scale");
        BackgroundOpacityOf(bar, commands).Should().BeApproximately(row.GetProperty("backgroundOpacity").GetSingle(), 1e-3f, "the cover's opacity");
    }

    // ---- the background, by mode -------------------------------------------------------------------

    private static readonly Color Cover = Color.FromRgb(0x12, 0x34, 0x56);

    /// <summary>Where a fully collapsed bar draws the cover of its flexible space under <paramref name="mode"/>, from the
    /// viewport's start: the fill's top under the matrix its collapsed look blends to.</summary>
    private static float CoverTopUnder(CollapseMode mode)
    {
        var bar = new SliverAppBar("Field guide", null, null,
            new FlexibleSpaceBar(new Box(new BoxStyle
            {
                Width = SizeValue.Fill, Height = SizeValue.Fill, Background = new ColorToken(Cover),
            }), mode),
            expandedHeight: FieldGuide.ExpandedHeight, pinned: true);
        var host = new PhotonHost(
            new CustomScrollView(
            [
                bar,
                new SliverList(100, i => new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(50) }, new Text($"Item {i}")),
                    itemExtent: 50),
            ],
                height: SizeValue.Fixed(FieldGuide.ViewHeight)),
            Theme, TestSettings.Light, 600, FieldGuide.ViewHeight)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.ScrollBy(300, 200, 0, Table.GetProperty("offsets").EnumerateArray().Last().GetProperty("offset").GetSingle());
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 32);
        var fill = builder.Build().Commands.ToArray().Single(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Cover);
        var view = host.LastFrame!.ScrollRegions.Single().Bounds;
        return fill.Transform.Transform(new Point(fill.Shape.Rect.X, fill.Shape.Rect.Y)).Y - view.Y;
    }

    [Theory]
    [InlineData(CollapseMode.Pin, "pin")]
    [InlineData(CollapseMode.Parallax, "parallax")]
    [InlineData(CollapseMode.None, "none")]
    public void OnPhoton_TheBackground_IsDrawnWhereTheTableHasItForTheMode(CollapseMode mode, string name)
    {
        CoverTopUnder(mode).Should().BeApproximately(
            Table.GetProperty("collapsedBackgroundTop").GetProperty(name).GetSingle(), Tolerance);
    }
}
