using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The pictures screen's frames on Photon (#682): <see cref="PictureFrames"/>, the file both samples compile, laid out at the
/// width the dashboard gives it in a 1280 wide window, puts each picture where <c>pictures.spec.ts</c> read it in Chromium and
/// Firefox, within half a point. The numbers below are those browsers' rectangles, from the first picture's corner.
/// </summary>
public class ThePicturesScreenOnPhotonTests
{
    /// <summary>The dashboard's page in a 1280 wide window: less the 224 sidebar and the 20 of padding on each side.</summary>
    private const float Width = 1016;

    private const float Height = 2400;

    /// <summary>Each picture as one colour, named by its source, so a pixel says whose box it is in.</summary>
    private sealed class Colours : IImageLoader
    {
        public RgbaImage? Load(string source) => source switch
        {
            "portrait" => new RgbaImage(1, 1, [200, 40, 40, 255]),
            "workshop" => new RgbaImage(1, 1, [40, 120, 60, 255]),
            _ => null,
        };
    }

    private static PhotonHost Host() => new(
        new PictureFrames(new ImageSource("portrait", 1080, 1447), new ImageSource("workshop", 960, 717)),
        PhotonTheme.Instance, TestSettings.Light, Width, Height)
    {
        ImageLoader = new Colours(),
    };

    /// <summary>The label, x, y, width and height of each picture in the browsers: Chromium 145 and Firefox 146, which agree
    /// within a tenth of a point.</summary>
    public static TheoryData<string, float, float, float, float> Browsers => new()
    {
        { "A figure before two hills, cut to four by five", 0, 0, 540, 675 },
        { "The same figure, cut to four by three", 0, 695, 540, 405 },
        { "The workshop's hills", 17, 1137, 286, 214.5f },
        // The browsers' rectangle of a zoomed picture is the scaled one; its frame, which is what takes the room, is this.
        { "The figure, closer", 0, 1416.5f, 540, 303.75f },
        { "The workshop, beside a taller column", 0, 1740.25f, 800, 597.5f },
    };

    [Theory]
    [MemberData(nameof(Browsers))]
    public void APictureStands_WhereTheBrowsersPutIt(string label, float x, float y, float width, float height)
    {
        var host = Host();
        host.RenderFrame(new DisplayListBuilder());
        var pictures = host.Semantics().Where(node => node.Role == SemanticRole.Image).ToList();
        var origin = pictures[0].Bounds;
        var at = pictures.Single(node => node.Label == label).Bounds;

        (at.X - origin.X).Should().BeApproximately(x, 0.5f);
        (at.Y - origin.Y).Should().BeApproximately(y, 0.5f);
        at.Width.Should().BeApproximately(width, 0.5f);
        at.Height.Should().BeApproximately(height, 0.5f);
    }

    /// <summary>The frames as the Reference backend draws them, beside the golden: each picture's colour inside its box, the
    /// page's outside it.</summary>
    [Fact]
    public void TheFrames_AreDrawn_EachPictureInItsBox()
    {
        var host = Host();
        var builder = new DisplayListBuilder();
        builder.Clear(PhotonTheme.Instance.Background.Resolve(ThemeMode.Light, ContrastLevel.Standard));
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface((int)Width, (int)Height);
        backend.Render(builder.Build(), surface);
        var rgba = new byte[(int)Width * (int)Height * 4];
        surface.ReadPixelsSrgb(rgba);

        (byte R, byte G, byte B) At(float x, float y)
        {
            var i = ((int)y * (int)Width + (int)x) * 4;
            return (rgba[i], rgba[i + 1], rgba[i + 2]);
        }

        foreach (var picture in host.Semantics().Where(node => node.Role == SemanticRole.Image))
        {
            var box = picture.Bounds;
            var colour = picture.Label.Contains("workshop") ? ((byte)40, (byte)120, (byte)60) : ((byte)200, (byte)40, (byte)40);
            At(box.X + box.Width / 2, box.Y + box.Height / 2).Should().Be(colour, $"the middle of {picture.Label}");
            At(box.X + box.Width / 2, box.Y + 2).Should().Be(colour, $"the top of {picture.Label}");
            At(box.X + box.Width / 2, box.Y + box.Height - 3).Should().Be(colour, $"the foot of {picture.Label}");
        }
        GoldenImage.Match(surface, "pictures-frames");
    }
}
