using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An <see cref="Image"/> with a <see cref="Image.DarkSource"/> draws that artwork in dark mode and its
/// <see cref="Image.Source"/> in light mode, as the web shows one of the pair by the palette's mode, and a mode
/// switched with the window open draws the other (#1945). Before, Photon read <see cref="Image.Source"/> alone: a
/// dark window drew the light artwork, an ink wordmark on a dark surface.
/// </summary>
public class AnImageDrawsTheArtworkOfItsModeTests
{
    /// <summary>Each artwork a single pixel of its own colour, and the sources asked for, in order.</summary>
    private sealed class PairLoader : IImageLoader
    {
        public List<string> Asked { get; } = [];

        public RgbaImage? Load(string source)
        {
            Asked.Add(source);
            return source switch
            {
                "ink.png" => new RgbaImage(1, 1, [20, 24, 28, 255]),
                "white.png" => new RgbaImage(1, 1, [250, 250, 250, 255]),
                _ => null,
            };
        }
    }

    private static readonly Image Wordmark = new("ink.png", 60, 20, darkSource: "white.png");

    private static PhotonHost Host(ThemeMode mode, PairLoader loader) =>
        new(Wordmark, PhotonTheme.Instance, TestSettings.In(mode), 200, 100) { ImageLoader = loader };

    /// <summary>The one texel of the texture the frame draws.</summary>
    private static byte[] Drawn(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var list = builder.Build();
        list.Textures.Should().HaveCount(1, "the image draws one artwork");
        return list.Textures[0].Alpha;
    }

    [Fact]
    public void InLightMode_TheImageDrawsItsSource()
    {
        var loader = new PairLoader();

        Drawn(Host(ThemeMode.Light, loader)).Should().Equal(20, 24, 28, 255);
        loader.Asked.Should().Equal("ink.png");
    }

    [Fact]
    public void InDarkMode_TheImageDrawsItsDarkSource()
    {
        var loader = new PairLoader();

        Drawn(Host(ThemeMode.Dark, loader)).Should().Equal(250, 250, 250, 255);
        loader.Asked.Should().Equal("white.png");
    }

    [Fact]
    public void AModeSwitchedWithTheWindowOpen_DrawsTheOtherArtwork_EachDecodedOnce()
    {
        var loader = new PairLoader();
        var host = Host(ThemeMode.Light, loader);
        Drawn(host).Should().Equal(20, 24, 28, 255);

        host.Settings = host.Settings with { Mode = ThemeMode.Dark };
        Drawn(host).Should().Equal(new byte[] { 250, 250, 250, 255 }, "the window turned dark, and so did the wordmark");

        host.Settings = host.Settings with { Mode = ThemeMode.Light };
        Drawn(host).Should().Equal(20, 24, 28, 255);
        loader.Asked.Should().Equal(["ink.png", "white.png"], "the cache keys each artwork by its own source");
    }

    [Fact]
    public void AnImageWithNoDarkSource_DrawsItsSourceInDarkMode()
    {
        var loader = new PairLoader();
        var host = new PhotonHost(new Image("ink.png", 60, 20), PhotonTheme.Instance, TestSettings.Dark, 200, 100)
        {
            ImageLoader = loader,
        };

        Drawn(host).Should().Equal(new byte[] { 20, 24, 28, 255 }, "one image serves both modes, the common case");
    }
}
