using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A state changes a box's corners and its own size on Photon (#2569): the box keeps the place layout gave it at rest, its
/// rectangle takes the state's size about that rectangle's centre, and its fill, border, shadow, clip and focus ring are
/// drawn with the state's corners, gliding on the geometry channel. The web half is <c>StateShapeRealizerTests</c>.
/// </summary>
public class StateShapeNativeTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static ColorToken Solid(byte r) => new(Color.FromRgb(r, 0x40, 0x60));

    private static readonly ColorToken Surface = Solid(0x10), Handle = Solid(0x20), Dot = Solid(0x30), Line = Solid(0x40);
    private static readonly ColorToken Before = Solid(0x50), After = Solid(0x60);

    private static TransitionSpec Linear(StyleChannels channels) => new(channels, 100) { Easing = new Curve(0, 0, 1, 1) };

    private static PhotonHost Host(VisualNode root, bool reducedMotion = false) =>
        new(root, Theme, TestSettings.Light with { ReducedMotion = reducedMotion }, 300, 200) { SmoothScroll = false };

    private static DrawCommand[] Frame(PhotonHost host, float timeMs = 0)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        return builder.Build().Commands.ToArray();
    }

    private static DrawCommand[] Frame(VisualNode root) => Frame(Host(root));

    private static DrawCommand Fill(DrawCommand[] frame, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        return frame.Single(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == color);
    }

    private static Rect Drawn(DrawCommand[] frame, ColorToken token) => Fill(frame, token).Shape.Rect;

    /// <summary>A 40 high box whose corners are full at rest and 8 when pressed.</summary>
    private static Box Squaring(TransitionSpec? transition = null, StyleDiff? pressed = null) => new(new BoxStyle
    {
        Width = 80,
        Height = 40,
        CornerRadius = new CornerRadii(999),
        Background = Surface,
        Border = new Border(1, Line),
        Elevation = 1,
        Transition = transition,
        Pressed = pressed ?? new StyleDiff { CornerRadius = new CornerRadii(8) },
    });

    private static Pressable Control(VisualNode child) => new(child, () => { }) { Label = "Control" };

    /// <summary>The spec's switch: a 52 by 32 track holding, 8 from its top and start, a 16 handle that is 28 when
    /// pressed, with an 8 by 8 box centred in it.</summary>
    private static Box Track(TransitionSpec? transition = null, float resting = 16)
    {
        var centre = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        centre.Add(new Box(new BoxStyle { Width = 8, Height = 8, Background = Dot }));
        return new Box(new BoxStyle { Width = 52, Height = 32, Padding = EdgeInsets.All(8), Background = Surface },
            new Box(new BoxStyle
            {
                Width = resting,
                Height = resting,
                Background = Handle,
                Transition = transition,
                Pressed = new StyleDiff { Width = 28, Height = 28 },
            }, centre));
    }

    [Fact]
    public void APicturedPress_DrawsTheStatesCorners_InFillBorderAndShadow()
    {
        var pressed = Frame(new Simulated(SimulatedState.Pressed, Control(Squaring())));
        var stated = Frame(Control(new Box(new BoxStyle
        {
            Width = 80, Height = 40, CornerRadius = new CornerRadii(8), Background = Surface,
            Border = new Border(1, Line), Elevation = 1,
        })));

        Fill(pressed, Surface).Shape.Radii.Should().Be(new CornerRadii(8));
        pressed.Single(c => c.Kind == DrawCommandKind.Border).Shape.Radii.Should()
            .Be(stated.Single(c => c.Kind == DrawCommandKind.Border).Shape.Radii);
        pressed.Single(c => c.Kind == DrawCommandKind.ShadowRRect).Shape.Radii.Should()
            .Be(stated.Single(c => c.Kind == DrawCommandKind.ShadowRRect).Shape.Radii);
    }

    [Fact]
    public void AtRest_AFullCornerIsHeldToHalfTheShorterSide()
    {
        Fill(Frame(Control(Squaring())), Surface).Shape.Radii.Should().Be(new CornerRadii(20));
    }

    [Fact]
    public void ACornerUnderAPressWhileAHoverSizesTheBox_IsHalfTheSideDrawn()
    {
        var host = Host(Control(new Box(new BoxStyle
        {
            Width = 16,
            Height = 16,
            Background = Surface,
            Hover = new StyleDiff { Width = 28, Height = 28 },
            Pressed = new StyleDiff { CornerRadius = new CornerRadii(999) },
        })));
        Frame(host, 0);
        host.PointerMove(8, 8);
        host.PressDown(8, 8);

        var fill = Fill(Frame(host, 1000), Surface).Shape;

        fill.Rect.Should().Be(new Rect(-6, -6, 28, 28));
        fill.Radii.Should().Be(new CornerRadii(14));
    }

    [Fact]
    public void AClippingBox_ClipsWithTheStatesCorners()
    {
        var box = new Box(Squaring().Style with { Clip = true },
            new Box(new BoxStyle { Width = 10, Height = 10, Background = Dot }));

        var frame = Frame(new Simulated(SimulatedState.Pressed, Control(box)));

        Fill(frame, Dot).Clip!.Value.Radii.Should().Be(new CornerRadii(8));
    }

    [Fact]
    public void FullCornersGlidingToSmallOnes_AreHalfWayHalfWay()
    {
        var host = Host(Control(Squaring(Linear(StyleChannels.Size))));
        Frame(host, 0);
        host.PressDown(10, 10);
        Frame(host, 1000);

        Fill(Frame(host, 1050), Surface).Shape.Radii.Should().Be(new CornerRadii(14), "20 and 8, half way");
        Fill(Frame(host, 1100), Surface).Shape.Radii.Should().Be(new CornerRadii(8));
    }

    [Fact]
    public void APressedHandle_IsDrawnAboutItsRestingCentre_AndTheTrackStays()
    {
        var frame = Frame(new Simulated(SimulatedState.Pressed, Control(Track())));

        Drawn(frame, Surface).Should().Be(new Rect(0, 0, 52, 32));
        Drawn(frame, Handle).Should().Be(new Rect(2, 2, 28, 28));
        Drawn(frame, Dot).Should().Be(new Rect(12, 12, 8, 8), "what the box holds is laid out in the new rectangle");
    }

    /// <summary>A fill that is a brush (#2528) is painted over the rectangle and the corners the state draws: a gradient's
    /// line runs across the resized box, and every layer of a layered brush takes its shape.</summary>
    [Fact]
    public void AResizedBox_PaintsItsGradientAndItsLayersOverTheStatesRectangle()
    {
        var box = new Box(new BoxStyle
        {
            Width = 16, Height = 16, CornerRadius = new CornerRadii(999),
            Background = Brush.Linear(GradientDirection.ToRight, Handle, Dot),
            Pressed = new StyleDiff
            {
                Width = 28, Height = 28, CornerRadius = new CornerRadii(10),
                Background = Brush.Layered(Before, Brush.Linear(GradientDirection.ToRight, After, Line)),
            },
        });
        var page = new Box(new BoxStyle { Width = 52, Height = 32, Padding = new EdgeInsets(8, 8, 0, 0) }, box);
        static DrawCommand Gradient(DrawCommand[] frame) => frame.Single(c => c.Paint.Kind == PaintKind.LinearGradient);
        static void Spans(DrawCommand fill, Rect rect, float radius)
        {
            fill.Shape.Rect.Should().Be(rect);
            fill.Shape.Radii.TopLeft.Should().Be(radius);
        }

        var rest = Gradient(Frame(Control(page)));
        Spans(rest, new Rect(8, 8, 16, 16), 8);
        (rest.Paint.GradientStart.X, rest.Paint.GradientEnd.X).Should().Be((8f, 24f));

        var frame = Frame(new Simulated(SimulatedState.Pressed, Control(page)));
        var over = Gradient(frame);
        Spans(over, new Rect(2, 2, 28, 28), 10);
        (over.Paint.GradientStart.X, over.Paint.GradientEnd.X).Should().Be((2f, 30f));
        Spans(Fill(frame, Before), new Rect(2, 2, 28, 28), 10);
    }

    /// <summary>
    /// The cross-pin with the browser (#2569): the sample's switch, two in a row as its <c>/control-states</c> screen draws
    /// them, measured from the first track's corner. <c>control-states.spec.ts</c> reads the same numbers off the page.
    /// </summary>
    [Fact]
    public void TheSwitchsHandleAndItsSiblings_StandWhereTheBrowserDrawsThem()
    {
        Pressable Switch(ColorToken track, ColorToken handle)
        {
            var row = new Row { Width = SizeValue.Fill, Height = SizeValue.Fill, Cross = CrossAlign.Center };
            row.Add(new Box(new BoxStyle
            {
                Width = 16, Height = 16, CornerRadius = new CornerRadii(999), Background = handle,
                Pressed = new StyleDiff { Width = 28, Height = 28 },
            }));
            return Control(new Box(new BoxStyle
            {
                Width = 52, Height = 32, Padding = EdgeInsets.Symmetric(8, 0), Background = track,
            }, row));
        }
        var page = new Row(gap: Space.S4) { Cross = CrossAlign.Center };
        page.Add(Switch(Surface, Handle));
        page.Add(Switch(Before, After));
        var host = Host(page);

        var rest = Frame(host, 0);
        var origin = Drawn(rest, Surface);
        Rect From(DrawCommand[] frame, ColorToken token)
        {
            var rect = Drawn(frame, token);
            return new Rect(rect.X - origin.X, rect.Y - origin.Y, rect.Width, rect.Height);
        }
        From(rest, Surface).Should().Be(new Rect(0, 0, 52, 32));
        From(rest, Handle).Should().Be(new Rect(8, 8, 16, 16));
        From(rest, Before).Should().Be(new Rect(68, 0, 52, 32));
        From(rest, After).Should().Be(new Rect(76, 8, 16, 16));

        host.PressDown(origin.X + 16, origin.Y + 16);
        var pressed = Frame(host, 1000);
        From(pressed, Surface).Should().Be(new Rect(0, 0, 52, 32));
        From(pressed, Handle).Should().Be(new Rect(2, 2, 28, 28));
        From(pressed, Before).Should().Be(new Rect(68, 0, 52, 32));
        From(pressed, After).Should().Be(new Rect(76, 8, 16, 16));
    }

    [Fact]
    public void TheGoldensOfAPressedHandle_OnBothTargets()
    {
        var pressed = new Simulated(SimulatedState.Pressed, Control(Track()));

        using var photon = new PhotonTester(Theme, width: 52, height: 32);
        photon.Pump(pressed);
        GoldenImage.Match(52, 32, photon.ReadPixelsSrgb(), "state-shapes-pressed-handle");

        using var web = new ComponentTester(Theme, width: 52);
        web.Pump(pressed);
        GoldenImage.MatchText(web.Html.Replace("><", ">\n<", StringComparison.Ordinal) + "\n"
            + web.Css.Replace("}", "}\n", StringComparison.Ordinal), "state-shapes-pressed-handle-web");
        // Material's pressed handle, 28: the 16 its slot holds and the 12 the press adds.
        web.Css.Should().Contain("{width:calc(100% + 12px)}").And.Contain("{height:calc(100% + 12px)}");
    }

    [Fact]
    public void APressedHandle_LeavesItsControlsHitRegionWhereItWas()
    {
        var host = Host(Control(Track()));
        List<Rect> Regions(float timeMs) =>
            host.RenderFrame(new DisplayListBuilder(), timeMs).HitRegions.Select(region => region.Bounds).ToList();
        var rest = Regions(0);

        host.PressDown(26, 16);

        // The 48 high touch target about the 32 high track, which the pressed handle leaves alone.
        rest.Should().Equal(new Rect(0, -8, 52, 48));
        Regions(1000).Should().Equal(rest);

        // A surface the state itself sizes: the region stays at the resting size, grown to the touch target, and not at the
        // 80 the box is drawn with. The handle above never leaves its track, so it could not tell the two apart.
        var surface = Host(Control(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Surface,
            Pressed = new StyleDiff { Width = 80, Height = 80 },
        })));
        List<Rect> Around(float timeMs) =>
            surface.RenderFrame(new DisplayListBuilder(), timeMs).HitRegions.Select(region => region.Bounds).ToList();
        Around(0).Should().Equal(new Rect(-4, -4, 48, 48));

        surface.PressDown(20, 20);

        Drawn(Frame(surface, 1000), Surface).Should().Be(new Rect(-20, -20, 80, 80), "the press is on the surface");
        Around(1000).Should().Equal(new Rect(-4, -4, 48, 48));
    }

    [Fact]
    public void AHandleHalfWay_Is22_AndGlidesBackFromWhereItIs()
    {
        var host = Host(Control(Track(Linear(StyleChannels.Size))));
        Drawn(Frame(host, 0), Handle).Should().Be(new Rect(8, 8, 16, 16));
        host.PressDown(26, 16);
        Frame(host, 1000);

        Drawn(Frame(host, 1050), Handle).Should().Be(new Rect(5, 5, 22, 22));
        host.PressUp(26, 16);
        Drawn(Frame(host, 1050), Handle).Should().Be(new Rect(5, 5, 22, 22), "the glide back starts from what is drawn");
        // Sent back half way, it takes half of its 100 ms back, as a browser reverses a transition (#3012): 19 at 25 ms.
        // 19 about (16, 16) is 6.5 to 25.5, and a fill's edges are drawn on whole device pixels, half going up (#1344).
        Drawn(Frame(host, 1075), Handle).Should().Be(new Rect(7, 7, 19, 19));
        Drawn(Frame(host, 1100), Handle).Should().Be(new Rect(8, 8, 16, 16));
    }

    /// <summary>The spec's switch, whose handle rests at <see cref="Resting"/>.</summary>
    private sealed class Resizing : StatelessComponent
    {
        public float Resting = 16;

        public override VisualNode Build(ComponentContext context) =>
            Control(Track(Linear(StyleChannels.Size), Resting));
    }

    /// <summary>A resting size that changes as the press ends glides beside what the press added going back, the two
    /// added up, as the web's slot and box do.</summary>
    [Fact]
    public void ARestingSizeThatChangesAsThePressEnds_GlidesWithWhatThePressAdded()
    {
        var screen = new Resizing();
        var host = Host(screen);
        Frame(host, 0);
        host.PressDown(26, 16);
        Frame(host, 1000);
        Drawn(Frame(host, 1100), Handle).Should().Be(new Rect(2, 2, 28, 28));

        host.PressUp(26, 16);
        screen.Resting = 24;
        host.Invalidate();
        Frame(host, 1100);

        // 20, half way from 16 to 24, and 6, half of what the press added: 26 about the centre of the 20.
        Drawn(Frame(host, 1150), Handle).Should().Be(new Rect(5, 5, 26, 26));
        Drawn(Frame(host, 1200), Handle).Should().Be(new Rect(8, 8, 24, 24));
    }

    [Theory]
    [InlineData(StyleChannels.Colors, false)]
    [InlineData(StyleChannels.All, true)]
    public void WithNoGeometryChannel_OrUnderLessMotion_TheSizeChangesAtOnce(StyleChannels channels, bool reducedMotion)
    {
        var host = Host(Control(Track(Linear(channels))), reducedMotion);
        Frame(host, 0);
        host.PressDown(26, 16);

        Drawn(Frame(host, 1000), Handle).Should().Be(new Rect(2, 2, 28, 28));
    }

    [Fact]
    public void AHoveredBoxInARow_GrowsAlone_AndStaysHoveredOverWhatItGrew()
    {
        var row = new Row(gap: 8);
        row.Add(new Box(new BoxStyle { Width = 40, Height = 40, Background = Before }));
        row.Add(new Box(new BoxStyle
        {
            Width = 16, Height = 16, Background = Handle,
            Hover = new StyleDiff { Width = 28, Height = 28 },
        }));
        row.Add(new Box(new BoxStyle { Width = 40, Height = 40, Background = After }));
        var host = Host(row);
        var rest = Frame(host);
        var resting = Drawn(rest, Handle);

        host.PointerMove(resting.X + 8, resting.Y + 8);
        var hovered = Frame(host);

        Drawn(hovered, Before).Should().Be(Drawn(rest, Before));
        Drawn(hovered, After).Should().Be(Drawn(rest, After));
        Drawn(hovered, Handle).Should().Be(new Rect(resting.X - 6, resting.Y - 6, 28, 28));

        // Past the resting rectangle and inside the grown one: the box's region is the rectangle it is drawn in.
        host.PointerMove(resting.X - 4, resting.Y + 8);
        Drawn(Frame(host), Handle).Width.Should().Be(28);
    }

    [Fact]
    public void AThumbThatWidensAndSlides_KeepsItsStartEdge()
    {
        var thumb = new Box(new BoxStyle
        {
            Width = 27, Height = 27, Background = Handle,
            Pressed = new StyleDiff { Width = 34, Transform = Transform2D.Translate(3.5f, 0) },
        });
        var page = new Box(new BoxStyle { Width = 100, Height = 40, Padding = new EdgeInsets(10, 0, 0, 0) },
            Control(thumb));

        var drawn = Fill(Frame(new Simulated(SimulatedState.Pressed, page)), Handle);

        drawn.Shape.Rect.Width.Should().Be(34);
        (drawn.Shape.Rect.X + drawn.Transform.M31).Should().Be(10);
    }

    [Fact]
    public void ADisabledControlsBox_KeepsItsRestingShape()
    {
        var disabled = new Pressable(Track(), () => { }) { Label = "Off", Disabled = true };

        Drawn(Frame(new Simulated(SimulatedState.Pressed, disabled)), Handle).Should().Be(new Rect(8, 8, 16, 16));
    }

    [Fact]
    public void TheFocusRing_IsDrawnRoundTheRectangleTheStateDraws()
    {
        var box = new Box(new BoxStyle
        {
            Width = 16, Height = 16, CornerRadius = new CornerRadii(999), Background = Handle,
            Focus = new StyleDiff { Width = 28, Height = 28 },
        });
        var page = new Box(new BoxStyle { Width = 100, Height = 60, Padding = EdgeInsets.All(20) }, Control(box));
        var host = Host(page);
        Frame(host);

        host.FocusNext().Should().BeTrue();
        var frame = Frame(host);

        var rect = Drawn(frame, Handle);
        rect.Should().Be(new Rect(14, 14, 28, 28));
        var ring = frame.Where(c => c.Kind == DrawCommandKind.StrokeRRect).Last();
        ring.Shape.Rect.Should().Be(rect.Inflate(3));
        ring.Shape.Radii.Should().Be(new CornerRadii(17), "the state's full corner, 14, and the ring's 3");
    }

    [Fact]
    public void AHeadersScrolledLook_SizesABox()
    {
        var box = new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Handle,
            Scrolled = new StyleDiff { Height = 20 },
        });
        var page = new ScrollView(new Column(gap: 0)
        {
            new Pinned(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }, box)),
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 800 }),
        }) { Width = SizeValue.Fill, Height = 200, Offset = 60 };

        Drawn(Frame(page), Handle).Should().Be(new Rect(0, 10, 40, 20));
    }

    [Fact]
    public void ACollapsingHeader_BlendsTheCorners()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 40, CornerRadius = new CornerRadii(999), Background = Handle,
            Collapsed = new StyleDiff { CornerRadius = new CornerRadii(8) },
        });
        var header = new Pinned(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 200 }, box)) { CollapseExtent = 144 };
        var page = new ScrollView(new Column(gap: 0)
        {
            header,
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 1800 }),
        }) { Width = SizeValue.Fill, Height = 200, Offset = 72 };

        Fill(Frame(page), Handle).Shape.Radii.Should().Be(new CornerRadii(14), "20 and 8, at half the collapse");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStatesSizeOnABoxThatDoesNotStateBothSides_IsRefused(bool statesItsWidth)
    {
        var style = new BoxStyle { Hover = new StyleDiff { Width = 28 } };
        var box = new Box(statesItsWidth ? style with { Width = 16 } : style);

        var draw = () => Frame(box);

        draw.Should().Throw<InvalidOperationException>()
            .WithMessage("A state sets Width on a box that does not state both its Width and its Height as numbers:*");
    }

    [Fact]
    public void AStatesSizeInAPinnedHeadersScrolledStyle_IsRefused()
    {
        var header = new Pinned(new Box(new BoxStyle { Width = 40, Height = 40 }))
        {
            ScrolledStyle = new StyleDiff { Height = 20 },
        };

        var draw = () => Frame(header);

        draw.Should().Throw<InvalidOperationException>().WithMessage("A state sets Height*");
    }
}
