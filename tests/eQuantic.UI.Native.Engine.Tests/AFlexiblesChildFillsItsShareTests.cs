using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.Console;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <c>Flexible</c>'s share is a slot its child fills on both axes unless the child states a size (#2590), and the slot
/// is the same on the web and on Photon. The web gave the child the width alone: a pane in a column's share was as tall
/// as its content, with the rest of the share empty under it, where Photon stretched it.
/// <para>
/// The cases are the dashboard's own <see cref="SharesScreen"/>, compiled in, and what each measures is written ONCE, in
/// <c>tests/e2e/fixtures/flexible-shares.json</c>, which the browser is held to over the same page in
/// <c>tests/e2e/tests/flexible-shares.spec.ts</c>.
/// </para>
/// </summary>
public class AFlexiblesChildFillsItsShareTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "flexible-shares.json"));
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("cases").Clone();
    }

    public static TheoryData<string> Cases() => [.. SharesScreen.Cases];

    /// <summary>The painted boxes of a case, each as left, top, width and height from the frame's corner.</summary>
    private static string[] Painted(string name)
    {
        var host = new PhotonHost(new SharesScreen(), Theme, TestSettings.Light, 900, 4000);
        host.RenderFrame(new DisplayListBuilder());
        var root = host.RenderFrame(new DisplayListBuilder(), 16).Root;
        var frames = Descendants(root).Where(node => node.Source is Box box
            && box.Style.Width == (SizeValue)SharesScreen.FrameWidth && box.Style.Height == (SizeValue)SharesScreen.FrameHeight).ToList();
        frames.Should().HaveCount(SharesScreen.Cases.Length, "each case is one frame");

        var frame = frames[Array.IndexOf(SharesScreen.Cases, name)];
        return [.. Outermost(frame).Select(node => FormattableString.Invariant(
            $"{node.Bounds.X - frame.Bounds.X:0.#} {node.Bounds.Y - frame.Bounds.Y:0.#} {node.Bounds.Width:0.#} {node.Bounds.Height:0.#}"))];
    }

    private static bool IsPainted(LayoutNode node) => node.Source is Box box && box.Style.Background == Theme.TextPrimary;

    private static IEnumerable<LayoutNode> Outermost(LayoutNode node) =>
        node.Children.SelectMany(child => IsPainted(child) ? [child] : Outermost(child));

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node) =>
        node.Children.SelectMany(child => Descendants(child).Prepend(child));

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheChild_IsWhereTheTableSaysItIs(string name)
    {
        var expected = Table.GetProperty(name).EnumerateArray().Select(box => box.GetString()!).ToArray();

        Painted(name).Should().Equal(expected, $"{name}: left, top, width and height in a frame of 240 by 160");
    }

    /// <summary>
    /// A button in a share is as large as the fixed child it holds, whatever stands between the two and takes its child's
    /// size: around a subtree's theme it took presses over the whole share here, and on the child alone on the web.
    /// </summary>
    [Theory]
    [InlineData("nothing")]
    [InlineData("a theme")]
    [InlineData("a direction")]
    [InlineData("a wrapper")]
    [InlineData("an anchor")]
    public void APressable_IsAsLargeAsTheFixedChildItHolds(string between)
    {
        var box = new Box(new BoxStyle { Width = 60, Height = 24 });
        VisualNode held = between switch
        {
            "a theme" => new eQuantic.UI.Primitives.Theme(Theme, box),
            "a direction" => new Directionality(TextDirection.RightToLeft, box),
            "a wrapper" => new Group(box),
            "an anchor" => new Anchored(box, new Text("panel")),
            _ => box,
        };
        foreach (FlexNode line in new FlexNode[] { new Row(gap: 0, width: 240, height: 160), new Column(gap: 0,
            width: 240,
            height: 160) })
        {
            line.Add(new Flexible(new Pressable(held, () => { })));

            var pressable = LayoutEngine.Layout(line, 400, 400, new LayoutContext(Theme, ApproximateTextMeasurer.Instance)).Children[0].Children[0];

            pressable.Source.Should().BeOfType<Pressable>();
            (pressable.Bounds.Width, pressable.Bounds.Height).Should().Be((60f, 24f), $"in a {line.GetType().Name} of 240 by 160");
        }
    }

    /// <summary>
    /// An image fills each axis it was given a fill on and its aspect decides the other (#682): in a share of 240 by 160 a
    /// button around one is as wide as the share and as tall as the picture, and never the whole share.
    /// </summary>
    [Theory]
    [InlineData(false, false, 60, 30)]
    [InlineData(true, false, 240, 30)]
    [InlineData(false, true, 60, 160)]
    [InlineData(true, true, 240, 160)]
    public void APressable_AroundAnImage_KeepsTheAxisTheImageKeeps(bool fillsWidth, bool fillsHeight, float width, float height)
    {
        foreach (FlexNode line in new FlexNode[] { new Row(gap: 0, width: 240, height: 160), new Column(gap: 0,
            width: 240,
            height: 160) })
        {
            var image = new Image("/a.png", fillsWidth ? SizeValue.Fill : 60, fillsHeight ? SizeValue.Fill : 30, aspectRatio: 2);
            line.Add(new Flexible(new Pressable(image, () => { })));

            var pressable = LayoutEngine.Layout(line, 400, 400, new LayoutContext(Theme, ApproximateTextMeasurer.Instance)).Children[0].Children[0];

            (pressable.Bounds.Width, pressable.Bounds.Height).Should().Be((width, height), $"in a {line.GetType().Name} of 240 by 160");
            (pressable.Children[0].Bounds.Width, pressable.Children[0].Bounds.Height).Should().Be((width, height), "the picture fills it");
        }
    }

    [Fact]
    public void AnImageAsWideAsItsShare_IsAsTallAsItsAspect()
    {
        var line = new Row(gap: 0, width: 240, height: 160);
        line.Add(new Flexible(new Image("/a.png", SizeValue.Fill, aspectRatio: 2)));

        var image = LayoutEngine.Layout(line, 400, 400, new LayoutContext(Theme, ApproximateTextMeasurer.Instance)).Children[0].Children[0];

        (image.Bounds.Width, image.Bounds.Height).Should().Be((240f, 120f));
    }

    [Fact]
    public void TheTable_HoldsEachCaseOnce() =>
        Table.EnumerateObject().Select(entry => entry.Name).Should().Equal(SharesScreen.Cases);
}
