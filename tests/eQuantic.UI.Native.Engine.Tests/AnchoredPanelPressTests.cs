using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;
using LayoutNode = eQuantic.UI.Native.Framework.LayoutNode;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an open anchored panel takes, and what it leaves to the page under it (#989). On the web the panel is an element
/// standing over the page: a field, a link, a code surface or a sheet inside it takes its own press and its pointer, its
/// padding takes a press that reaches no control, and neither stands behind a scrim that dismisses (the panel is above
/// it), whether the panel has an <see cref="Anchored.OnDismiss"/> or not. Photon's panel is a layer of boxes, and the
/// host decides each press and pointer from the regions the frame registered, so each kind of region is driven here, in
/// the panel and under it.
/// </summary>
public class AnchoredPanelPressTests
{
    public enum Kind { Pressable, Field, Link, Code, Sheet }

    private sealed class Probe
    {
        public List<string> Pressed { get; } = [];
        public List<string> Followed { get; } = [];
        public int Dismissed { get; set; }
    }

    private sealed class FixedWidthMeasurer : Framework.ITextMeasurer
    {
        public Framework.TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines) =>
            new(text.Length * 8f, style.LineHeight, style.LineHeight, [new Framework.MeasuredLine(text.Length * 8f, false, 0, text.Length)]);
    }

    /// <summary>One control of <paramref name="kind"/>, <paramref name="width"/> by <paramref name="height"/> where it can be sized.</summary>
    private static VisualNode Make(Kind kind, string name, Probe probe, float width, float height) => kind switch
    {
        Kind.Pressable => new Pressable(new Box(new BoxStyle { Width = width, Height = height }), () => probe.Pressed.Add(name)),
        Kind.Field => new Box(new BoxStyle { Width = width }, new TextInput(name, _ => { })),
        Kind.Link => new Link($"/{name}", new Box(new BoxStyle { Width = width, Height = height })),
        Kind.Code => new Box(new BoxStyle { Width = width, Height = height }, new CodeEditor(name, "csharp") { ShowLineNumbers = false }),
        _ => new SheetSurface(new Box(new BoxStyle { Width = width, Height = height }), new SheetController(rows: 50, cols: 8)),
    };

    /// <summary>Whether a control of <paramref name="kind"/> took the press that just ended.</summary>
    private static bool Took(PhotonHost host, Probe probe, Kind kind) => kind switch
    {
        Kind.Pressable => probe.Pressed.Count > 0,
        Kind.Field => host.TextTarget is not null,
        Kind.Link => probe.Followed.Count > 0,
        Kind.Code => host.CodeTarget is not null,
        _ => host.SheetTarget is not null,
    };

    /// <summary>The box of the control of <paramref name="kind"/> the frame registered last that is not a scrim: the panel's,
    /// which is laid out after the page. Of one kind there is one control, but for a pressable, which the page holds as
    /// well in some tests, and <paramref name="first"/> asks for the page's, and a code surface, which a page may hold too.</summary>
    private static Rect Region(RealizeResult frame, Kind kind, bool first = false) => kind switch
    {
        Kind.Pressable => (first ? frame.HitRegions.First(region => region.Node.Label != "Dismiss")
            : frame.HitRegions.Last(region => region.Node.Label != "Dismiss")).Bounds,
        Kind.Field => frame.TextRegions.Single().Bounds,
        Kind.Link => frame.LinkRegions.Single().Bounds,
        Kind.Code => frame.CodeRegions.Last().Bounds,
        _ => frame.SheetRegions.Single().Bounds,
    };

    private static Point Middle(Rect box) => new(box.X + box.Width / 2, box.Y + box.Height / 2);

    /// <summary>A page whose <paramref name="under"/> stands below an anchor, and an open panel hung under the anchor, over
    /// it: the panel's box is 260 wide with 16dp of padding around <paramref name="content"/>. What
    /// <paramref name="before"/> holds stands above the anchor, and a layer of its is under the panel.</summary>
    private static PhotonHost Open(Probe probe, bool dismissable, VisualNode? under, VisualNode content, out RealizeResult frame,
        VisualNode? before = null)
    {
        var root = new Column(gap: 0) { Width = SizeValue.Fill };
        if (before is not null) root.Add(before);
        var panel = new Box(new BoxStyle { Width = 260, Padding = EdgeInsets.All(16) }, content);
        root.Add(new Anchored(new Box(new BoxStyle { Width = 100, Height = 40 }), panel,
            open: true,
            onDismiss: dismissable ? () => probe.Dismissed++ : null));
        if (under is not null) root.Add(under);
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 500, new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
            NavigationRequested = destination => probe.Followed.Add(destination),
        };
        host.RenderFrame(new DisplayListBuilder());
        frame = host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static void Click(PhotonHost host, Point at)
    {
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        host.RenderFrame(new DisplayListBuilder());
    }

    [Theory]
    [InlineData(Kind.Pressable, false)]
    [InlineData(Kind.Pressable, true)]
    [InlineData(Kind.Field, false)]
    [InlineData(Kind.Field, true)]
    [InlineData(Kind.Link, false)]
    [InlineData(Kind.Link, true)]
    [InlineData(Kind.Code, false)]
    [InlineData(Kind.Code, true)]
    [InlineData(Kind.Sheet, false)]
    [InlineData(Kind.Sheet, true)]
    public void AControlOfThePanel_TakesItsPress_AndNotThePageUnderIt(Kind kind, bool dismissable)
    {
        var probe = new Probe();
        var page = new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 300 }), () => probe.Pressed.Add("page"));
        var host = Open(probe, dismissable, page, Make(kind, "inside", probe, 200, 80), out var frame);
        var at = Middle(Region(frame, kind));
        frame.HitRegions.Where(region => region.Node.Label != "Dismiss").First().Bounds.Contains(at)
            .Should().BeTrue("the panel stands over the page's pressable, which would take the press without it");

        Click(host, at);

        Took(host, probe, kind).Should().BeTrue($"a {kind} of the panel takes its own press");
        probe.Pressed.Should().NotContain("page");
        probe.Dismissed.Should().Be(0, "the panel stands over its scrim: a press on what is in it does not dismiss it");
    }

    [Theory]
    [InlineData(Kind.Pressable, false)]
    [InlineData(Kind.Pressable, true)]
    [InlineData(Kind.Field, false)]
    [InlineData(Kind.Field, true)]
    [InlineData(Kind.Link, false)]
    [InlineData(Kind.Link, true)]
    [InlineData(Kind.Code, false)]
    [InlineData(Kind.Code, true)]
    [InlineData(Kind.Sheet, false)]
    [InlineData(Kind.Sheet, true)]
    public void TheCursorOverAControlOfThePanel_IsTheControls_AsWithNoPanel(Kind kind, bool dismissable)
    {
        var probe = new Probe();
        var page = new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 300 }), () => { });
        var host = Open(probe, dismissable, page, Make(kind, "inside", probe, 200, 80), out var frame);
        var inside = Region(frame, kind);

        // The same control with no panel and nothing under it, at the same place: what its pointer is.
        var bare = new Column(gap: 0) { Width = SizeValue.Fill };
        bare.Add(new Box(new BoxStyle { Width = 100, Height = 40 }));
        bare.Add(new Box(new BoxStyle { Padding = new EdgeInsets(16, 20, 0, 0) }, Make(kind, "inside", probe, 200, 80)));
        var alone = new PhotonHost(bare, PhotonTheme.Instance, TestSettings.Light, 400, 500, new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        alone.RenderFrame(new DisplayListBuilder());
        var aloneBox = Region(alone.RenderFrame(new DisplayListBuilder()), kind);
        // The middle of the control, or where it says something when it says nothing in the middle: a sheet's header grip.
        var aloneAt = Middle(aloneBox);
        if (alone.CursorAt(aloneAt.X, aloneAt.Y) == CursorShape.Default)
            aloneAt = Enumerable.Range(0, (int)aloneBox.Width).SelectMany(x => Enumerable.Range(0, (int)aloneBox.Height)
                .Select(y => new Point(aloneBox.X + x, aloneBox.Y + y)))
                .FirstOrDefault(point => alone.CursorAt(point.X, point.Y) != CursorShape.Default);
        var expected = alone.CursorAt(aloneAt.X, aloneAt.Y);
        var at = new Point(inside.X + aloneAt.X - aloneBox.X, inside.Y + aloneAt.Y - aloneBox.Y);

        expected.Should().NotBe(CursorShape.Default, "the control says something with nothing over it");
        host.CursorAt(at.X, at.Y).Should().Be(expected);
    }

    /// <summary>The panel's padding, where no control of it is, takes the press and the pointer, and what lies under the
    /// panel does not: a pressable, a field, a link, a code surface and a sheet of the page.</summary>
    [Theory]
    [InlineData(Kind.Pressable, false)]
    [InlineData(Kind.Pressable, true)]
    [InlineData(Kind.Field, false)]
    [InlineData(Kind.Field, true)]
    [InlineData(Kind.Link, false)]
    [InlineData(Kind.Link, true)]
    [InlineData(Kind.Code, false)]
    [InlineData(Kind.Code, true)]
    [InlineData(Kind.Sheet, false)]
    [InlineData(Kind.Sheet, true)]
    public void ThePanelsPadding_IsThePanels_NotWhatLiesUnderIt(Kind kind, bool dismissable)
    {
        var probe = new Probe();
        var host = Open(probe, dismissable, Make(kind, "page", probe, 400, 300), new Text("only text", TypeRole.Label), out var frame);
        // Inside the panel's box, right of its text: no control of it, over the page's control.
        var at = new Point(200, Math.Max(Region(frame, kind, first: true).Y, 44) + 6);
        Region(frame, kind, first: true).Contains(at).Should().BeTrue("the page's control lies under the panel's padding");

        Click(host, at);

        Took(host, probe, kind).Should().BeFalse("the press is the panel's, which is not the page's");
        probe.Dismissed.Should().Be(0, "the panel stands over its scrim");
        host.CursorAt(at.X, at.Y).Should().Be(CursorShape.Default, "the pointer over the panel's padding is not the page's");
    }

    /// <summary>
    /// A page's code surface paints a note over a pressable of the page, and a panel with no scrim stands over both, with a
    /// field of its own at the point: the press is the field's. The note is asked about only where the panel does not stand,
    /// since a note that lies under the panel is as hidden as the pressable it covers (#989).
    /// </summary>
    [Theory]
    [InlineData(Kind.Field)]
    [InlineData(Kind.Code)]
    public void ANoteOfThePageUnderThePanel_TakesNoPressFromAControlOfThePanel(Kind kind)
    {
        var probe = new Probe();
        var under = new Pressable(new Box(new BoxStyle { Width = 120, Height = 60 }), () => probe.Pressed.Add("under"));
        var card = new Box(new BoxStyle { Width = 200, Height = 150, Background = PhotonTheme.Instance.Surface });
        // Before the anchor: both stand in the window's layer, one over the other as the document has them (#1024).
        var code = new CodeSurface(new Box(new BoxStyle { Width = 120, Height = 10 }), new CodeEditorController("page"))
        {
            Notes = [new Positioned(card, top: 0, start: 0)],
        };
        var host = Open(probe, dismissable: false, under, Make(kind, "inside", probe, 100, 40), out var frame, before: code);
        var own = Region(frame, kind);
        var at = new Point(own.X + 10, own.Y + 10);
        var pressable = frame.HitRegions.Single().Bounds;
        pressable.Contains(at).Should().BeTrue("the page's pressable lies under the panel's control");
        frame.CodeRegions.Select(frame.NotesOf).Single(notes => notes is not null)!.Single().Contains(at)
            .Should().BeTrue("and the page's note is over the pressable, under the panel too");

        Click(host, at);

        Took(host, probe, kind).Should().BeTrue($"the {kind} of the panel takes the press the page's note would have swallowed");
        probe.Pressed.Should().BeEmpty();
    }

    /// <summary>
    /// A small pressable of the panel keeps a target beyond its drawn box, and a press in that margin is its own, though a
    /// smaller control of the page lies under the margin: the page's control is hidden by the panel, and takes no part in
    /// who the press lands on (#989).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePanelsSmallPressable_KeepsItsSlop_OverAControlOfThePageUnderIt(bool dismissable)
    {
        var probe = new Probe();
        Pressable Small(string name, float size) => new(new Box(new BoxStyle { Width = size, Height = size }), () => probe.Pressed.Add(name));
        // Where the panel's pressable stands, with nothing under it to move it.
        Open(probe, dismissable, new Box(new BoxStyle { Width = 10, Height = 10 }), Small("panel", 20), out var bare);
        var button = bare.HitRegions.Last(region => region.Node.Label != "Dismiss");
        button.Bounds.Right.Should().BeGreaterThan(button.Drawn.Right, "the button keeps a target beyond its box");
        var at = new Point((button.Drawn.Right + button.Bounds.Right) / 2, button.Drawn.Y + button.Drawn.Height / 2);

        // A control of the page smaller than the button, drawn where the point is, under the panel.
        var under = new Box(new BoxStyle { Padding = new EdgeInsets(at.X - 2, at.Y - 2 - 40, 0, 0) }, Small("page", 4));
        var host = Open(probe, dismissable, under, Small("panel", 20), out var frame);
        var page = frame.HitRegions.First(region => region.Node.Label != "Dismiss");
        page.Drawn.Contains(at).Should().BeTrue("the page's small control is drawn at the point");
        frame.HitRegions.Last(region => region.Node.Label != "Dismiss").Drawn.Contains(at)
            .Should().BeFalse("the point is in the panel button's margin, outside its drawn box");

        host.CursorAt(at.X, at.Y).Should().Be(CursorShape.Pointer, "the margin is the panel button's");
        Click(host, at);

        probe.Pressed.Should().Equal("panel");
        probe.Dismissed.Should().Be(0);
    }

    /// <summary>A press outside the panel is still the page's, and the scrim's where there is one.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APressBesideThePanel_StillReachesThePageOrItsScrim(bool dismissable)
    {
        var probe = new Probe();
        var page = new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 300 }), () => probe.Pressed.Add("page"));
        var host = Open(probe, dismissable, page, new Text("only text", TypeRole.Label), out _);

        Click(host, new Point(330, 200));

        if (dismissable)
        {
            probe.Dismissed.Should().Be(1, "the scrim takes the press outside the panel");
            probe.Pressed.Should().BeEmpty();
        }
        else
        {
            probe.Pressed.Should().Equal("page");
        }
    }

    /// <summary>An open panel in a panel: a press on the inner one's field is its own, and on its padding is the inner
    /// panel's, which neither focuses the outer panel's field under it nor dismisses either.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANestedPanel_TakesItsPress_AndTheOuterPanelsFieldUnderItDoesNot(bool dismissable)
    {
        var probe = new Probe();
        var outerDismissed = 0;
        var innerDismissed = 0;
        var inner = new Anchored(new Box(new BoxStyle { Width = 100, Height = 20 }),
            new Box(new BoxStyle { Width = 140, Padding = EdgeInsets.All(16) }, new Box(new BoxStyle { Width = 108 }, new TextInput("inner", _ => { }))),
            open: true,
            onDismiss: dismissable ? () => innerDismissed++ : null);
        var outerContent = new Column(gap: 0);
        outerContent.Add(inner);
        outerContent.Add(new Box(new BoxStyle { Width = 200 }, new TextInput("outer", _ => { })));
        var root = new Column(gap: 0) { Width = SizeValue.Fill };
        root.Add(new Anchored(new Box(new BoxStyle { Width = 100, Height = 40 }),
            new Box(new BoxStyle { Width = 260, Padding = EdgeInsets.All(16) }, outerContent),
            open: true,
            onDismiss: dismissable ? () => outerDismissed++ : null));
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 500, new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(new DisplayListBuilder());
        var frame = host.RenderFrame(new DisplayListBuilder());
        frame.TextRegions.Should().HaveCount(2, "the outer panel's field and the inner panel's, registered after it");
        var outerField = frame.TextRegions[0].Bounds;
        var innerField = frame.TextRegions[1].Bounds;
        // Over the inner field's own container, which holds 12 of room above its 24dp line.
        var padding = new Point(innerField.X, innerField.Y - 14);
        outerField.Contains(padding).Should().BeTrue("the inner panel's padding stands over the outer panel's field");

        Click(host, padding);

        host.TextTarget.Should().BeNull("the inner panel's padding is the inner panel's: it focuses no field under it");
        (outerDismissed + innerDismissed).Should().Be(0);

        // The inner field's own room is that field's (#815), over the outer panel's field though it stands.
        Click(host, new Point(innerField.X, innerField.Y - 8));

        host.TextTarget!.Value.Should().Be("inner");

        Click(host, Middle(innerField));

        host.TextTarget!.Value.Should().Be("inner");
        (outerDismissed + innerDismissed).Should().Be(0);

        var apart = new Point(outerField.Right - 4, outerField.Y + outerField.Height / 2);
        Click(host, apart);

        if (dismissable)
        {
            // The inner panel's scrim is over the outer panel too, and takes what is beside the inner panel.
            innerDismissed.Should().Be(1);
            outerDismissed.Should().Be(0);
            host.TextTarget.Should().BeNull();
        }
        else
        {
            host.TextTarget!.Value.Should().Be("outer", "beside the inner panel the outer panel's field is its own");
            (outerDismissed + innerDismissed).Should().Be(0);
        }
    }

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Descendants(child)) yield return below;
    }

    /// <summary>The smallest box of the open panel that holds every one of <paramref name="rows"/>, larger than all of them.</summary>
    private static Rect PanelAround(RealizeResult frame, IReadOnlyList<Rect> rows)
    {
        var union = rows.Aggregate((a, b) => new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y),
            Math.Max(a.Right, b.Right) - Math.Min(a.X, b.X), Math.Max(a.Bottom, b.Bottom) - Math.Min(a.Y, b.Y)));
        return frame.OverlayRoots.SelectMany(Descendants)
            .Where(node => node.Source is Box && node.Bounds.X < union.X && node.Bounds.Right > union.Right
                && node.Bounds.Y <= union.Y && node.Bounds.Bottom >= union.Bottom && node.Bounds.Width < 400)
            .OrderBy(node => node.Bounds.Width * node.Bounds.Height).First().Bounds;
    }

    [Fact]
    public void APressOnAMenusPadding_KeepsItOpen_AndSelectsNothing()
    {
        var selected = -1;
        var menu = new Menu(new Text("Open menu", TypeRole.Label),
            new[] { new MenuItem("Rename"), new MenuItem("Delete") }, onSelect: i => selected = i);
        var root = new Column(gap: 0) { Padding = EdgeInsets.All(Space.S3) };
        root.Add(menu);
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 360, 400);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var trigger = Middle(frame.HitRegions[0].Bounds);
        Click(host, trigger);
        frame = host.RenderFrame(new DisplayListBuilder());
        var rows = frame.HitRegions.Skip(2).Select(region => region.Bounds).ToList();
        var panel = PanelAround(frame, rows);
        var at = new Point(panel.X + 0.5f, rows[0].Y + rows[0].Height / 2);
        rows.Should().OnlyContain(row => !row.Contains(at), "no row stands there");

        Click(host, at);

        selected.Should().Be(-1);
        host.RenderFrame(new DisplayListBuilder()).HitRegions.Should().HaveCount(4, "trigger, scrim and the two rows: still open");
        host.CursorAt(at.X, at.Y).Should().Be(CursorShape.Default);
    }

    [Fact]
    public void APressOnASelectsPadding_KeepsItOpen_AndChoosesNothing()
    {
        var changed = -1;
        var root = new Column(gap: 0) { Width = SizeValue.Fill, Padding = EdgeInsets.All(Space.S4) };
        root.Add(new Select(new[] { "Small", "Medium", "Large" }, selectedIndex: 0, onChanged: i => changed = i));
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 360, 400);
        var frame = host.RenderFrame(new DisplayListBuilder());
        Click(host, Middle(frame.HitRegions[0].Bounds));
        frame = host.RenderFrame(new DisplayListBuilder());
        var rows = frame.HitRegions.Skip(2).Select(region => region.Bounds).ToList();
        var panel = PanelAround(frame, rows);
        var at = new Point(panel.X + 0.5f, rows[0].Y + rows[0].Height / 2);
        rows.Should().OnlyContain(row => !row.Contains(at), "no row stands there");

        Click(host, at);

        changed.Should().Be(-1);
        host.RenderFrame(new DisplayListBuilder()).HitRegions.Should().HaveCount(5, "field, scrim and the three rows: still open");
    }
}
