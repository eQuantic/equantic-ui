using eQuantic.Samples;
using eQuantic.Studio;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Cura's azulejo (#1938), drawn through the Reference backend from the same <see cref="Azulejo"/> the web dashboard
/// transpiles, at a scale of 2, into the goldens. <c>fade-probe</c> and <c>azulejo-hero</c> are the ones BOTH targets
/// are compared with: <c>scripts/check-cross-target-goldens.cs</c> photographs the dashboard's <c>/azulejo</c> in a
/// browser and holds it to these PNGs. The three slabs are Photon's own (#1953: the targets blend a translucent white
/// over a dark ground in different spaces), and the web holds them through its component pins.
/// <para>
/// Beside each golden, what it must show, read from the pixels: a golden alone would hold whatever was drawn the day
/// it was recorded. And the Studio's own screen, through the path a window draws on Metal and on Vulkan, at two
/// scales, must draw the hero as its golden does.
/// </para>
/// </summary>
public class AzulejoGoldenTests(ITestOutputHelper output)
{
    private const float Scale = 2;

    // The hero's tolerance across rasterizers, the one scripts/check-cross-target-goldens.cs holds the browser to: 4/255
    // at 99% of pixels, and its edge bound at any. A window measured 1/255 at 2x and 2/255 at 3x, on Metal and on Vulkan.
    private const int HeroTolerance = 4;
    private const double HeroShare = 0.99;
    private const int HeroEdge = 8;

    private static readonly Color Cream = Azulejo.Cream;

    // ---- the drawing ---------------------------------------------------------------------------

    private static byte[] Render(IRenderBackend backend, DisplayList frame, int width, int height)
    {
        using var surface = backend.CreateSurface(width, height);
        backend.Render(frame, surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    /// <summary>
    /// A tree through the host a shell draws with, at <paramref name="scale"/> device pixels a dp. The tiles are drawn
    /// by the portable rasterizer unless another is given, so a golden is the same picture on every host.
    /// </summary>
    private static DisplayList Realize(VisualNode root, float width, float height, float scale, Color? backdrop = null,
        IIconRasterizer? rasterizer = null)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, ThemeMode.Light, width, height)
        {
            IconRasterizer = rasterizer ?? new PortableIconRasterizer(),
            RenderScale = scale,
            SmoothScroll = false,
            Backdrop = backdrop,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build();
    }

    private static (byte[] Pixels, int Width, int Height) Draw(VisualNode root, float width, float height,
        float scale = Scale, Color? backdrop = null)
    {
        var (w, h) = ((int)(width * scale), (int)(height * scale));
        using var reference = new ReferenceBackend();
        return (Render(reference, Realize(root, width, height, scale, backdrop), w, h), w, h);
    }

    private static Color At(byte[] pixels, int width, float xDp, float yDp)
    {
        var i = ((int)(yDp * Scale) * width + (int)(xDp * Scale)) * 4;
        return new Color(pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]);
    }

    private static int Distance(Color a, Color b) =>
        Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

    // ---- fade-probe ----------------------------------------------------------------------------

    /// <summary>
    /// <c>fade-probe</c>: a white box under each mask of the vocabulary, on nothing. Each cell's alpha, at every pixel
    /// centre, is the vocabulary's own opacity at that point within 1/255, so the PNG the browsers are compared with IS
    /// the mask the design writes, and not merely what Photon drew.
    /// </summary>
    [Fact]
    public void FadeProbe_EveryCellIsItsMask_AndTheGoldenHoldsIt()
    {
        var (pixels, width, height) = Draw(Azulejo.FadeProbe(), 776, 360, backdrop: Color.Transparent);

        var worst = 0;
        var where = "";
        var box = new Size(120, 80);
        for (var cell = 0; cell < Azulejo.ProbeMasks.Count; cell++)
        {
            var mask = Azulejo.ProbeMasks[cell];
            var (left, top) = (8 + (cell % 6) * 128, 8 + (cell / 6) * 88);
            for (var y = 0; y < box.Height * Scale; y++)
            for (var x = 0; x < box.Width * Scale; x++)
            {
                var local = new Point((x + 0.5f) / Scale, (y + 0.5f) / Scale);
                var expected = (int)MathF.Round(255 * OpacityOf(mask, box, local));
                var actual = pixels[((int)(top * Scale + y) * width + (int)(left * Scale + x)) * 4 + 3];
                if (Math.Abs(actual - expected) <= worst) continue;
                worst = Math.Abs(actual - expected);
                where = $"cell {cell} at ({x}, {y}): {actual} where the mask is {expected}";
            }
        }
        worst.Should().BeLessThanOrEqualTo(1, $"each cell is its mask's opacity at every pixel centre; worst: {where}");

        // Between the cells, nothing.
        At(pixels, width, 4, 4).A.Should().Be(0, "the probe's ground is nothing at all");
        At(pixels, width, 130, 40).A.Should().Be(0, "and so is the gap between two cells");

        GoldenImage.Match(width, height, pixels, "fade-probe");
    }

