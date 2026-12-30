using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A pinned header is chrome, on a plane above the content it pins over. On the web it is <c>position: sticky</c> at
/// <c>z-index: 100</c>, so the rows that scroll under it paint below it and a press on it is the header's. Photon
/// painted and hit-tested a surface's children in child order, and a header is the first of its column: the rows that
/// scrolled under it painted over it and took its presses (#1558's collapsing headers met it).
/// </summary>
public class APinnedHeaderIsAboveItsContentTests
{
    private static readonly ColorToken Header = new(Color.FromRgb(0x10, 0x60, 0xC0));
    private static readonly ColorToken Row = new(Color.FromRgb(0xE0, 0xE4, 0xE8));

    /// <summary>A 200 by 200 window on a column: a 40-tall pinned header, then eight 60-tall rows, scrolled to
    /// <paramref name="offset"/>. Every press is logged by what took it.</summary>
    private static PhotonHost Host(List<string> pressed, float offset) => Host(pressed, offset, out _);

    private static PhotonHost Host(List<string> pressed, float offset, out Pressable header)
    {
        var content = new Column(gap: 0) { Width = SizeValue.Fill };
        header = new Pressable(Fill(40, Header), () => pressed.Add("header"));
        content.Add(new Pinned(header));
        for (var i = 0; i < 8; i++)
        {
            var row = i;
            content.Add(new Pressable(Fill(60, Row), () => pressed.Add($"row {row}")));
        }

        var scroll = new ScrollView(content) { Width = SizeValue.Fill, Height = 200, Offset = offset };
        return new PhotonHost(scroll, PhotonTheme.Instance, TestSettings.Light, 200, 200) { SmoothScroll = false };
    }

    private static Box Fill(float height, ColorToken color) =>
        new(new BoxStyle { Width = SizeValue.Fill, Height = height, Background = color });

    /// <summary>The colour of the last fill drawn over the window point (<paramref name="x"/>, <paramref name="y"/>):
    /// what the eye sees there.</summary>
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
    public void ScrolledUnder_TheHeaderPaintsOverTheRowsAndTakesItsPress()
    {
        var pressed = new List<string>();
        // Scrolled 100: the header pins at the window's top (0 to 40), and row 1 (content 100 to 160) lies under it.
        var host = Host(pressed, offset: 100);

        TopFillAt(host, 100, 20).Should().Be(Header.Light, "the header is on a plane above the rows under it");
        host.Tap(100, 20).Should().BeTrue();
        pressed.Should().Equal(["header"], "a press on the header is the header's, as on the web");

        pressed.Clear();
        host.Tap(100, 50).Should().BeTrue();
        pressed.Should().Equal(["row 1"], "below the header the row is pressed as before");
    }

