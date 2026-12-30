using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The progress family drawn from its slot on Photon (#2999): a bar's height at each size, Material's track over what
/// remains with its stop, the sweep and the shimmer on the theme's motion, and the refresh and the skeleton's parts. The
/// web's half is <c>ProgressFamilyLookTests</c> of the web tests.
/// </summary>
public class ProgressFamilyLookTests
{
    private const float Width = 400;

    private static readonly IAppTheme Photon = PhotonTheme.Instance;
    private static readonly MaterialTheme Material = MaterialTheme.Instance;

    private static LayoutNode Lay(VisualNode node, IAppTheme theme) =>
        PhotonRealizer.Realize(node, Width, 400, theme, TestSettings.Light, new DisplayListBuilder()).Root;

    private static (DrawCommand[] Fills, bool Active) Draw(VisualNode node, IAppTheme theme, float timeMs = 0,
        bool reducedMotion = false)
    {
        var builder = new DisplayListBuilder();
        var frame = PhotonRealizer.Realize(node, Width, 400, theme,
            TestSettings.Light with { ReducedMotion = reducedMotion }, builder, timeMs: timeMs);
        return (builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.FillRRect).ToArray(),
            frame.HasActiveMotion);
    }

    private static Color Light(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static Rect Placed(DrawCommand fill) =>
        new(fill.Shape.Rect.X + fill.Transform.M31, fill.Shape.Rect.Y + fill.Transform.M32, fill.Shape.Rect.Width,
            fill.Shape.Rect.Height);

    /// <summary>The fills of one colour, left to right, as (x, width, y, height).</summary>
    private static (float X, float Width, float Y, float Height)[] Of(DrawCommand[] fills, ColorToken colour) =>
        fills.Where(f => f.Paint.Kind == PaintKind.Solid && f.Paint.Color == Light(colour))
            .Select(f => Placed(f))
            .OrderBy(r => r.X)
            .Select(r => (MathF.Round(r.X, 1), MathF.Round(r.Width, 1), MathF.Round(r.Y, 1), MathF.Round(r.Height, 1)))
            .ToArray();

    [Theory]
    [InlineData(SizeVariant.XSmall, 2)]
    [InlineData(SizeVariant.Small, 3)]
    [InlineData(SizeVariant.Medium, 4)]
    [InlineData(SizeVariant.Large, 8)]
    [InlineData(SizeVariant.XLarge, 12)]
    public void APhotonBarIsAsHighAsItsSize_AndAThemesTrackHeightIsEverySizes(SizeVariant size, float height)
    {
        Lay(new ProgressBar(0.5f, size: size), Photon).Bounds.Height.Should().Be(height);
        Lay(new ProgressBar(size: size), Photon).Bounds.Height.Should().Be(height, "the indeterminate bar is the same bar");

        var taller = Photon.With(progress: new ProgressTheme { Track = new PartStyle { Height = 6 } });
        Lay(new ProgressBar(0.5f, size: size), taller).Bounds.Height.Should().Be(6, "the nearer layer beats the size's look");

        var recoloured = Photon.With(progress: new ProgressTheme
        {
            Track = new PartStyle { Background = ColorRole.SurfaceHighlight },
        });
        Lay(new ProgressBar(0.5f, size: size), recoloured).Bounds.Height.Should().Be(height,
            "a theme that states no height keeps the sizes'");

        var own = new ProgressBar(0.5f, size: size, style: new ProgressTheme { Track = new PartStyle { Height = 5 } });
        Lay(own, taller).Bounds.Height.Should().Be(5, "the instance's style is nearer than the theme's slot");
    }

    [Fact]
    public void ABarThatStatesNoSizeTakesTheSlotsDefaultThenTheThemes()
    {
        var small = Photon.With(controls: new ControlsTheme { DefaultSize = SizeVariant.Small });
        Lay(new ProgressBar(0.5f), small).Bounds.Height.Should().Be(3);

        var large = small.With(progress: new ProgressTheme
        {
            BarSizes = new ProgressSizes { DefaultSize = SizeVariant.Large },
        });
        Lay(new ProgressBar(0.5f), large).Bounds.Height.Should().Be(8);
        Lay(new ProgressBar(0.5f, size: SizeVariant.XSmall), large).Bounds.Height.Should().Be(2);
    }

    [Fact]
    public void PhotonsOwnBarDrawsItsIndicatorOverAWholeTrack_AndNoStop()
    {
        var (fills, _) = Draw(new ProgressBar(0.4f), Photon);

        Of(fills, Photon.SurfaceSubtle).Should().Equal((0, 400, 0, 4));
        Of(fills, Photon.Colors(Variant.Primary).Base).Should().Equal((0, 160, 0, 4));
        fills.Should().HaveCount(2);
    }

    /// <summary>The track is what remains, 4 from the indicator, and the gap is taken from the length before the weights:
    /// of 396, 0.4 is 158.4, laid out on 158. The stop stands at the end of the whole bar at every value, over the
    /// indicator at 1.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(0.4f)]
    [InlineData(1f)]
    public void MaterialsBarDrawsItsTrackOverWhatRemains_AndAStopAtItsEnd(float value)
    {
        var (fills, _) = Draw(new ProgressBar(value), Material);
        var indicator = Of(fills, Material.Colors(Variant.Primary).Base);
        var track = Of(fills, Material.Colors(Variant.Secondary).Subtle);

        var stop = (396f, 4f, 0f, 4f);
        if (value == 0)
        {
            track.Should().Equal((0, 400, 0, 4));
            indicator.Should().Equal(stop);
        }
        else if (value == 1)
        {
            track.Should().BeEmpty();
            indicator.Should().Equal((0, 400, 0, 4), stop);
        }
        else
        {
            indicator.Should().Equal((0, 158, 0, 4), stop);
            track.Should().Equal((162, 238, 0, 4));
        }
    }

    [Fact]
    public void MaterialsLargeBarInsetsItsStop_AndItsIndeterminateBarHasNone()
    {
        var (large, _) = Draw(new ProgressBar(0.4f, size: SizeVariant.Large), Material);
        Of(large, Material.Colors(Variant.Primary).Base).Should().Equal((0, 158, 0, 8), (394, 4, 2, 4));

        var (sweeping, active) = Draw(new ProgressBar(), Material, timeMs: 875);
        active.Should().BeTrue();
        Of(sweeping, Material.Colors(Variant.Primary).Base).Should().ContainSingle("a segment and no stop")
            .Which.Width.Should().Be(120);
    }

    [Fact]
    public void MaterialsBarAtZeroFortyAndAHundred_MatchesItsGolden()
    {
        var sheet = new Column(gap: 12) { Width = SizeValue.Fill, Padding = EdgeInsets.All(16) };
        foreach (var value in new[] { 0f, 0.4f, 1f }) sheet.Add(new ProgressBar(value));
        sheet.Add(new ProgressBar(0.4f, size: SizeVariant.Large));
        var page = new Box(new BoxStyle { Width = 240, Height = 100, Background = Material.Background }, sheet);

        const float scale = 2;
        var host = new PhotonHost(page, Material, TestSettings.Light, 240, 100) { RenderScale = scale, SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        using var backend = new ReferenceBackend();
        using var target = backend.CreateSurface(480, 200);
        backend.Render(builder.Build(), target);
        var pixels = new byte[480 * 200 * 4];
        target.ReadPixelsSrgb(pixels);
        GoldenImage.Match(480, 200, pixels, "material-progress-bar");

        Color At(float x, float y)
        {
            var i = (((int)(y * scale) * 480) + (int)(x * scale)) * 4;
            return Color.FromRgb(pixels[i], pixels[i + 1], pixels[i + 2]);
        }
        var indicator = Light(Material.Colors(Variant.Primary).Base);
        var track = Light(Material.Colors(Variant.Secondary).Subtle);
        var ground = Light(Material.Background);

        // The rows stand at 16, 32, 48 and 64 (8 high), each 208 wide from 16: at 0.4 the indicator is 81.6 of 204.
        At(20, 18).Should().Be(track, "empty: the track from the start");
        At(222, 18).Should().Be(indicator, "empty: the stop");
        At(60, 34).Should().Be(indicator, "at 40 percent: the indicator");
        At(99.5f, 34).Should().Be(ground, "at 40 percent: the gap");
        At(160, 34).Should().Be(track, "at 40 percent: what remains");
        At(222, 34).Should().Be(indicator, "at 40 percent: the stop");
        At(160, 50).Should().Be(indicator, "full");
        At(160, 68).Should().Be(track, "large: what remains");
        At(220, 68).Should().Be(indicator, "large: the stop");
        At(223, 68).Should().Be(track, "large: the stop stands 2 from the end of the track");
    }

    [Fact]
    public void TheSweepTakesTheThemesDurationAndCurve()
    {
        float SegmentStart(IAppTheme theme, float timeMs) =>
            Of(Draw(new ProgressBar(), theme, timeMs).Fills, theme.Colors(Variant.Primary).Base).Single().X;

        // -0.35 to 1.05 of the track, linear over 1200 ms: half way at 600.
        SegmentStart(Photon, 600).Should().Be(140);
        var slower = Photon.With(progress: new ProgressTheme { Sweep = new MotionSpec(2400, Curve.Linear) });
        SegmentStart(slower, 600).Should().Be(0, "a quarter of 2400 ms");
        var eased = Photon.With(progress: new ProgressTheme { Sweep = new MotionSpec(1200, Curve.Accelerate) });
        SegmentStart(eased, 600).Should().BeLessThan(140, "an accelerating curve is behind a straight one half way");
    }

    [Fact]
    public void TheShimmerTakesTheThemesMotionAndGlint()
    {
        var skeleton = new Skeleton(SkeletonShape.Block, 200, 40);
        float GlintStart(IAppTheme theme, float timeMs) =>
            Placed(Draw(skeleton, theme, timeMs).Fills.First(f => f.Paint.Kind == PaintKind.LinearGradient)).X;

        // -1 to 1 of the block, linear over 1400 ms: a quarter of the period is half a block to the left.
        GlintStart(Photon, 350).Should().Be(-100);
        var slower = Photon.With(progress: new ProgressTheme { Shimmer = new MotionSpec(2800, Curve.Linear) });
        GlintStart(slower, 350).Should().Be(-150);

        var pink = new ColorToken(Color.FromRgb(0xff, 0x00, 0x80));
        var glinting = Photon.With(progress: new ProgressTheme { SkeletonGlint = pink });
        Draw(skeleton, glinting, 350).Fills.Where(f => f.Paint.Kind == PaintKind.LinearGradient)
            .Should().Contain(f => f.Paint.EndColor == Light(pink));
    }

    [Fact]
    public void UnderReduceMotionNothingMoves_AndTheSkeletonStandsWhole()
    {
        var (skeleton, moving) = Draw(new Skeleton(SkeletonShape.Block, 200, 40), Photon, 350, reducedMotion: true);
        moving.Should().BeFalse();
        var whole = skeleton.Should().ContainSingle().Which;
        whole.Paint.Color.Should().Be(Light(Photon.SurfaceSubtle));
        (whole.Shape.Rect.Width, whole.Shape.Rect.Height).Should().Be((200f, 40f));

        var (bar, sweeping) = Draw(new ProgressBar(), Material, 875, reducedMotion: true);
        sweeping.Should().BeFalse();
        Of(bar, Material.Colors(Variant.Primary).Base).Single().X.Should().Be(0, "the segment rests at the start");
    }

    [Fact]
    public void EachSkeletonShapeTakesItsOwnPart()
    {
        var theme = Photon.With(progress: new ProgressTheme
        {
            Skeleton = new PartStyle { Height = 30 },
            SkeletonLine = new PartStyle { Height = 17 },
            SkeletonCircle = new PartStyle { Width = 22, Height = 22 },
        });

        Lay(new Skeleton(SkeletonShape.Block, 100, 40), theme).Bounds.Height.Should().Be(30);
        Lay(new Skeleton(SkeletonShape.Line, 100), theme).Bounds.Height.Should().Be(17);
        var circle = Lay(new Skeleton(SkeletonShape.Circle, 40), theme).Bounds;
        (circle.Width, circle.Height).Should().Be((22f, 22f));

        Lay(new Skeleton(SkeletonShape.Block, 100, 40), Photon).Bounds.Height.Should().Be(40);
        Lay(new Skeleton(SkeletonShape.Line, 100), Photon).Bounds.Height.Should().Be(12);
        Lay(new Skeleton(SkeletonShape.Circle, 40), Photon).Bounds.Height.Should().Be(40);
    }

    [Fact]
    public void TheRefreshUncoversTheThemesThreshold_WithItsSpinnerOnItsSurface()
    {
        // In the flow nothing is pulled: the indicator stands uncovered, as high as the threshold.
        var refresh = new PullToRefresh(new Box(new BoxStyle { Height = 100 }), () => { }) { Refreshing = true };
        List<Rect> Boxes(IAppTheme theme)
        {
            var found = new List<Rect>();
            void Walk(LayoutNode node)
            {
                found.Add(node.Bounds);
                foreach (var child in node.Children) Walk(child);
            }
            Walk(Lay(refresh, theme));
            return found;
        }

        Boxes(Photon).Should().Contain(r => r.Width == 400 && r.Height == 64).And.Contain(r => r.Width == 20 && r.Height == 20);

        var theme = Photon.With(progress: new ProgressTheme
        {
            RefreshThreshold = 80,
            RefreshSurface = new PartStyle { Width = 44, Height = 44, Background = ColorRole.SurfaceHighlight },
            RefreshSpinner = new PartStyle { IconSize = 24 },
        });
        var themed = Boxes(theme);
        themed.Should().Contain(r => r.Width == 400 && r.Height == 80);
        var surface = themed.First(r => r.Width == 44 && r.Height == 44);
        var spinner = themed.First(r => r.Width == 24 && r.Height == 24);
        (spinner.X - surface.X, spinner.Y - surface.Y).Should().Be((10f, 10f), "the spinner is in the middle of its surface");
    }
}