    /// <summary>The opacity a mask gives a point of its box, from CSS Images' formulas as the design writes them.</summary>
    private static float OpacityOf(OpacityGradient mask, Size box, Point at)
    {
        switch (mask)
        {
            case LinearOpacityGradient linear:
            {
                var (start, end) = linear.Axis(box);
                var (dx, dy) = (end.X - start.X, end.Y - start.Y);
                return mask.OpacityAt(((at.X - start.X) * dx + (at.Y - start.Y) * dy) / (dx * dx + dy * dy));
            }
            case RadialOpacityGradient radial:
            {
                var radii = radial.Radii(box);
                var (cx, cy) = (radial.Center.X * box.Width, radial.Center.Y * box.Height);
                var (u, v) = ((at.X - cx) / radii.Width, (at.Y - cy) / radii.Height);
                return mask.OpacityAt(MathF.Sqrt(u * u + v * v));
            }
            default:
                throw new InvalidOperationException($"No formula for {mask.GetType().Name}.");
        }
    }

    // ---- azulejo-hero ----------------------------------------------------------------------------

    // The scene: 580 × 464 dp of cream. The profile, which draws nothing, is 500 × 400 at (0, 64). The field is 92% of
    // its width and 96% of its height, from 64 dp above it to 80 dp past its end: x 120 to 580, y 0 to 384. Its mask's
    // ellipse is centred at 70% and 35% of the field, (442, 134.4), and reaches 76% of 70% of each side.
    private static readonly (float X, float Y) WhereTheMaskIsSolid = (442, 134);
    // Inside the solid part, one tile from (410, 116): its field, a corner circle, its centre circle and its start rule.
    private static readonly (float X, float Y) TheTilesField = (439, 124);
    private static readonly (float X, float Y) ACornerCircle = (415, 121);
    private static readonly (float X, float Y) TheCentreCircle = (439, 145);
    private static readonly (float X, float Y) TheStartRule = (411, 136);
    private static readonly (float X, float Y) AboveTheProfile_PastItsEnd = (560, 30);
    private static readonly (float X, float Y) WhereTheMaskIsGone = (140, 370);
    private static readonly (float X, float Y) BeforeTheField = (60, 200);
    private static readonly (float X, float Y) BelowTheField = (400, 430);

    [Fact]
    public void AzulejoHero_TheFieldFadesBehindTheProfile_PastItsTopAndEnd_AndTheGoldenHoldsIt()
    {
        var (pixels, width, height) = Draw(Azulejo.HeroScene(), 580, 464);

        Distance(At(pixels, width, WhereTheMaskIsSolid.X, WhereTheMaskIsSolid.Y), Cream).Should().BeGreaterThan(10,
            "where the mask is solid, the tile shows in full");
        foreach (var (where, point, colour) in new[]
        {
            ("the field", TheTilesField, Azulejo.Field),
            ("a corner circle", ACornerCircle, Color.FromRgb(0xD3, 0xE5, 0xDD)),
            ("the centre circle", TheCentreCircle, Color.FromRgb(0xC5, 0xDD, 0xD3)),
            ("the start rule", TheStartRule, Azulejo.Cream),
        })
            Distance(At(pixels, width, point.X, point.Y), colour).Should().BeLessThanOrEqualTo(2,
                $"the tile is drawn where the mask is solid: {where} at {point} is {colour}");
        Distance(At(pixels, width, AboveTheProfile_PastItsEnd.X, AboveTheProfile_PastItsEnd.Y), Cream).Should().BeGreaterThan(5,
            "the field reaches above the profile and past its end, half faded there");
        Distance(At(pixels, width, WhereTheMaskIsGone.X, WhereTheMaskIsGone.Y), Cream).Should().BeLessThanOrEqualTo(1,
            "toward the start and the bottom the mask is gone, and the cream shows");
        Distance(At(pixels, width, BeforeTheField.X, BeforeTheField.Y), Cream).Should().BeLessThanOrEqualTo(1,
            "the field starts at 8% of the profile's width plus 80 dp");
        Distance(At(pixels, width, BelowTheField.X, BelowTheField.Y), Cream).Should().BeLessThanOrEqualTo(1,
            "and ends 4% of its height plus 64 dp above its bottom");

        GoldenImage.Match(width, height, pixels, "azulejo-hero");
    }

