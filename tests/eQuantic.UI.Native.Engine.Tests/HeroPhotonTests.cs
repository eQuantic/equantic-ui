using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
// The test project has a record of its own named Control (the control matrix's).
using ControlNode = eQuantic.UI.Primitives.Control;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Heroes on Photon (#1561): a build that shows another screen flies the picture of a <see cref="Hero"/> both screens
/// show. Driven through a real <see cref="PhotonHost"/> stepped in time (<c>RenderFrame(builder, timeMs)</c>), and read
/// in the commands the frame draws: each thing on the screens is a fill of a color of its own, looked for where it lands
/// on the device.
/// </summary>
public class HeroPhotonTests
{
    private static readonly Rect Item = new(16, 100, 48, 48);
    private static readonly Rect Header = new(0, 0, 400, 240);
    private static readonly MotionSpec TwoHundred = new(200, Curve.Standard);

    private static readonly ColorToken Thumbnail = PhotonTheme.Instance.Colors(Variant.Primary).Base;
    private static readonly ColorToken Picture = PhotonTheme.Instance.Colors(Variant.Destructive).Base;
    private static readonly ColorToken Mark = PhotonTheme.Instance.Colors(Variant.Success).Base;
    private static readonly ColorToken Cover = PhotonTheme.Instance.Colors(Variant.Warning).Base;

    // ---- the screens ----------------------------------------------------------------------------------

    /// <summary>A page that shows one of its screens, each at a position of its own.</summary>
    private sealed class Screens(params Func<VisualNode>[] screens) : StatefulComponent
    {
        private int _shown;

        public int Builds { get; private set; }

        public void Show(int screen) => SetState(() => _shown = screen);

        public void Again() => SetState(() => { });

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            var page = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            page.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }, screens[_shown]())
                { Key = $"screen-{_shown}" });
            return page;
        }
    }

    private static VisualNode At(Rect box, VisualNode child)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(child, top: box.Y, start: box.X));
        return stack;
    }

    private static VisualNode Fill(ColorToken color, float width, float height, VisualNode? child = null) =>
        new Box(new BoxStyle { Width = width, Height = height, Background = color }, child);

    private static VisualNode Filling(ColorToken color, double opacity = 1) => new Box(new BoxStyle
    {
        Width = SizeValue.Fill, Height = SizeValue.Fill, Background = color, Opacity = (float)opacity,
    });

    private static VisualNode List(string tag = "photo-7", Func<HeroShuttle, VisualNode>? shuttle = null) =>
        At(Item, new Hero(tag, Fill(Thumbnail, Item.Width, Item.Height), shuttle: shuttle));

    private static VisualNode Detail(MotionSpec? motion = null, FlightPath? path = null,
        Func<HeroShuttle, VisualNode>? shuttle = null, Func<HeroPlaceholder, VisualNode>? placeholder = null,
        VisualNode? child = null, Rect? at = null) =>
        At(at ?? Header, new Hero("photo-7", child ?? Fill(Picture, (at ?? Header).Width, (at ?? Header).Height),
            motion ?? TwoHundred, path, shuttle, placeholder));

    private static PhotonHost Open(Screens page, IAppTheme? theme = null, bool reduced = false) =>
        new(page, theme ?? PhotonTheme.Instance, TestSettings.Light with { ReducedMotion = reduced }, 400, 600);

    // ---- what a frame drew ----------------------------------------------------------------------------

    private static DrawCommand[] Frame(PhotonHost host, float timeMs)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        return builder.Build().Commands.ToArray();
    }

    /// <summary>Where the fills of <paramref name="color"/> land on the device, each cut by the clip around it.</summary>
    private static List<Rect> Where(DrawCommand[] frame, ColorToken color)
    {
        var resolved = color.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        return frame.Where(command => command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == resolved)
            .Select(command =>
            {
                var drawn = command.Transform.TransformBounds(command.Shape.Rect);
                return command.Clip is { } clip ? clip.Rect.Intersect(drawn) : drawn;
            }).ToList();
    }

    private static int IndexOf(DrawCommand[] frame, ColorToken color)
    {
        var resolved = color.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        return Array.FindLastIndex(frame, command =>
            command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == resolved);
    }

    /// <summary>The opacity of the innermost layer a fill of <paramref name="color"/> is drawn in, 1 for none.</summary>
    private static float OpacityOf(DrawCommand[] frame, ColorToken color)
    {
        var layers = new Stack<float>();
        var at = IndexOf(frame, color);
        for (var i = 0; i < at; i++)
        {
            if (frame[i].Kind == DrawCommandKind.BeginLayer) layers.Push(frame[i].StrokeWidth);
            else if (frame[i].Kind == DrawCommandKind.EndLayer) layers.Pop();
        }
        return layers.Count == 0 ? 1 : layers.Peek();
    }

    /// <summary>A clip lands on whole device pixels, so a box in flight is held to the pixel its edges round to.</summary>
    private static void ShouldBe(Rect drawn, Rect expected, string because = "")
    {
        drawn.X.Should().BeApproximately(expected.X, 0.51f, because);
        drawn.Y.Should().BeApproximately(expected.Y, 0.51f, because);
        drawn.Right.Should().BeApproximately(expected.Right, 0.51f, because);
        drawn.Bottom.Should().BeApproximately(expected.Bottom, 0.51f, because);
    }

    private static Rect Between(double time) => Rect.Lerp(Item, Header, Curve.Standard.Ease((float)time));

    /// <summary>The list drawn, with any layer of it settled by 300 ms, then the detail shown: the next frame is the flight's first.</summary>
    private static (PhotonHost Host, Screens Page) Fly(Func<VisualNode> detail, Func<VisualNode>? list = null,
        IAppTheme? theme = null, bool reduced = false)
    {
        var page = new Screens(list ?? (() => List()), detail);
        var host = Open(page, theme, reduced);
        Frame(host, 0);
        Frame(host, 300);
        page.Show(1);
        return (host, page);
    }

    // ---- the flight -----------------------------------------------------------------------------------

    [Fact]
    public void APictureFliesFromTheListToItsDetail_AndTheDetailDrawsItOnlyOnceItLanded()
    {
        var (host, _) = Fly(() => Detail());

        ShouldBe(Where(Frame(host, 1000), Picture).Should().ContainSingle("it is drawn by the flight alone").Subject, Item);
        host.NeedsRender.Should().BeTrue("a flight keeps the frames coming");
        ShouldBe(Where(Frame(host, 1100), Picture).Should().ContainSingle().Subject, Between(0.5));

        Where(Frame(host, 1200), Picture).Should().Equal(Header);
        host.NeedsRender.Should().BeFalse("it landed, and nothing else moves");
    }

    [Fact]
    public void TheFlight_IsDrawnWhereTheWindowIs_OnARetinaScreen()
    {
        var page = new Screens(() => List(), () => Detail());
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 600) { RenderScale = 2 };
        Frame(host, 0);
        page.Show(1);
        Frame(host, 1000);

        var box = Between(0.5);
        ShouldBe(Where(Frame(host, 1100), Picture).Should().ContainSingle().Subject,
            new Rect(box.X * 2, box.Y * 2, box.Width * 2, box.Height * 2));
    }

    [Fact]
    public void AWidePicture_CoversASquare_ScaledTheSameOnBothAxes()
    {
        // The detail's picture is a half in one color and a half in the other, so a picture squeezed into the square
        // shows both, and one that covers it, centred, shows a band of each.
        var halves = new Row(gap: 0) { Width = 400, Height = 240 };
        halves.Add(Fill(Picture, 200, 240));
        halves.Add(Fill(Mark, 200, 240));
        var (host, _) = Fly(() => Detail(child: halves));

        var first = Frame(host, 1000);
        var transform = first[IndexOf(first, Picture)].Transform;
        transform.M11.Should().BeApproximately(48f / 240, 0.0001f, "the shorter side is what covers the square");
        transform.M22.Should().Be(transform.M11);
        ShouldBe(Where(first, Picture)[0], new Rect(16, 100, 24, 48), "it is centred, and cut at the square");
        ShouldBe(Where(first, Mark)[0], new Rect(40, 100, 24, 48));
    }

    [Fact]
    public void WhatThePictureClips_IsClippedWhereItFlies()
    {
        // A clip is baked in device space when the picture is taken: one that did not move and shrink with it would cut
        // the picture where it was, or not at all. The square that flies shows the middle of the picture, so the box that
        // clips stands there, corners and all.
        var clipped = new Stack { Width = 400, Height = 240 };
        clipped.Add(new Positioned(new Box(
            new BoxStyle { Width = 240, Height = 240, Clip = true, CornerRadius = new CornerRadii(24) },
            Fill(Picture, 240, 240))) { Start = 80, Top = 0 });
        var (host, _) = Fly(() => Detail(child: clipped));

        var first = Frame(host, 1000);
        var clip = first[IndexOf(first, Picture)].Clip!.Value;
        ShouldBe(clip.Rect, Item);
        clip.Radii.TopLeft.Should().BeApproximately(24 * 48f / 240, 0.01f, "the corner shrinks with the picture");
    }

    [Fact]
    public void TheFlight_FollowsItsDestination()
    {
        var at = Header;
        var page = new Screens(() => List(), () => Detail(at: at));
        var host = Open(page);
        Frame(host, 0);
        page.Show(1);
        Frame(host, 1000);
        Frame(host, 1100);

        at = new Rect(0, 300, 400, 240);
        page.Again();
        ShouldBe(Where(Frame(host, 1150), Picture).Should().ContainSingle().Subject,
            Rect.Lerp(Item, at, Curve.Standard.Ease(0.75f)));
        Where(Frame(host, 1200), Picture).Should().Equal(at);
    }

    [Fact]
    public void AFlight_FollowsItsPath_AtTheEasedProgress()
    {
        Rect from = new(16, 400, 48, 48), to = new(200, 40, 160, 120);
        var page = new Screens(
            () => At(from, new Hero("photo-7", Fill(Thumbnail, 48, 48))),
            () => Detail(path: FlightPath.Arc, at: to));
        var host = Open(page);
        Frame(host, 0);
        page.Show(1);
        Frame(host, 1000);

        ShouldBe(Where(Frame(host, 1100), Picture).Should().ContainSingle().Subject,
            FlightPath.Arc.At(from, to, Curve.Standard.Ease(0.5f)));
    }

    // ---- the motion -----------------------------------------------------------------------------------

    [Fact]
    public void WithNoMotionOfItsOwn_AHeroFliesOnTheRoleOfTheTheme()
    {
        VisualNode Plain() => At(Header, new Hero("photo-7", Fill(Picture, 400, 240)));

        var (photon, _) = Fly(Plain);
        Frame(photon, 1000);
        ShouldBe(Where(Frame(photon, 1150), Picture)[0], Between(0.5));
        Where(Frame(photon, 1300), Picture).Should().Equal(Header);

        var (material, _) = Fly(Plain, theme: MaterialTheme.Instance);
        Frame(material, 1000);
        ShouldBe(Where(Frame(material, 1300), Picture)[0], Between(0.6));
        Where(Frame(material, 1500), Picture).Should().Equal(Header);

        var (own, _) = Fly(() => Detail(), theme: MaterialTheme.Instance);
        Frame(own, 1000);
        Where(Frame(own, 1200), Picture).Should().Equal([Header], "a Hero's own motion wins over the theme's");
    }

    [Fact]
    public void TheRole_IsTheOneOfTheThemeWhereTheHeroStands()
    {
        var (host, _) = Fly(() => new Theme(MaterialTheme.Instance, At(Header, new Hero("photo-7", Fill(Picture, 400, 240)))));
        Frame(host, 1000);

        ShouldBe(Where(Frame(host, 1300), Picture)[0], Between(0.6));
    }

    // ---- which fly ------------------------------------------------------------------------------------

    [Fact]
    public void ATagOnOneSideOnly_IsDrawnInPlaceAtOnce()
    {
        var (host, _) = Fly(() => Detail(), list: () => List("photo-8"));

        Where(Frame(host, 1000), Picture).Should().Equal(Header);
        host.NeedsRender.Should().BeFalse();
    }

    [Fact]
    public void AHeroThatStays_DoesNotFly_WhereverItsBoxGoes()
    {
        var at = Header;
        var page = new Screens(() => Detail(at: at));
        var host = Open(page);
        Frame(host, 0);
        at = new Rect(0, 20, 400, 240);
        page.Again();

        Where(Frame(host, 16), Picture).Should().Equal(at);
        host.NeedsRender.Should().BeFalse();
    }

    [Fact]
    public void APicture_KeepsTheLookOfTheControlAndTheHeaderAroundTheHero()
    {
        // A look its surroundings give a box is the box's as it stands: a picture taken without it would jump as it lands.
        Hero Shows(StyleDiff? populated = null, StyleDiff? scrolled = null, StyleDiff? collapsed = null) =>
            new("photo-7", new Box(new BoxStyle
            {
                Width = 400, Height = 240, Background = Cover,
                Populated = populated, Scrolled = scrolled, Collapsed = collapsed,
            }), TwoHundred);
        Color Flown(Func<VisualNode> detail)
        {
            var (host, _) = Fly(detail);
            var frame = Frame(host, 1000);
            return frame.Single(c => c.Kind == DrawCommandKind.FillRRect && c.Shape.Rect is { Width: 400, Height: 240 }).Paint.Color;
        }
        VisualNode Under(Pinned header) => new ScrollView(new Column(gap: 0)
        {
            header,
            new Box(new BoxStyle { Width = 400, Height = 2000 }),
        }) { Height = 600, Offset = 100 };
        var shown = new StyleDiff { Background = Picture };

        var look = Picture.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        Flown(() => At(Header, Shows(populated: shown))).Should().NotBe(look, "no control is around it");
        Flown(() => new ControlNode(At(Header, Shows(populated: shown)), populated: true)).Should().Be(look, "its control holds text");
        Flown(() => Under(new Pinned(Shows(scrolled: shown)))).Should().Be(look, "the page is scrolled under it");
        Flown(() => Under(new Pinned(Shows(collapsed: shown)) { CollapseExtent = 100 })).Should().Be(look, "its header has collapsed");
    }

    [Fact]
    public void AHeroInsideAnother_FliesInItsPicture_AndOnItsOwnWhenTheOuterOneHasNoMatch()
    {
        VisualNode Card(bool named, Rect box, ColorToken photo)
        {
            VisualNode card = new Box(new BoxStyle { Width = box.Width, Height = box.Height, Background = Cover },
                new Hero("photo-7", Fill(photo, 24, 24), TwoHundred));
            return At(box, named ? new Hero("card-7", card, TwoHundred) : card);
        }

        var (both, _) = Fly(() => Card(true, Header, Picture), list: () => Card(true, Item, Thumbnail));
        var first = Frame(both, 1000);
        Where(first, Cover).Should().ContainSingle("the card flies");
        Where(first, Picture).Should().ContainSingle("the photo is part of the card's picture, and flies in nothing else");
        first[IndexOf(first, Picture)].Transform.M11.Should().BeApproximately(48f / 240, 0.0001f);

        var (inner, _) = Fly(() => Card(false, Header, Picture), list: () => Card(true, Item, Thumbnail));
        var alone = Frame(inner, 1000);
        Where(alone, Cover).Should().Equal([Header], "a card nothing matches is drawn in place");
        ShouldBe(Where(alone, Picture).Should().ContainSingle().Subject, new Rect(16, 100, 24, 24));
    }

    [Fact]
    public void AFlightTurned_StartsFromWhereItWas()
    {
        var page = new Screens(
            () => At(Item, new Hero("photo-7", Fill(Thumbnail, 48, 48), TwoHundred)),
            () => Detail());
        var host = Open(page);
        Frame(host, 0);
        page.Show(1);
        Frame(host, 1000);
        Frame(host, 1100);

        page.Show(0);
        var turned = Frame(host, 1100);
        Where(turned, Picture).Should().BeEmpty("the detail is gone");
        ShouldBe(Where(turned, Thumbnail).Should().ContainSingle().Subject, Between(0.5));
        Where(Frame(host, 1300), Thumbnail).Should().Equal(Item);
        host.NeedsRender.Should().BeFalse();
    }

    [Fact]
    public void AFlightWhoseDestinationLeaves_IsOver()
    {
        var page = new Screens(() => List(), () => Detail(), () => Fill(Mark, 10, 10));
        var host = Open(page);
        Frame(host, 0);
        page.Show(1);
        Frame(host, 1000);
        page.Show(2);

        Where(Frame(host, 1016), Picture).Should().BeEmpty();
        host.NeedsRender.Should().BeFalse();
    }

    [Fact]
    public void AHeroALayerShowed_FliesWhenTheLayerCloses_ThoughItLeavesAtTheFramesEnd()
    {
        // A layer's tree is taken out when the frame that did not show it ends, after the page was drawn.
        var open = true;
        var page = new Screens(() =>
        {
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            stack.Add(new Overlay(List(), open: open, motion: new TransitionSpec(StyleChannels.Opacity, 100)));
            if (!open) stack.Add(Detail());
            return stack;
        });
        var host = Open(page);
        Where(Frame(host, 0), Thumbnail).Should().Equal(Item);
        open = false;
        page.Again();

        ShouldBe(Where(Frame(host, 1000), Picture).Should().ContainSingle().Subject, Item);
    }

    [Fact]
    public void ALayerThatPlaysItsExit_FadesWithoutTheHeroesThatFlyOutOfIt()
    {
        // The dialog holds a picture in a card that flies too, between its ground and a mark over it: the card and the picture
        // leave for places of their own, and what is painted before and after them is left to fade.
        var card = At(Item, new Hero("card", Fill(Cover, 200, 200, new Hero("photo-7", Fill(Thumbnail, 48, 48))), TwoHundred));
        var dialog = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        dialog.Add(Filling(Mark));
        dialog.Add(card);
        dialog.Add(At(new Rect(0, 500, 20, 20), Fill(Mark, 20, 20)));
        var (host, _) = Fly(() =>
        {
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            stack.Add(Detail());
            stack.Add(At(new Rect(0, 300, 100, 100), new Hero("card", Fill(Picture, 100, 100), TwoHundred)));
            return stack;
        }, () =>
        {
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            for (var i = 0; i < 9; i++) stack.Add(Fill(Cover, 0, 0));
            stack.Add(new Overlay(new Presence(dialog)));
            return stack;
        });

        var first = Frame(host, 516);

        OpacityOf(first, Mark).Should().Be(1, "the exit starts here");
        var next = Frame(host, 566);
        Where(next, Mark).Should().HaveCount(2, "the dialog fades, with what stands over the card");
        OpacityOf(next, Mark).Should().BeInRange(0.01f, 0.99f);
        foreach (var frame in new[] { first, next })
        {
            Where(frame, Cover).Should().BeEmpty("the card is in flight");
            Where(frame, Thumbnail).Should().BeEmpty("and so is the picture");
            Where(frame, Picture).Should().HaveCount(2);
        }
    }

    [Theory]
    [InlineData(false, "photo-8")]
    [InlineData(true, "photo-7")]
    public void ALayerThatPlaysItsExit_KeepsAHeroThatFliesNowhere(bool reduced, string tag)
    {
        var (host, _) = Fly(() => Detail(), () => new Overlay(new Presence(List(tag))), reduced: reduced);
        Frame(host, 516);

        Where(Frame(host, 566), Thumbnail).Should().ContainSingle("it fades with the layer it stands in");
    }

    // ---- what it takes from the page ------------------------------------------------------------------

    [Fact]
    public void DuringAFlight_TheArrivingHeroKeepsItsPlaceItsInputAndItsSemantics()
    {
        var presses = 0;
        var (host, _) = Fly(() => Detail(child: new Pressable(Fill(Picture, 400, 240), () => presses++, label: "Open")));
        Frame(host, 1000);
        Frame(host, 1100);

        host.PressDown(390, 230);
        host.PressUp(390, 230);
        presses.Should().Be(1, "a press inside its box reaches it");
        SemanticsTree.Collect(host.LastFrame!).Count(node => node.Label == "Open").Should().Be(1,
            "it is where it stands, and the picture in flight is nothing to a screen reader");
    }

    [Fact]
    public void AFlight_IsDrawnOverAnOpenLayer()
    {
        var (host, _) = Fly(() =>
        {
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            stack.Add(Detail());
            stack.Add(new Overlay(Fill(Cover, 400, 600)));
            return stack;
        });
        var first = Frame(host, 1000);

        IndexOf(first, Cover).Should().BeGreaterThan(-1);
        IndexOf(first, Picture).Should().BeGreaterThan(IndexOf(first, Cover));
    }

    // ---- Reduce Motion --------------------------------------------------------------------------------

    [Fact]
    public void WithReduceMotion_TheArrivingHeroFadesInAtItsPlace_AndNoBuilderIsAsked()
    {
        var asked = 0;
        var (host, _) = Fly(() => Detail(shuttle: s => { asked++; return s.To; }, placeholder: p => { asked++; return p.Child; }),
            reduced: true);

        foreach (var (time, opacity) in new[] { (1000f, 0f), (1060f, Curve.Standard.Ease(0.5f)) })
        {
            var frame = Frame(host, time);
            Where(frame, Picture).Should().Equal([Header], "it does not move");
            OpacityOf(frame, Picture).Should().BeApproximately(opacity, 0.0001f);
        }
        var landed = Frame(host, 1120);
        OpacityOf(landed, Picture).Should().Be(1);
        landed.Should().NotContain(command => command.Kind == DrawCommandKind.BeginLayer);
        asked.Should().Be(0);
    }

    [Fact]
    public void ReduceMotionTurnedOnMidFlight_TakesTheShuttleAndThePlaceholderAway()
    {
        var (host, _) = Fly(() => Detail(new MotionSpec(300, Curve.Standard), placeholder: _ => Filling(Cover)));
        Frame(host, 1000);
        Where(Frame(host, 1100), Cover).Should().Equal(Header);

        host.Settings = host.Settings with { ReducedMotion = true };
        var frame = Frame(host, 1110);
        Where(frame, Picture).Should().Equal(Header);
        OpacityOf(frame, Picture).Should().Be(0, "the fade starts at the frame that reads the setting");
        Where(frame, Cover).Should().BeEmpty();
        OpacityOf(Frame(host, 1230), Picture).Should().Be(1);
    }

    // ---- the builders ---------------------------------------------------------------------------------

    [Fact]
    public void AnAnswerThatNeedsItsRoom_IsWholeInTheFirstFrameThatShowsIt()
    {
        var (host, _) = Fly(() => Detail(
            shuttle: s => new LayoutBuilder(_ => s.From),
            placeholder: _ => new Canvas(painter =>
                painter.FillRect(new Rect(0, 0, painter.Size.Width, painter.Size.Height), Mark))));

        var first = Frame(host, 1000);

        ShouldBe(Where(first, Thumbnail).Should().ContainSingle("the builder is told the room in flight").Subject, Item);
        ShouldBe(Where(first, Mark).Should().ContainSingle("the canvas fills the Hero's place").Subject, Header);
    }

    [Fact]
    public void AShuttleBuilder_IsHandedTheProgressAndTheSizeOfEachFrame()
    {
        var handed = new List<(double Progress, Size Size)>();
        var (host, page) = Fly(() => Detail(shuttle: s => { handed.Add((s.Progress, s.Size)); return Filling(Mark); }));
        ShouldBe(Where(Frame(host, 1000), Mark).Should().ContainSingle().Subject, Item);
        var builds = page.Builds;
        var half = Frame(host, 1100);
        Frame(host, 1100);
        var landed = Frame(host, 1200);

        var eased = (double)Curve.Standard.Ease(0.5f);
        handed.Should().HaveCount(2, "a frame at the time of the last asks nothing again, and the landing asks nothing");
        handed[0].Should().Be((0d, new Size(48, 48)));
        handed[1].Progress.Should().BeApproximately(eased, 1e-6);
        handed[1].Size.Should().Be(new Size(Between(0.5).Width, Between(0.5).Height));
        ShouldBe(Where(half, Mark).Should().ContainSingle("the answer fills the box in flight").Subject, Between(0.5));
        Where(half, Picture).Should().BeEmpty("the builder draws the flight");
        Where(landed, Mark).Should().BeEmpty();
        page.Builds.Should().Be(builds, "a flight builds no component of the page");
    }

    [Fact]
    public void ACrossfade_DrawsBothPicturesOverTheBoxInFlight()
    {
        VisualNode Crossfade(HeroShuttle shuttle)
        {
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            stack.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Opacity = 1 - (float)shuttle.Progress }, shuttle.From));
            stack.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Opacity = (float)shuttle.Progress }, shuttle.To));
            return stack;
        }

        var (host, _) = Fly(() => Detail(shuttle: Crossfade));
        ShouldBe(Where(Frame(host, 1000), Thumbnail).Should().ContainSingle("the picture of the one that left").Subject, Item);

        var late = Frame(host, 1190);
        OpacityOf(late, Picture).Should().BeGreaterThan(0.9f);
        OpacityOf(late, Thumbnail).Should().BeLessThan(0.1f);
        ShouldBe(Where(late, Picture)[0], Between(0.95));
        ShouldBe(Where(late, Thumbnail)[0], Between(0.95));
    }

    [Fact]
    public void TheDepartedHerosBuilder_DrawsTheFlight_WhenTheArrivingOneHasNone()
    {
        var (host, _) = Fly(() => Detail(), list: () => List(shuttle: _ => Filling(Mark)));
        Where(Frame(host, 1000), Mark).Should().ContainSingle();

        var (own, _) = Fly(() => Detail(shuttle: _ => Filling(Cover)), list: () => List(shuttle: _ => Filling(Mark)));
        var first = Frame(own, 1000);
        Where(first, Cover).Should().ContainSingle("the arriving Hero's builder comes first");
        Where(first, Mark).Should().BeEmpty();
    }

    [Fact]
    public void ABuilderThatThrows_IsReported_AndThePictureFliesOn()
    {
        var failures = new List<Exception>();
        var asked = 0;
        var page = new Screens(() => List(), () => Detail(
            shuttle: s => ++asked == 2 ? throw new InvalidOperationException("no shuttle") : Filling(Mark),
            placeholder: _ => throw new InvalidOperationException("no placeholder")));
        var boundary = new ComponentBoundary { Report = (_, error) => failures.Add(error) };
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 600, boundary: boundary);
        Frame(host, 0);
        page.Show(1);

        Where(Frame(host, 1000), Mark).Should().ContainSingle();
        ShouldBe(Where(Frame(host, 1100), Picture).Should().ContainSingle().Subject, Between(0.5));
        ShouldBe(Where(Frame(host, 1150), Picture).Should().ContainSingle().Subject, Between(0.75));
        Where(Frame(host, 1200), Picture).Should().Equal(Header);
        failures.Select(error => error.Message).Should().BeEquivalentTo(["no placeholder", "no shuttle"]);
    }

    [Fact]
    public void APathThatThrows_IsReported_AndTheFlightGoesOnStraight()
    {
        var failures = new List<string>();
        var page = new Screens(() => List(),
            () => Detail(path: new FlightPath((_, _, _) => throw new InvalidOperationException("no way"))));
        var boundary = new ComponentBoundary { Report = (_, error) => failures.Add(error.Message) };
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 600, boundary: boundary);
        Frame(host, 0);
        page.Show(1);

        ShouldBe(Where(Frame(host, 1000), Picture).Should().ContainSingle().Subject, Item);
        ShouldBe(Where(Frame(host, 1100), Picture).Should().ContainSingle().Subject, Between(0.5));
        Where(Frame(host, 1200), Picture).Should().Equal(Header);
        failures.Should().Equal("no way");
        boundary.Contained.Should().ContainSingle("a run that lost a path is not a clean one");
    }

    [Fact]
    public void AnAnswer_IsLaidOutInTheWindowOfThePage_WhateverTheRoomItIsGiven()
    {
        // The window is 400 wide and the boxes are narrower: an arm is the window's to choose, and so is a share of it.
        var narrow = new Counter(Thumbnail, 20, 20);
        var wide = new Counter(Mark, 20, 20);
        var (host, _) = Fly(() => Detail(at: new Rect(0, 0, 200, 120),
            shuttle: _ => new AdaptiveNode(narrow, wide) { MediumFrom = 300 },
            placeholder: _ => new Box(new BoxStyle { Width = SizeValue.WindowMinus(300), Height = 20, Background = Cover })));

        foreach (var ms in (float[])[1000, 1100])
        {
            var frame = Frame(host, ms);
            Where(frame, Mark).Should().ContainSingle("the page's window is past the threshold, at every size of the flight");
            Where(frame, Thumbnail).Should().BeEmpty();
            Where(frame, Cover).Should().ContainSingle().Subject.Width.Should().Be(100);
        }
        (narrow.Mounted, wide.Mounted, wide.Left).Should().Be((0, 1, 0), "the arm that is drawn is the one that is built and kept");
    }

    /// <summary>A component that remembers: it counts what it was told, and is pressed.</summary>
    private sealed class Counter(ColorToken color, float width, float height) : StatefulComponent
    {
        public int Mounted { get; private set; }
        public int Left { get; private set; }
        public int Presses { get; private set; }

        protected override void OnMount() => Mounted++;
        protected override void OnUnmount() => Left++;
        public override VisualNode Build(ComponentContext context) =>
            new Pressable(Fill(color, width, height), () => Presses++, label: "Counter");
    }

    [Fact]
    public void APlaceholder_StandsAtThePlace_WhileTheChildKeepsItsState()
    {
        var asked = new List<Size>();
        var counter = new Counter(Picture, 400, 240);
        var (host, _) = Fly(() => Detail(child: counter,
            placeholder: p => { asked.Add(p.Size); return Fill(Cover, p.Size.Width, p.Size.Height); }));

        Frame(host, 1000);
        var half = Frame(host, 1100);
        Where(half, Cover).Should().Equal(Header);
        Where(half, Picture).Should().ContainSingle("the child is drawn by the flight alone");
        host.PressDown(390, 230);
        host.PressUp(390, 230);

        var landed = Frame(host, 1200);
        Where(landed, Cover).Should().BeEmpty();
        Where(landed, Picture).Should().Equal(Header);
        asked.Should().Equal(new Size(400, 240));
        (counter.Mounted, counter.Left, counter.Presses).Should().Be((1, 0, 1));
    }

    [Fact]
    public void WhatThePageDrawsOverTheHero_IsDrawnOverItsPlaceholder()
    {
        var (host, _) = Fly(() =>
        {
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            stack.Add(Fill(Thumbnail, 400, 600));
            stack.Add(Detail(placeholder: _ => Filling(Cover)));
            stack.Add(Fill(Mark, 40, 40));
            return stack;
        });
        Frame(host, 1000);
        var half = Frame(host, 1100);

        new[] { Thumbnail, Cover, Mark, Picture }.Select(color => IndexOf(half, color)).Should().BeInAscendingOrder();
    }

    [Fact]
    public void APlaceholderInAScroller_IsCutWhereTheHeroIs()
    {
        var (host, _) = Fly(() => new Box(new BoxStyle { Width = 400, Height = 100, Clip = true },
            Detail(placeholder: _ => Filling(Cover))));
        Frame(host, 1000);

        Where(Frame(host, 1100), Cover).Should().Equal(new Rect(0, 0, 400, 100));
    }

    [Fact]
    public void AComponentInAnAnswer_KeepsItsState_AndLeavesWithTheFlight()
    {
        var made = new List<Counter>();
        VisualNode Made()
        {
            var counter = new Counter(Mark, 20, 20);
            made.Add(counter);
            return counter;
        }

        var (host, _) = Fly(() => Detail(shuttle: _ => Made()));
        Frame(host, 1000);
        Frame(host, 1100);
        made.Should().HaveCount(2);
        made.Sum(counter => counter.Mounted).Should().Be(1, "the first is kept, and handed what the next was built with");
        made.Sum(counter => counter.Left).Should().Be(0);
        Frame(host, 1200);
        made.Sum(counter => counter.Left).Should().Be(1);
    }

    [Fact]
    public void AnAnswer_IsDrawnInTheLookWhereTheHeroStands()
    {
        // A text that states no color takes the one of the boxes above the Hero, as it would in the Hero's place.
        var (host, _) = Fly(() => new Box(new BoxStyle { Foreground = Mark },
            Detail(shuttle: _ => new Text("Seven", TypeRole.BodyM))));

        // With no rasterizer a text is a bar of its ink, faded.
        var ink = Mark.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);
        Frame(host, 1000).Should().Contain(command => command.Paint.Color == ink);
    }

    [Fact]
    public void AnAnswer_IsMeasuredInTheLookWhereTheHeroStands()
    {
        // A text that names no role takes the one around the Hero, so the box that hugs it is as tall as that role's line.
        float HeightIn(TypeRole role)
        {
            var (host, _) = Fly(() => new Box(new BoxStyle { Content = new ContentStyle { Role = role } },
                Detail(shuttle: _ => At(new Rect(0, 0, 0, 0), new Box(new BoxStyle { Background = Mark }, new Text("Seven"))))));
            Frame(host, 1000);
            return Where(Frame(host, 1100), Mark).Should().ContainSingle().Subject.Height;
        }

        HeightIn(TypeRole.Display).Should().BeGreaterThan(HeightIn(TypeRole.BodyM) * 1.3f);
    }

    [Fact]
    public void AnAnswerThatStatesNoSize_FillsTheBoxInFlight()
    {
        var (host, _) = Fly(() => Detail(shuttle: _ => new Box(new BoxStyle { Background = Mark })));
        Frame(host, 1000);

        ShouldBe(Where(Frame(host, 1100), Mark).Should().ContainSingle().Subject, Between(0.5));
    }

    /// <summary>A component that fills its room with the color of the theme it is built under.</summary>
    private sealed class Themed : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Filling(context.Theme.Colors(Variant.Primary).Base);
    }

    [Fact]
    public void AComponentInAnAnswer_ReadsTheThemeWhereTheHeroStands()
    {
        var (host, _) = Fly(() => new Theme(MaterialTheme.Instance, Detail(shuttle: _ => new Themed())));

        ShouldBe(Where(Frame(host, 1000), MaterialTheme.Instance.Colors(Variant.Primary).Base)
            .Should().ContainSingle().Subject, Item);
    }

    [Fact]
    public void TwoPicturesOfOneScreen_FlyTogether_EachToItsPlace()
    {
        // The place of each is drawn over again in one frame, with more or fewer commands than it had, and neither may
        // take the other's, or what is drawn between and after them.
        Rect second = new(16, 200, 48, 48), below = new(0, 300, 400, 240);
        VisualNode Both(Rect first, Rect last, VisualNode one, VisualNode two, bool stands)
        {
            Func<HeroPlaceholder, VisualNode>? ground = stands
                ? _ => new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Cover }, Fill(Cover, 9, 9))
                : null;
            var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            stack.Add(At(first, new Hero("one", one, TwoHundred, placeholder: ground)));
            stack.Add(At(new Rect(0, 260, 7, 7), Fill(Thumbnail, 7, 7)));
            stack.Add(At(last, new Hero("two", two, TwoHundred)));
            stack.Add(At(new Rect(0, 580, 5, 5), Fill(Thumbnail, 5, 5)));
            return stack;
        }

        var (host, _) = Fly(() => Both(Header, below, Fill(Picture, 400, 240), Fill(Mark, 400, 240), stands: true),
            list: () => Both(Item, second, Fill(Thumbnail, 48, 48), Fill(Thumbnail, 48, 48), stands: false));

        var first = Frame(host, 1000);
        ShouldBe(Where(first, Picture).Should().ContainSingle().Subject, Item);
        ShouldBe(Where(first, Mark).Should().ContainSingle().Subject, second);
        Where(first, Cover).Should().HaveCount(2);
        Where(first, Thumbnail).Should().Equal([new Rect(0, 260, 7, 7), new Rect(0, 580, 5, 5)], "the rest of the page is whole");
        var landed = Frame(host, 1200);
        Where(landed, Picture).Should().Equal(Header);
        Where(landed, Mark).Should().Equal(below);
    }

    [Fact]
    public void ATagTwoHeroesOfTheScreenCarry_DoesNotFly()
    {
        var heard = new List<string>();
        var before = DevelopmentNotices.Sink;
        DevelopmentNotices.Sink = heard.Add;
        try
        {
            var (host, _) = Fly(() =>
            {
                var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
                stack.Add(Detail());
                stack.Add(Detail(at: new Rect(0, 300, 400, 240)));
                return stack;
            });

            Where(Frame(host, 1000), Picture).Should().Equal(Header, new Rect(0, 300, 400, 240));
            host.NeedsRender.Should().BeFalse();
            heard.Where(notice => notice.Contains("photo-7", StringComparison.Ordinal)).Should().ContainSingle();
        }
        finally
        {
            DevelopmentNotices.Sink = before;
        }
    }

    [Fact]
    public void APictureKeptPastItsFlight_DrawsNothing()
    {
        VisualNode? kept = null;
        var page = new Screens(() => List(), () => Detail(shuttle: s => kept = s.To), () => new Box(
            new BoxStyle { Width = 100, Height = 100 }, kept));
        var host = Open(page);
        Frame(host, 0);
        page.Show(1);
        Where(Frame(host, 1000), Picture).Should().ContainSingle();
        page.Show(2);

        Where(Frame(host, 1016), Picture).Should().BeEmpty();
    }

    [Fact]
    public void AHeroTheHostTookDown_LeavesNothingMounted()
    {
        var counter = new Counter(Mark, 20, 20);
        var (host, _) = Fly(() => Detail(shuttle: _ => counter));
        Frame(host, 1000);
        host.Unmount();

        (counter.Mounted, counter.Left).Should().Be((1, 1));
    }

    [Fact]
    public void AHostTakenDownInMidFlight_DrawsItsPageAgain_WithNothingInFlight()
    {
        var (host, page) = Fly(() => Detail());
        Frame(host, 1000);
        host.Unmount();
        page.Again();

        Where(Frame(host, 1100), Picture).Should().Equal(Header);
        host.NeedsRender.Should().BeFalse();
    }

    [Fact]
    public void TheFramesTreeIsRecycled_AndThePictureOfTheOneThatLeftIsWhole()
    {
        // A host in production hands each frame's nodes to the next: the picture of the Hero that left is taken from the
        // frame before, whose nodes are still its own.
        var page = new Screens(() => List(), () => Detail(shuttle: s => s.From));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 600) { RecycleFrames = true };
        for (var time = 0; time < 64; time += 16)
        {
            page.Again();
            Frame(host, time);
        }
        page.Show(1);

        ShouldBe(Where(Frame(host, 1000), Thumbnail).Should().ContainSingle().Subject, Item);
        Frame(host, 1016);
        ShouldBe(Where(Frame(host, 1100), Thumbnail).Should().ContainSingle().Subject, Between(0.5));
    }
}
