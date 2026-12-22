using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A floating <see cref="Pinned"/> is the fixed header. The web lowers it as <c>position: fixed</c>, its
/// <c>Offset</c> from the window's top, <c>left: 0</c> and <c>right: 0</c>: it spans the window, takes no room in its
/// parent and no gap there, and stays where it is while the content scrolls under it. Measured in Chrome with the
/// tree below in a window 500 wide: the header at (0, 8, 500, 40), scrolled or not, the first row at 0 and the second
/// at 70. Photon laid it out in its column like any child, a gap below it, and pinned it like a sticky header once the
/// rows scrolled past it (#2161).
/// </summary>
public class AFloatingPinnedTakesNoRoomTests
{
    private static readonly ColorToken Header = new(Color.FromRgb(0xC0, 0x30, 0x30));
    private static readonly ColorToken Row = new(Color.FromRgb(0xE0, 0xE4, 0xE8));

    /// <summary>A 300 by 200 window, and in it a scroll view 200 wide on a column with a gap of 10: a floating header
    /// 40 tall at 8 from the window's top, then eight rows 60 tall, scrolled to <paramref name="offset"/>. Every press
    /// is logged by what took it.</summary>
    private static PhotonHost Host(List<string> pressed, float offset)
    {
        var content = new Column(gap: 10) { Width = SizeValue.Fill };
        content.Add(new Pinned(new Pressable(Fill(40, Header), () => pressed.Add("header")), offset: 8) { Float = true });
        for (var i = 0; i < 8; i++)
        {
            var row = i;
            content.Add(new Pressable(Fill(60, Row), () => pressed.Add($"row {row}")));
        }

        var scroll = new ScrollView(content) { Width = 200, Height = 200, Offset = offset };
        return new PhotonHost(scroll, PhotonTheme.Instance, TestSettings.Light, 300, 200) { SmoothScroll = false };
    }

    private static Box Fill(float height, ColorToken color) =>
        new(new BoxStyle { Width = SizeValue.Fill, Height = height, Background = color });

    /// <summary>The colour of the last fill drawn over the window point (<paramref name="x"/>, <paramref name="y"/>),
    /// inside the clip it was drawn under: what the eye sees there.</summary>
    private static Color? TopFillAt(PhotonHost host, float x, float y)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        Color? top = null;
        foreach (var command in builder.Build().Commands)
        {
            if (command.Kind != DrawCommandKind.FillRRect) continue;
            var bounds = command.Transform.TransformBounds(command.Shape.Rect);
            if (command.Clip is { } clip && !Contains(clip.Rect, x, y)) continue;
            if (Contains(bounds, x, y)) top = command.Paint.Color;
        }

