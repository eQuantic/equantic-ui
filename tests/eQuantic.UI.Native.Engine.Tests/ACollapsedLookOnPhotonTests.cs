using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A box's <see cref="BoxStyle.Collapsed"/> diff on Photon (#1558): the box blends from its RESTING value toward the diff's
/// by the fraction of the nearest COLLAPSING header around it, <c>clamp((Offset - drawnTop) / CollapseExtent, 0, 1)</c>,
/// which the header's layout publishes from where it draws the header. Nothing is built again: the frame after a scroll
/// paints the blend. The web twin is <c>ACollapsedLookRealizerTests</c>, which pins the same blends as CSS.
/// <para>
/// Each test reads the frame's draw commands. A box at fraction 0.5 under a header that collapses by 144 points is a
/// page scrolled by 72, the header 200 tall at the top of its content.
/// </para>
/// </summary>
public class ACollapsedLookOnPhotonTests
{
    private const float Viewport = 600f;
    private const float Extent = 144f;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly ColorToken Black = new(Color.Black);
    private static readonly ColorToken White = new(Color.White);
    private static readonly ColorToken Resting = new(Color.FromRgb(0x10, 0x20, 0x30));
    private static readonly ColorToken Scrolled = new(Color.FromRgb(0x70, 0x80, 0x90));
    private static readonly ColorToken Lit = new(Color.FromRgb(0xA0, 0xB0, 0xC0));