    // ---- the slabs ---------------------------------------------------------------------------------

    public static TheoryData<string> Slabs => new() { "azulejo-quote", "azulejo-pre-registration", "azulejo-get-started" };

    /// <summary>
    /// A slab in the room its field would reach into: the slab at (64, 64) on Cura's cream, its content a box that
    /// draws nothing; the scene's size, the slab's ground, a point inside its field and one past the slab.
    /// </summary>
    private static (VisualNode Scene, float Width, float Height, Color Ground, (float X, float Y) InTheField, (float X, float Y) PastTheSlab)
        Slab(string name) => name switch
    {
        // The field, 240 square, 60 dp past the top end corner: its centre is 60 dp in from that corner.
        "azulejo-quote" => (SlabScene(Azulejo.QuoteSlab, 520, 220), 648, 348, Azulejo.Bark, (64 + 520 - 60 + 4, 64 + 60 + 4), (64 + 520 + 30, 64 + 30)),
        // 640 square, 120 dp past the top start corner: its centre is 200 dp in, on a tile's centre circle.
        "azulejo-pre-registration" => (SlabScene(Azulejo.PreRegistrationSlab, 640, 360), 768, 488, Azulejo.Bark, (64 + 200, 64 + 200), (30, 64 + 30)),
        // 560 square, 100 dp past the top end corner: its centre is 180 dp in.
        "azulejo-get-started" => (SlabScene(Azulejo.GetStartedSlab, 640, 360), 768, 488, Azulejo.Forest, (64 + 640 - 180 + 4, 64 + 180 + 4), (64 + 640 + 30, 64 + 30)),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static VisualNode SlabScene(Func<VisualNode, VisualNode> slab, float width, float height) =>
        new Primitives.Box(new BoxStyle
        {
            Width = width + 128,
            Height = height + 128,
            Padding = EdgeInsets.All(64),
            Background = new ColorToken(Cream),
        }, slab(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = height })));

    /// <summary>
    /// Each slab's field shows inside its rounded surface, a circle of the tile near the mask's centre lighter than the
    /// ground, and stops at its edge: where the field would reach past the slab, the cream. Photon's own golden holds
    /// the rest.
    /// </summary>
    [Theory]
    [MemberData(nameof(Slabs))]
    public void ASlab_ShowsItsFieldInside_AndClipsWhatReachesPast(string name)
    {
        var (scene, w, h, ground, inTheField, pastTheSlab) = Slab(name);
        var (pixels, width, height) = Draw(scene, w, h);

        var field = At(pixels, width, inTheField.X, inTheField.Y);
        (field.R - ground.R).Should().BeGreaterThan(5, $"a white circle shows over the ground near the mask's centre: {field}");
        Distance(At(pixels, width, pastTheSlab.X, pastTheSlab.Y), Cream).Should().BeLessThanOrEqualTo(1,
            "the slab clips the field where it reaches past the surface");

        GoldenImage.Match(width, height, pixels, name);
    }

    // ---- the Studio's screen, through a window's path ---------------------------------------------

    // The window the Studio's screen is drawn in for the check, large enough for the scene at its inset.
    private const float WindowWidth = 640;
    private const float WindowHeight = 520;

    public static TheoryData<float> Scales => new() { 2, 3 };

    /// <summary>
    /// The Studio's azulejo screen, drawn as a WINDOW draws on Metal (<see cref="MetalBackend.RenderToDrawable"/>), with
    /// the tiles rasterized as a window rasterizes them, shows the hero as its golden does: cut at the scene's place, it
    /// is held to the golden at 2, and to the Reference's drawing of the scene at 3, within the browsers' tolerance.
    /// </summary>
    [SkippableTheory]
    [MemberData(nameof(Scales))]
    public void OnMetal_TheStudiosScreen_InAWindow_DrawsTheHeroAsItsGoldenDoes(float scale)
    {
        Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host.");
        var (w, h) = ((int)(WindowWidth * scale), (int)(WindowHeight * scale));
        var frame = Realize(new AzulejoScreen(), WindowWidth, WindowHeight, scale, rasterizer: WindowRasterizer.Value);

        using var backend = new MetalBackend();
        using var drawable = backend.CreateSurface(w, h);
        var texture = ((MetalRenderTarget)((RhiSurface)drawable).Target).Texture;
        backend.RenderToDrawable(frame, texture, MetalDevice.PixelFormatRgba8UnormSrgb, drawable: IntPtr.Zero);
        // Waits, and the queue runs in order: the window's frame, committed unwaited, is drawn too.
        using var offscreen = backend.CreateSurface(w, h);
        backend.Render(frame, offscreen);
        var window = new byte[w * h * 4];
        drawable.ReadPixelsSrgb(window);
        var drawn = new byte[w * h * 4];
        offscreen.ReadPixelsSrgb(drawn);
        window.AsSpan().SequenceEqual(drawn).Should().BeTrue("a window shows what the offscreen frame shows");

        AssertTheHeroAsTheGoldenDoes("Metal", scale, window, w);
    }

    /// <summary>The same through the frame a Vulkan swapchain draws through.</summary>
    [SkippableTheory]
    [MemberData(nameof(Scales))]
    public void OnVulkan_TheStudiosScreen_InAWindow_DrawsTheHeroAsItsGoldenDoes(float scale)
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        var (w, h) = ((int)(WindowWidth * scale), (int)(WindowHeight * scale));
        var frame = Realize(new AzulejoScreen(), WindowWidth, WindowHeight, scale, rasterizer: WindowRasterizer.Value);

        using var device = new VulkanDevice();
        using var renderer = new RhiRenderer(device);
        using var image = (VulkanRenderTarget)device.CreateRenderTarget(w, h);
        renderer.Render(frame, new SwapchainFrame(device, image, acquired: 0, rendered: 0));
        var window = new byte[w * h * 4];
        image.ReadPixelsSrgb(window);

        AssertTheHeroAsTheGoldenDoes("Vulkan", scale, window, w);
    }

    private void AssertTheHeroAsTheGoldenDoes(string backend, float scale, byte[] window, int windowWidth)
    {
        var (w, h) = ((int)(580 * scale), (int)(464 * scale));
        var inset = (int)(AzulejoScreen.SceneInset * scale);
        var scene = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            Array.Copy(window, ((y + inset) * windowWidth + inset) * 4, scene, y * w * 4, w * 4);

        byte[] expected;
        if (scale == Scale)
        {
            var (gw, gh, golden) = PngCodec.Decode(File.ReadAllBytes(Path.Combine(GoldensDirectory(), "azulejo-hero.png")));
            (gw, gh).Should().Be((w, h), "the golden is the scene at a scale of 2");
            expected = golden;
        }
        else
        {
            expected = Draw(Azulejo.HeroScene(), 580, 464, scale).Pixels;
        }

        var worst = 0;
        var worstAt = 0;
        var beyond = 0;
        for (var i = 0; i < scene.Length; i += 4)
        {
            var d = 0;
            for (var c = 0; c < 3; c++) d = Math.Max(d, Math.Abs(scene[i + c] - expected[i + c]));
            if (d > worst) (worst, worstAt) = (d, i / 4);
            if (d > HeroTolerance) beyond++;
        }
        var share = beyond / (double)(w * h);
        var said = $"{backend} at {scale}x: worst {worst}/255 at ({worstAt % w}, {worstAt / w}), {share:P2} of pixels beyond {HeroTolerance}";
        output.WriteLine(said);
        if (share <= 1 - HeroShare && worst <= HeroEdge) return;

        var failures = Path.Combine(Path.GetTempPath(), "photon-azulejo-window-failures");
        Directory.CreateDirectory(failures);
        var drawn = Path.Combine(failures, $"azulejo-hero-{backend.ToLowerInvariant()}-x{scale}.png");
        File.WriteAllBytes(drawn, PngCodec.Encode(w, h, scene));
        throw new Xunit.Sdk.XunitException(
            $"{said}; the bound is {HeroTolerance}/255 at {HeroShare:P0} of pixels and {HeroEdge}/255 at any. The window drew: {drawn}");
    }

    /// <summary>
    /// The rasterizer a window draws the tiles with: CoreGraphics on a Mac, Direct2D on Windows (one per run, as a
    /// window has one), the portable one elsewhere.
    /// </summary>
    private static readonly Lazy<IIconRasterizer> WindowRasterizer = new(() =>
    {
        if (OperatingSystem.IsMacOS()) return new CoreGraphicsIconRasterizer();
        if (OperatingSystem.IsWindows()) return new eQuantic.UI.Native.Shell.Windows.Graphics.Direct2DIconRasterizer();
        return new PortableIconRasterizer();
    });

    private static string GoldensDirectory([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "Goldens");
}