        return top;
    }

    private static bool Contains(Rect rect, float x, float y) =>
        x >= rect.Left && x < rect.Right && y >= rect.Top && y < rect.Bottom;

    [Fact]
    public void AtRest_TheHeaderSpansTheWindowAtItsOffset_AndTheRowsStartWhereItWouldHave()
    {
        var frame = Host([], offset: 0).RenderFrame(new DisplayListBuilder());
        var column = frame.Root.Children[0];

        column.Children[0].Bounds.Should().Be(new Rect(0, 8, 300, 40),
            "a fixed header stands at its offset from the window's top and spans the window, as the web's does");
        column.Children[1].Bounds.Y.Should().Be(0, "the header takes no room in its column");
        column.Children[2].Bounds.Y.Should().Be(70, "and no gap: the second row is one row and one gap below the first");
    }

    [Fact]
    public void Scrolled_TheHeaderStaysWhereItIs_AndTheRowsMoveUnderIt()
    {
        var frame = Host([], offset: 100).RenderFrame(new DisplayListBuilder());
        var column = frame.Root.Children[0];

        column.Children[0].Bounds.Should().Be(new Rect(0, 8, 300, 40), "a fixed header does not scroll");
        column.Children[1].Bounds.Y.Should().Be(-100);
        column.Children[2].Bounds.Y.Should().Be(-30);
    }

    [Fact]
    public void Scrolled_TheHeaderIsDrawnAndPressedOverTheRows_AndPastTheScrollViewsEdge()
    {
        var pressed = new List<string>();
        var host = Host(pressed, offset: 100);

        TopFillAt(host, 100, 20).Should().Be(Header.Light, "the header is above the rows that scroll under it");
        TopFillAt(host, 250, 20).Should().Be(Header.Light,
            "past the scroll view's edge too: a fixed element is not clipped by the scroller it is written in");
        host.Tap(100, 20).Should().BeTrue();
        host.Tap(250, 20).Should().BeTrue();
        pressed.Should().Equal(["header", "header"]);

        pressed.Clear();
        host.Tap(100, 60).Should().BeTrue();
        pressed.Should().Equal(["row 2"], "below the header the row is pressed (row 2 lies at 40 to 100)");
    }

    /// <summary>A header a component builds: the line asks of what the component built, as it asks a Spacer's.</summary>
    private sealed class Bar(List<string> pressed) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Pinned(new Pressable(Fill(40, Header), () => pressed.Add("header")), offset: 8) { Float = true };
    }

    [Fact]
    public void BuiltByAComponent_TheHeaderTakesNoGapEither_AndIsAboveTheRows()
    {
        var pressed = new List<string>();
        var content = new Column(gap: 10) { Width = SizeValue.Fill };
        content.Add(new Bar(pressed));
        content.Add(new Pressable(Fill(60, Row), () => pressed.Add("row 0")));
        content.Add(new Pressable(Fill(60, Row), () => pressed.Add("row 1")));
        var host = new PhotonHost(new ScrollView(content) { Width = 200, Height = 200 },
            PhotonTheme.Instance, TestSettings.Light, 300, 200);

        var column = host.RenderFrame(new DisplayListBuilder()).Root.Children[0];

        column.Children[1].Bounds.Y.Should().Be(0);
        column.Children[2].Bounds.Y.Should().Be(70);
        TopFillAt(host, 100, 20).Should().Be(Header.Light, "the header lies over row 0 and is drawn above it");
        host.Tap(100, 20).Should().BeTrue();
        pressed.Should().Equal(["header"]);
    }

    /// <summary>The web's fixed header is at <c>z-index: 110</c> in the page, so it is above what is drawn after the
    /// scroll view it is written in, not only above its own column's rows.</summary>
    [Fact]
    public void WhatIsDrawnAfterItsScrollView_IsUnderTheHeader()
    {
        var pressed = new List<string>();
        var aside = new ColorToken(Color.FromRgb(0x20, 0x90, 0x40));
        var content = new Column(gap: 0) { Width = SizeValue.Fill };
        content.Add(new Pinned(new Pressable(Fill(40, Header), () => pressed.Add("header"))) { Float = true });
        content.Add(Fill(400, Row));
        var page = new Row(gap: 0) { Width = SizeValue.Fill };
        page.Add(new ScrollView(content) { Width = 200, Height = 200 });
        page.Add(new Pressable(new Box(new BoxStyle { Width = 100, Height = 200, Background = aside }),
            () => pressed.Add("aside")));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 300, 200);

        TopFillAt(host, 250, 20).Should().Be(Header.Light);
        host.Tap(250, 20).Should().BeTrue();
        host.Tap(250, 100).Should().BeTrue();
        pressed.Should().Equal(["header", "aside"]);
    }

    /// <summary>Painted at the end of the page, the header keeps its place in the document: Tab reaches it first.</summary>
    [Fact]
    public void TabReachesTheHeaderWhereItIsWritten()
    {
        var frame = Host([], offset: 0).RenderFrame(new DisplayListBuilder());

        frame.FocusStops.Should().HaveCountGreaterThan(1);
        frame.FocusStops[0].Pressable!.Child.Should().BeOfType<Box>()
            .Which.Style.Background.Should().Be(Brush.Solid(Header), "the header is the first stop, as it is the first in the document");
    }

    /// <summary>A sticky header raised over its column, a floating header beside it and another inside it: each is
    /// painted later than its place, and Tab still walks them in the order they are written, as the web's does.</summary>
    [Fact]
    public void BesideAndInsideAStickyHeader_TabWalksTheDocumentsOrder()
    {
        Pressable Stop() => new(Fill(40, Row), () => { });
        var (first, sticky, inside, beside, last) = (Stop(), Stop(), Stop(), Stop(), Stop());
        var stickyContent = new Column(gap: 0) { Width = SizeValue.Fill };
        stickyContent.Add(sticky);
        stickyContent.Add(new Pinned(inside) { Float = true });
        var content = new Column(gap: 0) { Width = SizeValue.Fill };
        content.Add(first);
        content.Add(new Pinned(stickyContent));
        content.Add(new Pinned(beside) { Float = true });
        content.Add(last);
        var host = new PhotonHost(new ScrollView(content) { Width = 200, Height = 200 },
            PhotonTheme.Instance, TestSettings.Light, 300, 200);

        var frame = host.RenderFrame(new DisplayListBuilder());

        frame.FocusStops.Select(stop => stop.Pressable).Should().Equal([first, sticky, inside, beside, last],
            (stop, expected) => ReferenceEquals(stop, expected));
    }

    [Fact]
    public void InAWrappingRow_TheHeaderTakesNoRoomAndNoGap()
    {
        var line = new Row(gap: 10) { Wrap = true, Width = SizeValue.Fill };
        line.Add(new Pinned(Fill(40, Header)) { Float = true });
        line.Add(new Box(new BoxStyle { Width = 60, Height = 20 }));
        line.Add(new Box(new BoxStyle { Width = 60, Height = 20 }));
        var host = new PhotonHost(line, PhotonTheme.Instance, TestSettings.Light, 300, 200);

        var root = host.RenderFrame(new DisplayListBuilder()).Root;

        root.Children[0].Bounds.Should().Be(new Rect(0, 0, 300, 40));
        root.Children[1].Bounds.X.Should().Be(0);
        root.Children[2].Bounds.X.Should().Be(70);
        root.Bounds.Height.Should().Be(20, "the line is as tall as what it lays out, without the header");
    }
}
