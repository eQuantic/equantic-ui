using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Each design language's shadow list (#2482), drawn through the Reference backend from the same
/// <see cref="ShadowScenes"/> the web dashboard serves at <c>/shadows</c>, at a scale of 2, into the goldens BOTH
/// targets are compared with: <c>scripts/check-cross-target-goldens.cs</c> photographs each scene in a browser and holds
/// it to these PNGs.
/// <para>
/// Beside each golden, what it must show, read from the pixels: a golden alone would hold whatever was drawn the day it
/// was recorded.
/// </para>
/// </summary>
public class ShadowSceneGoldenTests
{
    private const float Scale = 2;

    private static (byte[] Pixels, int Width) Draw(VisualNode scene, float width, float height, string golden)
    {
        var (w, h) = ((int)(width * Scale), (int)(height * Scale));
        var host = new PhotonHost(scene, PhotonTheme.Instance, TestSettings.Light, width, height)
        {
            RenderScale = Scale,
            SmoothScroll = false,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(w, h);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[w * h * 4];
        surface.ReadPixelsSrgb(pixels);
        GoldenImage.Match(w, h, pixels, golden);
        return (pixels, w);
    }

    private static Color At((byte[] Pixels, int Width) drawn, float xDp, float yDp)
    {
        var i = ((int)(yDp * Scale) * drawn.Width + (int)(xDp * Scale)) * 4;
        return Color.FromRgb(drawn.Pixels[i], drawn.Pixels[i + 1], drawn.Pixels[i + 2]);
    }

    private static void ShouldBeNear(Color actual, Color expected, string because)
    {
        Math.Abs(actual.R - expected.R).Should().BeLessThanOrEqualTo(2, $"red: {because}, read {actual}");
        Math.Abs(actual.G - expected.G).Should().BeLessThanOrEqualTo(2, $"green: {because}, read {actual}");
        Math.Abs(actual.B - expected.B).Should().BeLessThanOrEqualTo(2, $"blue: {because}, read {actual}");
    }

    private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);

    [Fact]
    public void TheDefinition_TheFirstOnTop_CutUnderTheBox_AndASquareCorner()
    {
        var drawn = Draw(ShadowScenes.Definition(), 172, 88, "shadow-definition");

        ShouldBeNear(At(drawn, 69, 44), Color.FromRgb(0xFF, 0, 0), "5 out of the edge, the first ring is on top");
        ShouldBeNear(At(drawn, 79, 44), Color.FromRgb(0, 0, 0xFF), "15 out, only the second reaches");
        ShouldBeNear(At(drawn, 128, 44), White, "under a box with no fill, the page");
        ShouldBeNear(At(drawn, 157, 73), Color.FromRgb(0, 0, 0), "the corner of a spread square box is square");
    }

    [Fact]
    public void Polaris_DrawsItsRimInside_AndTheHoveredOutline()
    {
        var drawn = Draw(ShadowScenes.Polaris(), 240, 72, "shadow-polaris");

        ShouldBeNear(At(drawn, 60, 49.5f), Color.FromRgb(0xB5, 0xB5, 0xB5), "the row inside the bottom edge, the first layer");
        ShouldBeNear(At(drawn, 20.25f, 36), Color.FromRgb(0xE6, 0xE6, 0xE6), "the ring of black at a tenth, at the side");

        var outline = Color.FromRgb(0x1A, 0x1A, 0x1A);
        ShouldBeNear(At(drawn, 180, 21), outline, "the outer layer above the hovered button");
        ShouldBeNear(At(drawn, 139.5f, 36), outline, "and at its side, by its spread");
        ShouldBeNear(At(drawn, 180, 50.5f), White, "offset up, it casts nothing below");
        At(drawn, 180, 22.25f).R.Should().BeInRange(78, 84, "the highlight inside its top, white at 0.24");
        ShouldBeNear(At(drawn, 180, 49.5f), Color.FromRgb(0, 0, 0), "the black layer inside its bottom");
    }

    [Fact]
    public void AntsDrawer_ShadesTheWindowBeforeIt()
    {
        var drawn = Draw(ShadowScenes.Drawer(), 240, 160, "shadow-drawer");

        ShouldBeNear(At(drawn, 20, 80), White, "far from the panel, the window");
        At(drawn, 119, 80).R.Should().BeLessThan((byte)(At(drawn, 100, 80).R - 5), "darkest against the panel");
        At(drawn, 100, 80).R.Should().BeLessThan(255, "and fading toward the window's start");
        ShouldBeNear(At(drawn, 180, 80), White, "the panel itself, with nothing of the shadow in it");
    }

    [Theory]
    [InlineData("shadow-fluent")]
    [InlineData("shadow-material")]
    public void ACard_CastsItsListBelow_MoreThanAbove(string name)
    {
        var scene = name == "shadow-fluent" ? ShadowScenes.Fluent() : ShadowScenes.Material();
        var drawn = Draw(scene, 180, 130, name);

        At(drawn, 90, 102).R.Should().BeLessThan((byte)(At(drawn, 90, 18).R - 5), "the key layer is cast down");
        ShouldBeNear(At(drawn, 90, 60), White, "the card, with nothing of the shadow in it");
        ShouldBeNear(At(drawn, 2, 2), White, "and the page far from it");
    }

    [Fact]
    public void CurasStamp_IsWhiteThenGreenInsideItsEdge()
    {
        var drawn = Draw(ShadowScenes.Stamp(), 120, 120, "shadow-stamp");

        ShouldBeNear(At(drawn, 22, 60), White, "5 dp of white inside the edge");
        ShouldBeNear(At(drawn, 25.75f, 60), Color.FromRgb(0x1B, 0x5E, 0x4B), "then a dp and a half of green");
        ShouldBeNear(At(drawn, 30, 60), Color.FromRgb(0xE6, 0xEF, 0xEA), "then the field");
        ShouldBeNear(At(drawn, 18, 60), White, "nothing outside it");
    }
}