    /// <summary>A header collapsing by <see cref="Extent"/>, 200 tall, holding <paramref name="content"/>.</summary>
    private static Pinned Header(VisualNode content) =>
        new(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 200 }, content)) { CollapseExtent = Extent };

    /// <summary>A page of <paramref name="top"/> and a long body, scrolled to <paramref name="offset"/>.</summary>
    private static ScrollView Page(VisualNode top, float offset, ScrollRequest? request = null) =>
        new(new Column(gap: 0)
        {
            top,
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 1800 }),
        })
        {
            Width = SizeValue.Fill,
            Height = Viewport,
            Offset = offset,
            Request = request,
        };

    private static PhotonHost Host(VisualNode root) =>
        new(root, Theme, TestSettings.Light, 300, Viewport) { SmoothScroll = false };

    private static DrawCommand[] Frame(PhotonHost host, float timeMs = 0)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        return builder.Build().Commands.ToArray();
    }

    private static DrawCommand[] Frame(VisualNode root) => Frame(Host(root));

    /// <summary>A box that fades by its collapse and has a fill, so it paints something to find.</summary>
    private static Box Fading(StyleDiff? scrolled = null, float? opacity = null, StyleDiff? hover = null) =>
        new(new BoxStyle
        {
            Width = 80, Height = 32,
            Background = Resting,
            Opacity = opacity,
            Scrolled = scrolled,
            Hover = hover,
            Collapsed = new StyleDiff { Opacity = 0 },
        });

    /// <summary>The alphas the frame's layers open with, in order.</summary>
    private static List<float> Layers(DrawCommand[] frame) =>
        frame.Where(c => c.Kind == DrawCommandKind.BeginLayer).Select(c => c.StrokeWidth).ToList();

    private static bool Fills(DrawCommand[] frame, Color color) =>
        frame.Any(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == color);

    // ---- the fraction, and where it applies ----------------------------------------------------

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(36f, 0.75f)]
    [InlineData(72f, 0.5f)]
    [InlineData(144f, 0f)]
    [InlineData(1000f, 0f)]
    public void ABoxUnderACollapsingHeader_PaintsAtTheOpacityItsFractionBlendsTo(float offset, float alpha)
    {
        var layers = Layers(Frame(Page(Header(Fading()), offset)));

        if (alpha == 1f) layers.Should().BeEmpty("at rest the box is opaque, as it was written");
        else layers.Should().Equal(alpha);
    }

    /// <summary>The web's blend starts at the resting value because it cannot know whether the scrolled rule applies:
    /// Photon starts there too, so the two agree. Blended from the scrolled 0.8, the box would paint at 0.4.</summary>
    [Fact]
    public void TheBlend_StartsAtTheRestingValue_NotTheScrolledOne()
    {
        var frame = Frame(Page(Header(Fading(scrolled: new StyleDiff { Opacity = 0.8f })), 72));

        Layers(frame).Should().Equal(0.5f);
    }

    [Fact]
    public void TheBlend_StartsAtTheRestingOpacityTheBoxStates()
    {
        // 0.8 toward 0 by a half: the web's `calc(0.8 + -0.8 * fraction)`.
        Layers(Frame(Page(Header(Fading(opacity: 0.8f)), 72))).Should().Equal(0.4f);
    }

    /// <summary>The other wrong implementation: the look applied wherever the box is, at some fraction or other. Only a
    /// header that collapses publishes one, so a box outside every header keeps its resting look, however far it scrolled.</summary>
    [Fact]
    public void ABoxInNoCollapsingHeader_KeepsItsRestingLook()
    {
        Layers(Frame(Page(Fading(), 72))).Should().BeEmpty("no header is around it");
        Layers(Frame(Page(new Pinned(Fading()), 72))).Should().BeEmpty("a header that collapses nothing publishes none");
    }

    /// <summary>A floating header is fixed chrome that collapses nothing, on the web as here.</summary>
    [Fact]
    public void AFloatingHeader_CollapsesNothing()
    {
        var floating = new Pinned(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 200 }, Fading()))
        {
            CollapseExtent = Extent,
            Float = true,
        };

        Layers(Frame(Page(floating, 72))).Should().BeEmpty();
    }

    /// <summary>A floating header written in a collapsing one is fixed chrome, painted at the end of its layer (#2161), and
    /// its boxes still blend by the header it is written in, as the web's <c>--eq-collapse</c> reaches them through the
    /// document whatever their position. Painted with the fraction of the layer's end, which is no header's, the box would
    /// keep its resting look.</summary>
    [Fact]
    public void AFloatingHeaderWrittenInACollapsingOne_BlendsByIt()
    {
        var floating = new Pinned(Fading()) { Float = true };

        Layers(Frame(Page(Header(floating), 72))).Should().Equal(0.5f);
    }

    /// <summary>
    /// The nearest COLLAPSING header decides. The toolbar is a header nested in the bar that collapses nothing, and its
    /// boxes follow the bar all the same: a header that collapses nothing passes the one around it through.
    /// </summary>
    [Fact]
    public void AHeaderThatCollapsesNothing_PassesTheOneAroundItThrough()
    {
        Layers(Frame(Page(Header(new Pinned(Fading())), 72))).Should().Equal(0.5f);
    }

    [Fact]
    public void TheNearestCollapsingHeader_Decides()
    {
        // The outer is at 0.5 (scrolled by 72 and 144 to collapse). The inner pins inside it, 150 tall in the outer's 200,
        // collapsing by 100: drawn at -72 where it would pin at -100, so its own fraction is 72 / 100.
        var inner = new Pinned(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 150 }, Fading())) { CollapseExtent = 100 };

        var layers = Layers(Frame(Page(Header(inner), 72)));

        layers.Should().ContainSingle().Which.Should().BeApproximately(0.28f, 1e-5f, "the inner header's 0.72, not the outer's 0.5");
    }

    /// <summary>A panel the header opens is a layer of its own on Photon and an element inside the header's on the web,
    /// which inherits the header's fraction: here the layer carries it.</summary>
    [Fact]
    public void APanelTheHeaderOpens_BlendsByTheHeadersFraction()
    {
        var menu = new Anchored(new Box(new BoxStyle { Width = 80, Height = 32 }), Fading(), open: true);

        Layers(Frame(Page(Header(menu), 72))).Should().Contain(0.5f);
    }

    // ---- the order of the layers ---------------------------------------------------------------

    [Fact]
    public void AHoveredBox_ShowsTheHoversFill_AndHalfItsCollapsedOpacity()
    {
        var hovered = new Simulated(SimulatedState.Hovered, Fading(hover: new StyleDiff { Background = Lit }));

        var frame = Frame(Page(Header(hovered), 72));

        Fills(frame, Lit.Light).Should().BeTrue("the hover's fill");
        Fills(frame, Resting.Light).Should().BeFalse();
        Layers(frame).Should().Equal(0.5f);
    }

    /// <summary>A member a state sets is the state's: the web's hover outweighs the collapse member by member.</summary>
    [Fact]
    public void AMemberAStateSets_IsLeftToTheState()
    {
        var hovered = new Simulated(SimulatedState.Hovered, Fading(hover: new StyleDiff { Opacity = 0.75f }));

        Layers(Frame(Page(Header(hovered), 72))).Should().Equal(0.75f);
    }

    [Fact]
    public void TheCollapse_IsLaidOverTheScrolledLook_NotUnderIt()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 32,
            Background = Black,
            Scrolled = new StyleDiff { Background = Scrolled },
            Collapsed = new StyleDiff { Background = White },
        });

        var frame = Frame(Page(Header(box), 72));

        Fills(frame, Color.FromRgb(128, 128, 128)).Should().BeTrue("black toward white by a half, whatever the scrolled fill");
        Fills(frame, Scrolled.Light).Should().BeFalse();
    }

    // ---- what blends, and how -------------------------------------------------------------------

    /// <summary>No fill of its own is transparent, which blends premultiplied: white at half is white at half alpha, and
    /// not the grey a straight blend from transparent black makes. <c>color-mix(in srgb, white 50%, transparent)</c>.</summary>
    [Fact]
    public void AColour_BlendsPremultiplied_FromTransparentWhereTheBoxHasNone()
    {
        var box = new Box(new BoxStyle { Width = 80, Height = 32, Collapsed = new StyleDiff { Background = White } });

        Fills(Frame(Page(Header(box), 72)), Color.FromRgba(255, 255, 255, 128)).Should().BeTrue();
    }

    [Fact]
    public void AColour_BlendsInSrgb_FromItsRestingColour()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 32,
            Background = new ColorToken(Color.FromRgb(0, 100, 200)),
            Collapsed = new StyleDiff { Background = new ColorToken(Color.FromRgb(200, 100, 0)) },
        });

        Fills(Frame(Page(Header(box), 36)), Color.FromRgb(50, 100, 150)).Should().BeTrue("a quarter of the way");
    }

    /// <summary>The blend replaces the resting colour and keeps what that colour said: clipped to the padding box it stays
    /// there, under the layers above it too, as the web writes the blend where the resting colour is (#2528).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AColourClippedToThePadding_KeepsItsClipWhileItBlends(bool layered)
    {
        var colour = new SolidBrush(new ColorToken(Color.FromRgb(0, 100, 200))) { ClipTo = BoxArea.Padding };
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 32, Border = new Border(4, Black),
            Background = layered ? Brush.Layered(colour, new GridPattern(8, White)) : colour,
            Collapsed = new StyleDiff { Background = new ColorToken(Color.FromRgb(200, 100, 0)) },
        });

        Filled(Frame(Page(Header(box), 36)), Color.FromRgb(50, 100, 150)).Width.Should().Be(72, "the padding box");
    }

    /// <summary>A resting fill with no colour of its own takes the blend under it, clipped as its bottom layer is: CSS
    /// clips <c>background-color</c> as it clips the bottom image.</summary>
    [Fact]
    public void ABlendUnderAGradientClippedToThePadding_IsClippedToItToo()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 32, Border = new Border(4, Black),
            Background = Brush.Linear(GradientDirection.ToRight, Black, White) with { ClipTo = BoxArea.Padding },
            Collapsed = new StyleDiff { Background = White },
        });

        Filled(Frame(Page(Header(box), 72)), Color.FromRgba(255, 255, 255, 128)).Width.Should().Be(72, "the padding box");
    }

    /// <summary>Where the frame fills with <paramref name="color"/>.</summary>
    private static Rect Filled(DrawCommand[] frame, Color color) =>
        frame.First(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == color).Shape.Rect;

    [Fact]
    public void ABorder_BlendsFromItsRestingColour()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 32, Border = new Border(1, Black),
            Collapsed = new StyleDiff { Border = new Border(1, White) },
        });

        var frame = Frame(Page(Header(box), 72));

        frame.Should().Contain(c => c.Kind == DrawCommandKind.Border && c.Paint.Color == Color.FromRgb(128, 128, 128));
    }

    /// <summary>A collapsed look's border blends colours alone, so a box with no border of its own has nothing to blend,
    /// and the look that gives it one is refused where it is blended (#712).</summary>
    [Fact]
    public void ACollapsedBorderOnABoxWithNone_IsRefusedWhereItIsBlended()
    {
        var box = new Box(new BoxStyle { Width = 80, Height = 32, Collapsed = new StyleDiff { Border = new Border(2, White) } });

        var render = () => Frame(Page(Header(box), 72));

        render.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("Border");
    }

    /// <summary>No foreground of its own is the one the box inherits: the text inside paints the blend of the two.</summary>
    [Fact]
    public void AForeground_BlendsFromTheOneTheBoxInherits_AndDescendsToItsText()
    {
        var box = new Box(new BoxStyle { Collapsed = new StyleDiff { Foreground = White } }, new Text("Title"));
        var inherited = new Box(new BoxStyle { Foreground = Black }, box);

        var frame = Frame(Page(Header(inherited), 72));

        // With no text service a text draws as bars in its ink at 30%.
        Fills(frame, Color.FromRgb(128, 128, 128).WithOpacity(0.30f)).Should().BeTrue();
    }

    [Fact]
    public void ABackdropBlur_InterpolatesFromNone()
    {
        // Lower in the header, so it is in view at the offset: a blur outside the viewport records nothing.
        var box = new Column(gap: 0)
        {
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 120 }),
            new Box(new BoxStyle { Width = 80, Height = 32, Collapsed = new StyleDiff { BackdropBlur = 12 } }),
        };

        Frame(Page(Header(box), 72)).Where(c => c.Kind == DrawCommandKind.BackdropBlur)
            .Select(c => c.StrokeWidth).Should().ContainSingle().Which.Should().BeApproximately(6f, 1e-4f);
    }

    /// <summary>A transform blends component by component. The scale is about the box's centre, the translation adds to it.</summary>
    [Fact]
    public void ATransform_InterpolatesComponentByComponent()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 32, Background = Resting,
            Collapsed = new StyleDiff { Transform = Transform2D.Translate(0, -8) with { ScaleX = 0.5f, ScaleY = 0.5f } },
        });

        var fill = Frame(Page(Header(box), 72)).Single(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Resting.Light);

        fill.Transform.M11.Should().BeApproximately(0.75f, 1e-5f, "1 + -0.5 * 0.5");
        fill.Transform.M22.Should().BeApproximately(0.75f, 1e-5f);
        // The centre stays where it was, less the half of the translation.
        var centre = fill.Transform.Transform(new Point(fill.Shape.Rect.X + 40, fill.Shape.Rect.Y + 16));
        centre.X.Should().BeApproximately(fill.Shape.Rect.X + 40, 1e-3f);
        centre.Y.Should().BeApproximately(fill.Shape.Rect.Y + 16 - 4, 1e-3f, "-8 * 0.5");
    }

    [Fact]
    public void ATransform_BlendsFromTheOneTheBoxStates_AndAFractionIsOfTheBoxAsLaidOut()
    {
        var box = new Box(new BoxStyle
        {
            Width = 80, Height = 40, Background = Resting,
            Transform = Transform2D.Scale(2),
            Collapsed = new StyleDiff { Transform = Transform2D.Scale(1).WithFractionalTranslate(0, -0.5f) },
        });

        var fill = Frame(Page(Header(box), 72)).Single(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Resting.Light);

        fill.Transform.M11.Should().BeApproximately(1.5f, 1e-5f, "2 + -1 * 0.5");
        var centre = fill.Transform.Transform(new Point(fill.Shape.Rect.X + 40, fill.Shape.Rect.Y + 20));
        centre.Y.Should().BeApproximately(fill.Shape.Rect.Y + 20 - 10, 1e-3f, "-0.5 of 40, by a half");
    }

    // ---- the shadows -----------------------------------------------------------------------------

    private static ColorToken Shade(byte alpha) => new(Color.FromRgba(0, 0, 0, alpha));

    private static List<DrawCommand> Shadows(DrawCommand[] frame) => frame.Where(c => c.Kind == DrawCommandKind.ShadowRRect).ToList();

    private static Box WithShadows(IReadOnlyList<ShadowSpec>? resting, IReadOnlyList<ShadowSpec>? collapsed, int? elevation = null) =>
        new(new BoxStyle
        {
            Width = 80, Height = 32, Shadows = resting,
            Collapsed = new StyleDiff { Shadows = collapsed, Elevation = elevation },
        });

    /// <summary>A shadow that appears fades in from nothing: the geometry travels, and the colour blends premultiplied
    /// from transparent, so it keeps its hue at half alpha. It draws what a box that declares the half-way shadow draws.</summary>
    [Fact]
    public void AShadowThatAppears_GrowsFromNothing_ByTheFraction()
    {
        var blended = Shadows(Frame(Page(Header(WithShadows(null, [new ShadowSpec(0, 4, 8, 2, Shade(200))])), 72)));
        var declared = Shadows(Frame(Page(Header(WithShadows([new ShadowSpec(0, 2, 4, 1, Shade(100))], null)), 72)));

        blended.Should().ContainSingle();
        declared.Should().ContainSingle();
        blended[0].Shadow.Should().Be(declared[0].Shadow, "offset, blur and spread by a half");
        blended[0].Paint.Color.Should().Be(declared[0].Paint.Color);
    }

    [Fact]
    public void AShadowList_IsPairedByPosition_AndTheShorterIsPaddedWithNothing()
    {
        // As ACollapsedLookRealizerTests.AShadowList_IsPaddedAsCssPadsIt: the first pair travels, the second appears.
        var resting = new[] { new ShadowSpec(0, 2, 4, 0, Shade(100)) };
        var collapsed = new[] { new ShadowSpec(0, 4, 8, 0, Shade(200)), new ShadowSpec(0, 2, 4, 2, Shade(100)) };

        var drawn = Shadows(Frame(Page(Header(WithShadows(resting, collapsed)), 72)));
        var expected = Shadows(Frame(Page(Header(WithShadows(
            [new ShadowSpec(0, 3, 6, 0, Shade(150)), new ShadowSpec(0, 1, 2, 1, Shade(50))], null)), 72)));

        drawn.Select(c => (c.Shadow, c.Paint.Color))
            .Should().Equal(expected.Select(c => (c.Shadow, c.Paint.Color)));
    }

    /// <summary>As ACollapsedLookRealizerTests.ListsOfMixedKinds_ArePairedByKind_WhereverEachShadowStands: the outer shadow
    /// travels to the collapsed list's outer one and the inner one to its inner one, wherever each stands in its list.</summary>
    [Fact]
    public void ListsOfMixedKinds_ArePairedByKind_WhereverEachShadowStands()
    {
        var resting = new[]
        {
            new ShadowSpec(0, 2, 4, 0, Shade(100)),
            new ShadowSpec(0, 1, 2, 0, Shade(80)) { Inner = true },
        };
        var collapsed = new[]
        {
            new ShadowSpec(0, 3, 6, 2, Shade(200)) { Inner = true },
            new ShadowSpec(0, 4, 8, 0, Shade(200)),
        };

        var drawn = Shadows(Frame(Page(Header(WithShadows(resting, collapsed)), 72)));
        var expected = Shadows(Frame(Page(Header(WithShadows(
            [new ShadowSpec(0, 3, 6, 0, Shade(150)), new ShadowSpec(0, 2, 4, 1, Shade(140)) { Inner = true }], null)), 72)));

        drawn.Should().HaveCount(2, "one outer shadow and one inner one, halfway");
        drawn.Select(c => (c.Shadow, c.Paint.Color))
            .Should().Equal(expected.Select(c => (c.Shadow, c.Paint.Color)));
    }

    /// <summary>As ACollapsedLookRealizerTests.AnOuterShadowTheCollapsedLookAdds_GrowsFromNothing_BesideTheInnerOne: the
    /// lists differ in how many of each kind they hold, so pairing them by position would travel an inner shadow to an outer
    /// one.</summary>
    [Fact]
    public void AnOuterShadowTheCollapsedLookAdds_GrowsFromNothing_BesideTheInnerOne()
    {
        var resting = new[] { new ShadowSpec(0, 1, 2, 0, Shade(80)) { Inner = true } };
        var collapsed = new[]
        {
            new ShadowSpec(0, 4, 8, 0, Shade(200)),
            new ShadowSpec(0, 3, 6, 2, Shade(200)) { Inner = true },
        };

        var drawn = Shadows(Frame(Page(Header(WithShadows(resting, collapsed)), 72)));
        var expected = Shadows(Frame(Page(Header(WithShadows(
            [new ShadowSpec(0, 2, 4, 0, Shade(100)), new ShadowSpec(0, 2, 4, 1, Shade(140)) { Inner = true }], null)), 72)));

        drawn.Should().HaveCount(2, "the outer one at half its size, and the inner one halfway");
        drawn.Select(c => (c.Shadow, c.Paint.Color))
            .Should().Equal(expected.Select(c => (c.Shadow, c.Paint.Color)));
    }

    /// <summary>The elevation and the shadows are one declaration on the web, so a state that sets either has the box's own
    /// other one, and not the blend. A control that holds text stays populated under a header as it collapses (#3010).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AShadowThePopulatedStateSets_IsLaidOverTheBoxsOwn_NotOverTheBlend(bool byElevation)
    {
        var own = new[] { new ShadowSpec(0, 2, 4, 0, Shade(100)) };
        var populated = byElevation ? new StyleDiff { Elevation = 3 } : new StyleDiff { Shadows = [new ShadowSpec(0, 6, 9, 0, Shade(60))] };
        VisualNode Part(StyleDiff? collapsed) => new eQuantic.UI.Primitives.Control(new Box(new BoxStyle
        {
            Width = 80, Height = 32, Elevation = 1, Shadows = own, Collapsed = collapsed, Populated = populated,
        }), populated: true);

        var drawn = Shadows(Frame(Page(Header(Part(new StyleDiff { Elevation = 2, Shadows = [] })), 72)));
        var expected = Shadows(Frame(Page(Header(Part(null)), 72)));

        expected.Should().HaveCountGreaterThan(1);
        drawn.Select(c => (c.Shadow, c.Paint.Color))
            .Should().Equal(expected.Select(c => (c.Shadow, c.Paint.Color)));
    }

    [Fact]
    public void AShadowThatGoes_FadesToNothing()
    {
        var drawn = Shadows(Frame(Page(Header(WithShadows([new ShadowSpec(0, 2, 4, 0, Shade(100))], [])), 72)));
        var expected = Shadows(Frame(Page(Header(WithShadows([new ShadowSpec(0, 1, 2, 0, Shade(50))], null)), 72)));

        drawn.Select(c => (c.Shadow, c.Paint.Color))
            .Should().Equal(expected.Select(c => (c.Shadow, c.Paint.Color)));
        Shadows(Frame(Page(Header(WithShadows([new ShadowSpec(0, 2, 4, 0, Shade(100))], [])), 144)))
            .Should().BeEmpty("a shadow of no size is not drawn");
    }

    [Fact]
    public void AnElevation_BlendsAsItsShadow_FromTheOneTheBoxHas()
    {
        var box = new Box(new BoxStyle { Width = 80, Height = 32, Collapsed = new StyleDiff { Elevation = 2 } });
        var spec = Theme.Elevation(2).Single();

        var drawn = Shadows(Frame(Page(Header(box), 72))).Should().ContainSingle().Subject;

        drawn.StrokeWidth.Should().BeApproximately(spec.Blur / 2, 1e-4f);
        drawn.Paint.Color.A.Should().Be((byte)MathF.Round(spec.Color.Resolve(ThemeMode.Light, ContrastLevel.Standard).A / 2f));
    }

    /// <summary>The elevation and the custom shadows are ONE declaration on the web, so a state that sets either takes
    /// the whole box-shadow and the collapse leaves it: the hover's elevation draws alone, the collapsed glow not blended in.</summary>
    [Fact]
    public void ElevationAndShadows_LeaveTogether_WhenAStateSetsEither()
    {
        var box = new Simulated(SimulatedState.Hovered, new Box(new BoxStyle
        {
            Width = 80, Height = 32,
            Hover = new StyleDiff { Elevation = 1 },
            Collapsed = new StyleDiff { Shadows = [new ShadowSpec(0, 4, 8, 0, Shade(200))] },
        }));

        var drawn = Shadows(Frame(Page(Header(box), 72)));

        drawn.Should().ContainSingle("the hover's elevation, and no half-grown glow beside it")
            .Which.StrokeWidth.Should().Be(Theme.Elevation(1).Single().Blur);
    }

    // ---- the transition --------------------------------------------------------------------------

    /// <summary>A page whose scroll a test moves between frames, asked for as an app asks.</summary>
    private sealed class Scrolling : StatefulComponent
    {
        private ScrollRequest? _asked;

        public void ScrollTo(float offset) =>
            SetState(() => _asked = new ScrollRequest((_asked?.Version ?? 0) + 1) { Offset = offset });

        public override VisualNode Build(ComponentContext context) =>
            Page(Header(new Box(new BoxStyle
            {
                Width = 80, Height = 32,
                Background = Resting,
                Transition = new TransitionSpec(StyleChannels.Opacity | StyleChannels.Colors, 100),
                Scrolled = new StyleDiff { Background = Scrolled },
                Collapsed = new StyleDiff { Opacity = 0 },
            })), 0, _asked);
    }

    /// <summary>The collapse follows the scroll exactly, or each frame's value would glide behind the finger. What it does
    /// not name still glides: the fill of the same box, under the same transition.</summary>
    [Fact]
    public void AMemberTheCollapseNames_LeavesTheBoxsTransition_AndTheRestStillGlides()
    {
        var page = new Scrolling();
        var host = Host(page);
        Frame(host, 0);

        page.ScrollTo(72);
        Frame(host, 1000);
        var frame = Frame(host, 1010);

        Layers(frame).Should().Equal(0.5f);
        Fills(frame, Scrolled.Light).Should().BeFalse("the fill, which the collapse does not name, is still on its way");
    }

    // ---- no build --------------------------------------------------------------------------------

    /// <summary>A sliver that counts how many times the view builds it: a rebuild of the view builds every sliver again.</summary>
    private sealed class Counting(Sliver inner) : Sliver
    {
        public int Builds { get; private set; }

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
            inner.Layout(constraints, context);

        public override VisualNode Build(SliverConstraints constraints, SliverContext context)
        {
            Builds++;
            return inner.Build(constraints, context);
        }
    }

    /// <summary>The list is short enough to be built whole at rest and after the scroll (12 rows of 50 under the header's 200,
    /// within the viewport and its cache), so that no range moves: a build here would be the collapse's. The header's box is
    /// scrolled at that offset to a value that is not its resting one, so the blend that starts from the scrolled one (0.4)
    /// and the one that applies in no header (a second layer) are told from the right one.</summary>
    [Fact]
    public void TheFrameAfterAScroll_PaintsTheBlend_WithNoBuildOfTheView()
    {
        var header = new Counting(new SliverPersistentHeader(
            new Box(new BoxStyle
            {
                Width = SizeValue.Fill, Height = SizeValue.Fill,
                Background = Resting,
                Scrolled = new StyleDiff { Opacity = 0.8f },
                Collapsed = new StyleDiff { Opacity = 0 },
            }),
            maxExtent: 200, minExtent: 56, pinned: true));
        var host = new PhotonHost(
            new CustomScrollView(
            [
                header,
                // The first row states a collapsed look too and is in no header: it keeps its resting one.
                new SliverList(12, i => new Box(new BoxStyle
                    {
                        Width = SizeValue.Fill, Height = SizeValue.Fixed(50),
                        Collapsed = i == 0 ? new StyleDiff { Opacity = 0 } : null,
                    }, new Text($"Item {i}")),
                    itemExtent: 50),
            ]) { Height = SizeValue.Fixed(Viewport) },
            Theme, TestSettings.Light, 600, Viewport)
        {
            SmoothScroll = false,
        };
        Frame(host);
        Frame(host, 16);
        var builds = header.Builds;
        builds.Should().BeGreaterThan(0, "the counter is a real one");
        Layers(Frame(host, 24)).Should().BeEmpty("at rest the header is opaque");

        host.ScrollBy(300, 200, 0, 72);
        var layers = Layers(Frame(host, 32));

        layers.Should().Equal(0.5f);
        header.Builds.Should().Be(builds, "a collapse moves no built range and builds nothing");
        // And the frame after that one, which a host asking for another would show: still no build, still the blend.
        Layers(Frame(host, 48)).Should().Equal(0.5f);
        header.Builds.Should().Be(builds);
    }

    // ---- the background of a flexible space, by mode --------------------------------------------

    private static readonly Color Cover = Color.FromRgb(0x12, 0x34, 0x56);

    /// <summary>Where the cover of a fully collapsed bar is drawn, from the viewport's start: its box's top, moved by the
    /// translation of its collapsed look, which the frame carries in the fill's matrix.</summary>
    private static float DrawnTopOfTheCover(CollapseMode mode)
    {
        var bar = new SliverAppBar("Field guide", null, null,
            new FlexibleSpaceBar(new Box(new BoxStyle
            {
                Width = SizeValue.Fill, Height = SizeValue.Fill, Background = new ColorToken(Cover),
            }), mode),
            expandedHeight: 200, pinned: true);
        var host = new PhotonHost(
            new CustomScrollView(
            [
                bar,
                new SliverList(100, i => new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(50) }, new Text($"Item {i}")),
                    itemExtent: 50),
            ]) { Height = SizeValue.Fixed(Viewport) },
            Theme, TestSettings.Light, 600, Viewport)
        {
            SmoothScroll = false,
        };
        Frame(host);
        Frame(host, 16);
        host.ScrollBy(300, 200, 0, 2000);
        var fill = Frame(host, 32).Single(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Cover);
        return fill.Transform.Transform(new Point(fill.Shape.Rect.X, fill.Shape.Rect.Y)).Y;
    }

    /// <summary>
    /// Flutter's <c>_getCollapsePadding</c> places a flexible space's background, once the bar has collapsed by
    /// <c>c</c> (here 200 less the toolbar's 56): at <c>-c</c> for <c>pin</c>, which goes up with the bar, at
    /// <c>-c / 4</c> for <c>parallax</c>, and at <c>0</c> for <c>none</c>, which stays where the viewport starts.
    /// This is where Photon DRAWS it, the bar's top at <c>-c</c> plus the translation its collapsed look blends to.
    /// </summary>
    [Fact]
    public void Pin_DrawsTheBackgroundUpWithTheBar()
    {
        DrawnTopOfTheCover(CollapseMode.Pin).Should().BeApproximately(-144f, 1e-3f);
    }

    [Fact]
    public void Parallax_DrawsTheBackgroundAQuarterOfTheCollapseUp()
    {
        DrawnTopOfTheCover(CollapseMode.Parallax).Should().BeApproximately(-36f, 1e-3f);
    }

    [Fact]
    public void None_DrawsTheBackgroundAtTheViewportsStart()
    {
        DrawnTopOfTheCover(CollapseMode.None).Should().BeApproximately(0f, 1e-3f);
    }
}
