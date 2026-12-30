using System.Xml.Linq;
using eQuantic.UI.Build;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The icon an Android launcher cuts its own shape from (#3344). A plain picture was put, smaller, in a circle of the
/// launcher's. The launcher cuts the middle 72 of a drawing of 108, so the artwork stands there, whole.
/// </summary>
public sealed class AndroidIconsTests : IDisposable
{
    private const int Source = 1024;
    private static readonly (string Bucket, int Size)[] Buckets =
        [("mdpi", 108), ("hdpi", 162), ("xhdpi", 216), ("xxhdpi", 324), ("xxxhdpi", 432)];

    private readonly string _dir = Directory.CreateTempSubdirectory("eq-android-icon-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    /// <summary>What the shape is cut from is the artwork as it is, edge to edge, in every density.</summary>
    [Fact]
    public void TheArtworkFillsWhatTheLauncherShows()
    {
        // No part of a gradient is the whole of it made smaller, as the middle of four quarters is.
        var artwork = Gradient();
        AndroidIcons.Write(_dir, Source, artwork);

        foreach (var (bucket, size) in Buckets)
        {
            var (width, height, drawn) = Picture(bucket);
            (width, height).Should().Be((size, size), bucket);

            var shown = size * 2 / 3;
            var margin = size / 6;
            var middle = new byte[shown * shown * 4];
            for (var y = 0; y < shown; y++)
                Array.Copy(drawn, ((y + margin) * size + margin) * 4, middle, y * shown * 4, shown * 4);
            middle.Should().Equal(Downscale.Box(artwork, Source, shown), $"{bucket}: the whole artwork, and nothing else, is in the middle");
        }
    }

    /// <summary>
    /// Around it the artwork goes on in the colour it ends in on that side, opaque, so a launcher that moves the drawing
    /// under its shape shows no edge.
    /// </summary>
    [Fact]
    public void AroundItTheArtworkGoesOn()
    {
        AndroidIcons.Write(_dir, Source, Quarters());

        foreach (var (bucket, size) in Buckets)
        {
            var (_, _, drawn) = Picture(bucket);
            (byte, byte, byte, byte) At(int x, int y)
            {
                var i = (y * size + x) * 4;
                return (drawn[i], drawn[i + 1], drawn[i + 2], drawn[i + 3]);
            }

            var (near, far, last) = (size / 4, size * 3 / 4, size - 1);
            new[] { At(0, 0), At(near, 0), At(0, near) }.Should().AllSatisfy(pixel => pixel.Should().Be(Red, bucket));
            new[] { At(last, 0), At(far, 0), At(last, near) }.Should().AllSatisfy(pixel => pixel.Should().Be(Green, bucket));
            new[] { At(0, last), At(near, last), At(0, far) }.Should().AllSatisfy(pixel => pixel.Should().Be(Blue, bucket));
            new[] { At(last, last), At(far, last), At(last, far) }.Should().AllSatisfy(pixel => pixel.Should().Be(White, bucket));
        }
    }

    /// <summary>The icon the manifest names is an adaptive one, and each of its layers is a picture that was written.</summary>
    [Fact]
    public void TheIconNamesTheArtwork()
    {
        AndroidIcons.Write(_dir, Source, Quarters());

        var icon = XDocument.Load(Path.Combine(_dir, "mipmap-anydpi-v26", "ic_launcher.xml")).Root!;
        icon.Name.LocalName.Should().Be("adaptive-icon");
        icon.Elements().Select(layer => layer.Name.LocalName).Should().Equal("background", "foreground");
        XNamespace android = "http://schemas.android.com/apk/res/android";
        icon.Elements().Select(layer => layer.Attribute(android + "drawable")!.Value)
            .Should().OnlyContain(drawable => drawable == "@mipmap/ic_launcher_artwork");

        Directory.GetFiles(_dir, "*", SearchOption.AllDirectories).Should().BeEquivalentTo(AndroidIcons.Files(_dir),
            "an icon the tool finds in date is one whose every file is there");
    }

    /// <summary>An artwork no two pixels far apart of which are alike: it goes from one corner's colour to the others'.</summary>
    private static byte[] Gradient()
    {
        var pixels = new byte[Source * Source * 4];
        for (var y = 0; y < Source; y++)
            for (var x = 0; x < Source; x++)
            {
                var i = (y * Source + x) * 4;
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ((byte)(x / 4), (byte)(y / 4), 0, 255);
            }
        return pixels;
    }

    private static readonly (byte, byte, byte, byte) Red = (200, 0, 0, 255), Green = (0, 200, 0, 255),
        Blue = (0, 0, 200, 255), White = (255, 255, 255, 255);

    /// <summary>An artwork whose four quarters are of four colours, so each side of it ends in its own.</summary>
    private static byte[] Quarters()
    {
        var pixels = new byte[Source * Source * 4];
        for (var y = 0; y < Source; y++)
            for (var x = 0; x < Source; x++)
            {
                var i = (y * Source + x) * 4;
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) =
                    (x < Source / 2, y < Source / 2) switch
                    {
                        (true, true) => Red,
                        (false, true) => Green,
                        (true, false) => Blue,
                        _ => White,
                    };
            }
        return pixels;
    }

    private (int Width, int Height, byte[] Rgba) Picture(string bucket) =>
        PngCodec.Decode(File.ReadAllBytes(Path.Combine(_dir, $"mipmap-{bucket}", "ic_launcher_artwork.png")));
}