    /// <summary>What stands between a column and the header it holds: a component, and a wrapper that draws no box.</summary>
    private sealed class Bar(VisualNode header) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => header;
    }

    /// <summary>
    /// A header is a header whoever wrote it. An app's own bar is a component that builds the <see cref="Pinned"/>, and
    /// Photon pinned it where it should while it painted the rows over it, and gave them its presses.
    /// </summary>
    [Theory]
    [InlineData("a component")]
    [InlineData("a component in a component")]
    [InlineData("a wrapper that draws no box")]
    [InlineData("a component that builds a wrapper")]
    public void AHeaderHeldByWhatDrawsNoBox_IsAboveTheRowsToo(string through)
    {
        var pressed = new List<string>();
        var pinned = new Pinned(new Pressable(Fill(40, Header), () => pressed.Add("header")));
        var content = new Column(gap: 0) { Width = SizeValue.Fill };
        content.Add(through switch
        {
            "a component" => new Bar(pinned),
            "a component in a component" => new Bar(new Bar(pinned)),
            "a wrapper that draws no box" => new InView(pinned, _ => { }),
            _ => new Bar(new InView(pinned, _ => { })),
        });
        for (var i = 0; i < 8; i++)
        {
            var row = i;
            content.Add(new Pressable(Fill(60, Row), () => pressed.Add($"row {row}")));
        }
        var host = new PhotonHost(new ScrollView(content) { Width = SizeValue.Fill, Height = 200, Offset = 100 },
            PhotonTheme.Instance, TestSettings.Light, 200, 200) { SmoothScroll = false };

        TopFillAt(host, 100, 20).Should().Be(Header.Light, "the rows pass under the header");
        host.Tap(100, 20).Should().BeTrue();
        host.Tap(100, 50).Should().BeTrue();
        pressed.Should().Equal("header", "row 1");
    }

    [Fact]
    public void AtRest_TheHeaderAndTheRowsArePressedWhereTheyAre()
    {
        var pressed = new List<string>();
        var host = Host(pressed, offset: 0);

        TopFillAt(host, 100, 20).Should().Be(Header.Light);
        host.Tap(100, 20).Should().BeTrue();
        host.Tap(100, 70).Should().BeTrue();
        pressed.Should().Equal(["header", "row 0"]);
    }

    [Fact]
    public void ScrolledUnder_TabStillReachesTheHeaderFirst()
    {
        var pressed = new List<string>();
        var host = Host(pressed, offset: 100, out var header);
        var frame = host.RenderFrame(new DisplayListBuilder());

        // Tab walks the frame's stops in their order. Painted after the rows, the header keeps its place in the
        // document, ahead of them, as the web's Tab follows the DOM.
        frame.FocusStops.Should().HaveCountGreaterThan(1);
        frame.FocusStops[0].Pressable.Should().BeSameAs(header, "the header is the first stop");
        frame.FocusStops.Skip(1).Should().OnlyContain(stop => !ReferenceEquals(stop.Pressable, header),
            "and the rows follow it");
    }

    [Fact]
    public void AChordBoundInTheHeaderAndInARow_IsTheRowsTheLaterInTheDocument()
    {
        var pressed = new List<string>();
        var content = new Column(gap: 0) { Width = SizeValue.Fill };
        content.Add(new Pinned(new Shortcut(Fill(40, Header), KeyChord.Escape, () => pressed.Add("header"))));
        content.Add(new Shortcut(Fill(60, Row), KeyChord.Escape, () => pressed.Add("row")));
        var host = new PhotonHost(new ScrollView(content) { Width = SizeValue.Fill, Height = 200 },
            PhotonTheme.Instance, TestSettings.Light, 200, 200);
        host.RenderFrame(new DisplayListBuilder());

        host.KeyDown("Escape").Should().BeTrue();
        pressed.Should().Equal(["row"], "of two bindings of one chord the later in the document answers, wherever each is painted");
    }

    /// <summary>A floating header is on the band above a pinned one, as the web's 110 is above its 100: laid one over
    /// the other, the floating one paints on top and takes the press, though it comes first.</summary>
    [Fact]
    public void AFloatingHeader_IsAboveAPinnedOne()
    {
        var pressed = new List<string>();
        var floating = new ColorToken(Color.FromRgb(0xC0, 0x30, 0x30));
        var stack = new Stack();
        stack.Add(new Pinned(new Pressable(Fill(40, floating), () => pressed.Add("floating"))) { Float = true });
        stack.Add(new Pinned(new Pressable(Fill(40, Header), () => pressed.Add("pinned"))));
        var host = new PhotonHost(new Box(new BoxStyle { Width = 200, Height = 200 }, stack),
            PhotonTheme.Instance, TestSettings.Light, 200, 200);

        TopFillAt(host, 100, 20).Should().Be(floating.Light);
        host.Tap(100, 20).Should().BeTrue();
        pressed.Should().Equal(["floating"]);
    }

    /// <summary>A pinned header's status line and a row's, both changing on the same frame.</summary>
    private sealed class Statuses : StatefulComponent
    {
        private string _header = "Header idle";
        private string _row = "Row idle";

        public void Change() => SetState(() =>
        {
            _header = "Header saved";
            _row = "Row saved";
        });

        public override VisualNode Build(ComponentContext context)
        {
            var content = new Column(gap: 0) { Width = SizeValue.Fill };
            content.Add(new Pinned(new LiveRegion(new Text(_header, TypeRole.BodyM)) { Label = "Header status" }));
            content.Add(new LiveRegion(new Text(_row, TypeRole.BodyM)) { Label = "Row status" });
            return new ScrollView(content) { Width = SizeValue.Fill, Height = 200 };
        }
    }

    /// <summary>A reader hears two regions that change together in the document's order, as the web announces them:
    /// the header's first, painted after the rows or not.</summary>
    [Fact]
    public void TwoRegionsThatChangeTogether_AreSaidInTheDocumentsOrder()
    {
        var page = new Statuses();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.TakeAnnouncements();

        page.Change();
        host.RenderFrame(new DisplayListBuilder(), 2000);

        host.TakeAnnouncements().Select(said => said.Label).Should().Equal(["Header status", "Row status"]);
    }
}
