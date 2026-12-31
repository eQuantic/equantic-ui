using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The focus ring on Photon is the focused control's (#2830), and it is seen: outside the control where there is room, and
/// inside it where the clips around the control leave none (#2807).
/// </summary>
public class ARingStaysOnItsControlTests
{
    private static readonly Color Gap = PhotonTheme.Instance.Surface.Resolve(ThemeMode.Light, ContrastLevel.Standard);
    private static readonly Color Focus = PhotonTheme.Instance.FocusRing.Resolve(ThemeMode.Light, ContrastLevel.Standard);
    private static readonly ColorToken Fill = new(Color.FromRgb(0x20, 0x80, 0x40));

    private static Box Filled(SizeValue width, SizeValue height, float radius = 0) =>
        new(new BoxStyle { Width = width, Height = height, Background = Fill, CornerRadius = new CornerRadii(radius) });

    private static Pressable Press(VisualNode child) => new(child, () => { });

    private static Box Clipped(VisualNode child, float width = 300, float height = 200, float radius = 0, EdgeInsets padding = default) =>
        new(new BoxStyle { Width = width, Height = height, Clip = true, CornerRadius = new CornerRadii(radius), Padding = padding }) { Child = child };

    /// <summary>The strokes of the ring Tab leaves, 20 units inside the window, where each is drawn on screen, and whether
    /// the clip it is drawn under leaves it whole.</summary>
    private static (Rect Rect, CornerRadii Radii, Color Color, bool Seen)[] Ring(VisualNode page, int tabs = 1)
    {
        var host = new PhotonHost(new Box(new BoxStyle { Padding = EdgeInsets.All(20) }) { Child = page },
            PhotonTheme.Instance, TestSettings.Light, 500, 500);
        for (var i = 0; i < 4; i++) host.RenderFrame(new DisplayListBuilder(), i * 16);
        for (var i = 0; i < tabs; i++) host.KeyDown("Tab").Should().BeTrue();
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 1000);
        return
        [
            .. builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.StrokeRRect).Select(c => (Rect: OnScreen(c.Transform, c.Shape.Rect),
                c.Shape.Radii, c.Paint.Color,
                Seen: c.Clip is not { } clip || Holds(clip.Rect, OnScreen(c.Transform, c.Shape.Rect.Inflate(1))))),
        ];
    }

    /// <summary>To a hundredth of a unit, which is what a turn's sine and cosine keep.</summary>
    private static Rect OnScreen(Matrix2D drawn, Rect rect)
    {
        if (drawn.IsIdentity) return rect;
        var box = drawn.TransformBounds(rect);
        return new Rect(MathF.Round(box.X, 2), MathF.Round(box.Y, 2), MathF.Round(box.Width, 2), MathF.Round(box.Height, 2));
    }

    private static bool Holds(Rect outer, Rect inner) =>
        inner.Left >= outer.Left && inner.Top >= outer.Top && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    private static void RingsOutside((Rect Rect, CornerRadii Radii, Color Color, bool Seen)[] ring, Rect control) =>
        ring.Select(stroke => (stroke.Rect, stroke.Color)).Should()
            .Equal((control.Inflate(1), Gap), (control.Inflate(3), Focus));

    private static void RingsInside((Rect Rect, CornerRadii Radii, Color Color, bool Seen)[] ring, Rect control)
    {
        ring.Select(stroke => (stroke.Rect, stroke.Color)).Should()
            .Equal((control.Inflate(-1), Focus), (control.Inflate(-3), Gap));
        ring.Should().OnlyContain(stroke => stroke.Seen, "no clip cuts it");
    }

    // ---- the control's own (#2830)

    [Fact]
    public void AText_IsRungAndNotTheBoxAfterIt()
    {
        VisualNode Page() => new Column(gap: 8, cross: CrossAlign.Start)
        {
            Press(new Text("Open", TypeRole.BodyM)), Filled(120, 40),
        };
        var host = new PhotonHost(Page(), PhotonTheme.Instance, TestSettings.Light, 500, 500);
        host.RenderFrame(new DisplayListBuilder());
        var text = host.LastFrame!.HitRegions[0].Drawn;

        text.Width.Should().BeInRange(20, 60, "the control is as wide as its word");
        RingsOutside(Ring(Page()), text with { X = text.X + 20, Y = text.Y + 20 });
    }

    [Fact]
    public void AnImage_IsRungWithItsOwnCorners()
    {
        var ring = Ring(new Column(gap: 8) { Press(new Image("/a.png", 100, 60, cornerRadius: new CornerRadii(8))), Filled(120, 40) });

        RingsOutside(ring, new Rect(20, 20, 100, 60));
        ring[0].Radii.TopLeft.Should().Be(9);
    }

    /// <summary>A box a state resizes fills its control at rest, and is rung as it is drawn (#2569), inside too.</summary>
    [Fact]
    public void ABoxAStateResizes_IsRungInsideAsItIsDrawn()
    {
        var box = new Box(new BoxStyle
        {
            Width = 100, Height = 40, Background = Fill,
            Focus = new StyleDiff { Width = 96, Height = 36, CornerRadius = new CornerRadii(6) },
        });

        var ring = Ring(Clipped(Press(box), 100, 40));

        RingsInside(ring, new Rect(22, 22, 96, 36));
        ring[0].Radii.TopLeft.Should().Be(5);
    }

    [Fact]
    public void AnAdjustableAndAScrollView_AreRungThemselves()
    {
        RingsOutside(Ring(new Column(gap: 8) { new Adjustable(new Text("50%", TypeRole.BodyM), _ => { }), Filled(120, 40) }),
            new Rect(20, 20, 460, 20));
        RingsOutside(Ring(new Column(gap: 8, cross: CrossAlign.Start)
        {
            new Box(new BoxStyle { Width = 200, Height = 40 }) { Child = new ScrollView(new Text("Terms", TypeRole.BodyM)) },
            Filled(120, 40),
        }), new Rect(20, 20, 200, 40));
    }

    /// <summary>One stop for the whole group, as on the web, whose first box is the first tab, the first option's circle or a
    /// cell: a ring around that says the focus is where it is not.</summary>
    [Fact]
    public void AGroupThatIsOneStop_IsRungWhole_AndNotAroundItsFirstPart()
    {
        RingsOutside(Ring(new Tabs(["One", "Two", "Three"], 2, _ => { })), new Rect(20, 20, 460, 48));

        RingsOutside(Ring(new RadioGroup(["One", "Two", "Three"], 2, _ => { })), new Rect(20, 20, 460, 140));

        var table = new TableView(new UniformTableSpans(4, 28), new UniformTableSpans(4, 96), (_, _) => Filled(40, 20));
        RingsOutside(Ring(new Box(new BoxStyle { Width = 300, Height = 100 }) { Child = table }), new Rect(20, 20, 300, 100));

        var cards = new Column(gap: 8) { Padding = EdgeInsets.All(10) };
        cards.Add(Filled(80, 200));
        RingsOutside(Ring(new Box(new BoxStyle { Width = 200, Height = 60 }) { Child = new ScrollView(cards) }),
            new Rect(20, 20, 200, 60));
    }

    [Fact]
    public void AGroupWhoseBoxFillsIt_IsRungWithThatBoxsCorners()
    {
        var ring = Ring(new SegmentedControl(["A", "B"], 1, _ => { }));

        ring[0].Rect.Should().Be(new Rect(20, 20, 460, 40).Inflate(1));
        ring[0].Radii.TopLeft.Should().BeGreaterThan(1, "the track is round");
    }

    [Fact]
    public void ACodeEditor_ShowsItsCaretAndNoRing_AsOnTheWeb()
    {
        Ring(new Column(gap: 8) { new CodeEditor("let a = 1;", "typescript"), Filled(120, 40) })
            .Should().NotContain(stroke => stroke.Color == Focus);
    }

    [Fact]
    public void TheBoxThatFillsTheControl_GivesTheRingItsCorners()
    {
        var ring = Ring(new Column(gap: 8) { Press(Filled(80, 30, 6)), Filled(120, 40) });

        RingsOutside(ring, new Rect(20, 20, 80, 30));
        ring[0].Radii.TopLeft.Should().Be(7);
    }

    /// <summary>A picture and a row have corners of their own, as a box has, and the browser's ring follows them.</summary>
    [Fact]
    public void APictureOrARowThatFillsTheControl_GivesTheRingItsCorners()
    {
        var avatar = Ring(new Column(gap: 8, cross: CrossAlign.Start) { Press(new Avatar(imageSource: "/ana.png", name: "Ana")), Filled(120, 40) });
        avatar[0].Radii.TopLeft.Should().BeGreaterThan(avatar[0].Rect.Width / 2 - 1, "the photo is a circle");

        Row Chip(ColorToken? fill) =>
            new(gap: 8) { Background = fill, CornerRadius = new CornerRadii(12) };
        foreach (var chip in new[] { Chip(Fill), Chip(null) })
        {
            chip.Add(Filled(22, 22));
            chip.Add(Filled(60, 40));
            var ring = Ring(Press(chip));
            RingsOutside(ring, new Rect(20, 20, 90, 40));
            ring[0].Radii.TopLeft.Should().Be(13);
        }
    }

    /// <summary>The browser's ring is on the pressable's child, the whole row, whatever its first part is.</summary>
    [Fact]
    public void ARow_IsRungWhole_AndNotAroundItsFirstPart()
    {
        RingsOutside(Ring(Press(new Row(gap: 8) { Filled(22, 22), Filled(100, 40) })), new Rect(20, 20, 130, 40));
    }

    [Fact]
    public void ARowThatHoldsAnotherControl_KeepsItsRing()
    {
        var row = new Row(gap: 8) { new Image("/a.png", 60, 40), Press(Filled(40, 40)) };
        RingsOutside(Ring(Press(row)), new Rect(20, 20, 108, 40));

        var linked = new Row(gap: 8) { new Image("/a.png", 60, 40), new Link("/orders", Filled(40, 40)) };
        RingsOutside(Ring(Press(linked)), new Rect(20, 20, 108, 40));
    }

    [Fact]
    public void AControlThatIsAllAnotherHolds_CarriesTheRingOfTheTwo()
    {
        var ring = Ring(new Column(gap: 8) { Press(Press(Filled(80, 30, 6))), Filled(120, 40) });

        RingsOutside(ring, new Rect(20, 20, 80, 30));
        ring[0].Radii.TopLeft.Should().Be(7);
    }

    /// <summary>A list as large as the scroll view it is in stands where the scroll view does, under its clip.</summary>
    [Fact]
    public void AScrollViewAsLargeAsWhatItHolds_IsRungOutsideItsOwnClip()
    {
        var ring = Ring(new Column(gap: 8, cross: CrossAlign.Start) { new ScrollView(Filled(200, 40)), Filled(120, 40) });

        RingsOutside(ring, new Rect(20, 20, 200, 40));
        ring.Should().OnlyContain(stroke => stroke.Seen, "the scroll view cuts what it holds, and its ring is not that");
    }

    // ---- where it goes (#2807)

    [Fact]
    public void AControlThatFillsABoxThatClips_IsRungInside()
    {
        var ring = Ring(Clipped(Press(Filled(SizeValue.Fill, SizeValue.Fill))));

        RingsInside(ring, new Rect(20, 20, 300, 200));
    }

    [Fact]
    public void TheRingInside_FollowsTheRounderOfTheTwoCorners()
    {
        Ring(Clipped(Press(Filled(SizeValue.Fill, SizeValue.Fill)), radius: 16))[0].Radii.TopLeft.Should().Be(15, "the clip's");
        Ring(Clipped(Press(Filled(SizeValue.Fill, SizeValue.Fill, 24)), radius: 16))[0].Radii.TopLeft.Should().Be(23, "the control's");
    }

    [Fact]
    public void TheRingInside_IsDrawnOverWhatTheControlHolds()
    {
        var host = new PhotonHost(Clipped(Press(new Image("/a.png", 300, 200))), PhotonTheme.Instance, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        host.KeyDown("Tab").Should().BeTrue();
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        var commands = builder.Build().Commands.ToArray();
        commands[^1].StrokeWidth.Should().Be(2);
        commands[^2].StrokeWidth.Should().Be(2);
    }

    [Theory]
    [InlineData(4f, false, "the whole ring has room")]
    [InlineData(3f, true, "the ring would lose its outer line on every side")]
    public void TheRoomIsTheRings(float padding, bool inside, string because)
    {
        var ring = Ring(Clipped(Press(Filled(SizeValue.Fill, SizeValue.Fill)), padding: EdgeInsets.All(padding)));

        ring[0].Color.Should().Be(inside ? Focus : Gap, because);
    }

    [Fact]
    public void ARowFromOneEdgeOfAListToTheOther_IsRungInside()
    {
        var list = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < 20; i++) list.Add(Press(Filled(SizeValue.Fill, 40)));

        var ring = Ring(new Box(new BoxStyle { Width = 300, Height = 200 }) { Child = new ScrollView(list) }, tabs: 2);

        RingsInside(ring, new Rect(20, 60, 300, 40));
    }

    /// <summary>What a table holds is clipped to its own band, so a control that fills a held cell has no room there, and one
    /// among the cells that scroll has the room its neighbours are drawn in.</summary>
    [Theory]
    [InlineData(2, 20, 20, true, "the corner is a band of one cell")]
    [InlineData(3, 116, 20, true, "the held row is as high as the cell")]
    [InlineData(6, 116, 48, false, "the cells that scroll cut nothing of each other")]
    public void AControlThatFillsATablesCell_IsRungInside_WhereTheCellIsHeld(int tabs, float x, float y, bool inside,
        string because)
    {
        var table = new TableView(new UniformTableSpans(4, 28), new UniformTableSpans(3, 96),
            (_, _) => Press(Filled(SizeValue.Fill, SizeValue.Fill)),
            pinnedRows: 1,
            pinnedColumns: 1);

        var ring = Ring(new Box(new BoxStyle { Width = 300, Height = 100 }) { Child = table }, tabs);

        var cell = new Rect(x, y, 96, 28);
        ring.Select(stroke => stroke.Rect).Should().Equal(
            inside ? [cell.Inflate(-1), cell.Inflate(-3)] : [cell.Inflate(1), cell.Inflate(3)], because);
    }

    /// <summary>A held column cuts its cells on both sides however far the others scroll beside it.</summary>
    [Fact]
    public void AControlThatFillsAHeldColumn_IsRungInside_WhereTheOthersScrollSideways()
    {
        var table = new TableView(new UniformTableSpans(4, 28), new UniformTableSpans(4, 96),
            (_, column) => column == 0 ? Press(Filled(SizeValue.Fill, SizeValue.Fill)) : Filled(40, 20),
            pinnedColumns: 1);

        var ring = Ring(new Box(new BoxStyle { Width = 300, Height = 100 }) { Child = table }, tabs: 3);

        RingsInside(ring, new Rect(20, 48, 96, 28));
    }

    [Fact]
    public void AControlCutOnOneSide_OrOnTwoThatMeet_KeepsTheRingOutside()
    {
        var corner = new Column(gap: 0) { Press(Filled(100, 40)) };

        RingsOutside(Ring(Clipped(corner)), new Rect(20, 20, 100, 40));
    }

    [Fact]
    public void AControlScrolledPastBothEdges_KeepsTheRingItHad()
    {
        // Taller than the list it scrolls in, with room at its sides: wherever the list stands, its top and its bottom are cut.
        var tall = new Column(gap: 0) { Padding = EdgeInsets.Symmetric(20, 0) };
        tall.Add(Press(Filled(200, 600)));

        var ring = Ring(new Box(new BoxStyle { Width = 300, Height = 200 }) { Child = new ScrollView(tall) { Offset = 100 } });

        ring[0].Color.Should().Be(Gap);
    }

    /// <summary>What a list scrolls passes under the edges of its card, and of the window, as under its own: a row half
    /// scrolled out keeps the ring it had, and so does one taller than the list, wherever it stands.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AListThatFillsItsCardOrTheWindow_FlipsNoRingWhileItMoves(bool inACard)
    {
        (Rect Rect, Color Color)[] Scrolled(VisualNode content, float across, float down)
        {
            VisualNode list = new Box(new BoxStyle { Width = 300, Height = 200 })
            {
                Child = new ScrollView(content, across > 0 ? ScrollAxis.Horizontal : ScrollAxis.Vertical),
            };
            var host = new PhotonHost(inACard ? Clipped(list) : list, PhotonTheme.Instance, TestSettings.Light,
                inACard ? 500 : 300, inACard ? 500 : 200);
            host.RenderFrame(new DisplayListBuilder());
            host.KeyDown("Tab").Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), 100);
            host.ScrollBy(150, 100, across, down).Should().BeTrue();
            for (var i = 0; i < 60; i++) host.RenderFrame(new DisplayListBuilder(), 200 + i * 16);
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, 2000);
            return [.. builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.StrokeRRect)
                .Select(c => (OnScreen(c.Transform, c.Shape.Rect), c.Paint.Color))];
        }

        var rows = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < 20; i++) rows.Add(Press(Filled(SizeValue.Fill, 60)));
        Scrolled(rows, 0, 30).Should().Equal((new Rect(1, -29, 298, 58), Focus), (new Rect(3, -27, 294, 54), Gap));

        var tall = new Column(gap: 0) { Padding = EdgeInsets.Symmetric(20, 0) };
        tall.Add(Press(Filled(200, 600)));
        Scrolled(tall, 0, 100)[0].Color.Should().Be(Gap, "outside");

        var wide = new Row(gap: 0) { Padding = EdgeInsets.Symmetric(0, 20) };
        wide.Add(Press(Filled(900, 100)));
        Scrolled(wide, 100, 0)[0].Color.Should().Be(Gap, "outside");
    }

    /// <summary>A panel is a layer of its own (#2806): no box around its anchor cuts it, so none takes a control's room. Its
    /// own box does, cut to the room the window has, and the rows it scrolls pass under its two ends.</summary>
    [Theory]
    [InlineData(2, false, "the panel is whole, and its rows have the room around it")]
    [InlineData(20, true, "the panel is cut and scrolls: its sides are the rows' own")]
    public void ARowOfAPanel_AsksThePanelForItsRoom_AndNotTheBoxAroundItsAnchor(int count, bool inside, string because)
    {
        var rows = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var row = 0; row < count; row++) rows.Add(Press(Filled(SizeValue.Fill, 48)));
        var panel = new Box(new BoxStyle { Width = 200, Background = PhotonTheme.Instance.Surface }) { Child = rows };
        var card = Clipped(new Anchored(Filled(200, 40), panel, AnchorPlacement.BottomStart, gap: 4, open: true), 200, 40);
        var host = new PhotonHost(new Box(new BoxStyle { Padding = EdgeInsets.All(20) }) { Child = card }, PhotonTheme.Instance, TestSettings.Light, 500, 300);
        for (var i = 0; i < 4; i++) host.RenderFrame(new DisplayListBuilder(), i * 16);
        host.KeyDown("Tab").Should().BeTrue();
        if (inside) host.ScrollBy(100, 100, 0, 30).Should().BeTrue();
        for (var at = 100f; at < 5000 && host.WantsFrame(at); at += 16) host.RenderFrame(new DisplayListBuilder(), at);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 5000);
        var ring = builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.StrokeRRect).Select(c => (c.Shape.Rect, c.Paint.Color)).ToArray();

        var first = host.LastFrame!.FocusStops.Single(stop => stop.Id == host.FocusedId).Bounds;
        first.Should().Be(new Rect(20, inside ? 34 : 64, 200, 48), "the first row, 30 up once the panel scrolls");
        ring.Should().Equal(inside
            ? [(first.Inflate(-1), Focus), (first.Inflate(-3), Gap)]
            : new[] { (first.Inflate(1), Gap), (first.Inflate(3), Focus) }, because);
    }

    /// <summary>A list that scrolls both ways is as wide as its content on Photon, and moves down alone: its sides cut the
    /// row, as they do in a browser.</summary>
    [Fact]
    public void ARowOfAListThatScrollsBothWays_IsRungInside()
    {
        var rows = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < 20; i++) rows.Add(Press(Filled(SizeValue.Fill, 40)));

        var ring = Ring(new Box(new BoxStyle { Width = 300, Height = 200 }) { Child = new ScrollView(rows, ScrollAxis.Both) });

        RingsInside(ring, new Rect(20, 20, 300, 40));
    }

    /// <summary>What the clips leave of a control can be less high than the two lines of its ring, or than one.</summary>
    [Theory]
    [InlineData(5, 21, 3)]
    [InlineData(1, 20.5, 0)]
    public void ASliverOfAControl_HasTheLineOfTheFocusAlone(float height, float top, float middle)
    {
        var ring = Ring(Clipped(Press(Filled(SizeValue.Fill, SizeValue.Fill)), 300, height));

        ring.Should().ContainSingle();
        (ring[0].Color, ring[0].Rect.Y, ring[0].Rect.Height).Should().Be((Focus, top, middle));
    }

    [Fact]
    public void AControlWiderThanTheClip_IsRungOnWhatIsSeenOfIt()
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(Press(Filled(400, 300)), top: -50, start: -50));

        var ring = Ring(Clipped(stack));

        RingsInside(ring, new Rect(20, 20, 300, 200));
    }

    [Fact]
    public void AControlMovedIntoTheClip_IsMeasuredWhereItIsDrawn()
    {
        // The second page of a strip, 300 to the right of the first and moved back by as much.
        var strip = new Row(gap: 0) { Filled(300, 200), Press(Filled(300, 200)) };
        var moved = new Box(new BoxStyle { Width = 600, Height = 200, Transform = Transform2D.Translate(-300) }) { Child = strip };

        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(moved, top: 0, start: 0));

        var ring = Ring(Clipped(stack));

        RingsInside(ring, new Rect(20, 20, 300, 200));
    }

    /// <summary>A hover lifts a card, a press sinks it, and a page turns its picture: the ring goes with the box.</summary>
    [Fact]
    public void AControlWhoseBoxIsMoved_HasTheRingInside_WhereTheBoxIsDrawn()
    {
        static Box Moved(Transform2D by, float width, float height) =>
            new(new BoxStyle { Width = width, Height = height, Background = Fill, Transform = by });

        RingsInside(Ring(Clipped(Press(Moved(Transform2D.Translate(0, 20), 300, 40)))), new Rect(20, 40, 300, 40));

        // Twice as large, and so is its ring: 2 units of line are 4 of the screen's.
        var twice = Ring(Clipped(Press(Moved(Transform2D.Scale(2), 300, 200))));
        twice.Select(stroke => stroke.Rect).Should().Equal(new Rect(22, 22, 296, 196), new Rect(26, 26, 288, 188));
        twice.Should().OnlyContain(stroke => stroke.Seen);
    }

    [Fact]
    public void AControlTurnedAQuarter_IsRungOnWhatIsSeenOfIt()
    {
        var turned = new Box(new BoxStyle { Width = 300, Height = 300, Transform = Transform2D.Rotate(90) }) { Child = Press(Filled(300, 300)) };
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(turned, top: 0, start: 0));

        RingsInside(Ring(Clipped(stack)), new Rect(20, 20, 300, 200));
    }

    /// <summary>A corner of 999 is half the height of a pill of 40, so its middle is nowhere near it.</summary>
    [Fact]
    public void TheMiddleOfAPill_HasTheCornersOfTheControl()
    {
        var thirds = new Row(gap: 0) { Filled(100, 40), Press(Filled(100, 40)), Filled(100, 40) };

        var ring = Ring(Clipped(thirds, 300, 40, radius: 999));

        RingsInside(ring, new Rect(120, 20, 100, 40));
        ring[0].Radii.TopLeft.Should().Be(0);
    }

    [Fact]
    public void ALinkThatFillsABoxThatClips_IsRungInside()
    {
        RingsInside(Ring(Clipped(new Link("/orders", Filled(SizeValue.Fill, SizeValue.Fill)))), new Rect(20, 20, 300, 200));
    }

    [Fact]
    public void AControlThatFillsTheWindow_IsRungInside()
    {
        var host = new PhotonHost(Press(Filled(SizeValue.Fill, SizeValue.Fill)), PhotonTheme.Instance, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        host.KeyDown("Tab").Should().BeTrue();
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.StrokeRRect).Select(c => c.Shape.Rect).Should()
            .Equal(new Rect(1, 1, 298, 198), new Rect(3, 3, 294, 194));
    }

    [Fact]
    public void APicturedFocus_IsRungOutside_AsTheBrowserDrawsIt()
    {
        var host = new PhotonHost(Clipped(new Simulated(SimulatedState.Focused, Press(Filled(SizeValue.Fill, SizeValue.Fill)))),
            PhotonTheme.Instance, TestSettings.Light, 400, 400);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.StrokeRRect).Select(c => c.Paint.Color).Should().Equal(Gap, Focus);
    }
}
