using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Text.Json;
using eQuantic.UI.Build;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A photograph is shown the way up its file says (#3072), and one reading of that serves the loaders, a picked picture's
/// size and the size <c>Images</c> states. That each platform's loader turns the pixels is
/// <see cref="APictureIsTheSameOnEveryPlatformTests"/>'s, which needs the platform. This is what holds on any machine.
/// </summary>
public class APhotographStandsUprightTests
{
    private static readonly PictureCase[] Read =
        [.. PictureCases.Everywhere, .. PictureCases.WebP, PictureCases.WideGamut];

    public static TheoryData<string> Pictures => [.. Read.Select(picture => picture.Name)];

    [Theory]
    [MemberData(nameof(Pictures))]
    public void TheBuildStatesTheSizeALoaderAnswers(string name)
    {
        var picture = Read.Single(each => each.Name == name);

        var read = PictureHeader.For(picture.MediaType.Replace("image/", "."))!.Read(picture.Bytes);

        (read.Width, read.Height).Should().Be((picture.Width, picture.Height));
    }

    [Theory]
    [MemberData(nameof(Pictures))]
    public void APickedPictureStatesTheSizeItIsShownAt(string name)
    {
        var picture = Read.Single(each => each.Name == name);
        // A WebP's header is not measured, and a picked one says no size.
        var stated = picture.MediaType == "image/webp" ? (0, 0) : (picture.Width, picture.Height);

        ImageHeader.Measure(picture.Bytes).Should().Be(stated);
    }

    [Fact]
    public void TheOrientationIsTheOneTheFileStates()
    {
        int? Exif(string name) => ImageHeader.OrientationOf(Read.Single(each => each.Name == name).Bytes)?.Exif;

        Enumerable.Range(1, 8).Select(turn => Exif($"jpeg-turned-{turn}")).Should().Equal(1, 2, 3, 4, 5, 6, 7, 8);
        Exif("jpeg-turned-late").Should().Be(6);
        Exif("png-turned-5").Should().Be(5);
        Exif("png-turned-late").Should().Be(1, "a browser ignores a PNG's EXIF after the picture's data");
        Exif("webp-turned").Should().Be(1, "Chrome and Firefox ignore a WebP's");
        Exif("jpeg").Should().Be(1);
        ImageHeader.OrientationOf(PictureCases.Heif.Bytes).Should().BeNull("only the platform that decodes a HEIF can tell");
        ImageHeader.OrientationOf([]).Should().BeNull();
    }

    /// <summary>EXIF that is cut anywhere, or states no turn, leaves the picture as it is stored.</summary>
    [Fact]
    public void AnOrientationThatCannotBeRead_IsUpright()
    {
        var bytes = PictureCases.Everywhere.Single(each => each.Name == "jpeg-turned-6").Bytes;
        for (var length = 2; length < bytes.Length; length++)
            ImageHeader.OrientationOf(bytes.AsSpan(0, length))!.Value.Exif.Should().BeOneOf(1, 6);

        new[] { -1, 0, 9, 256 + 6, int.MaxValue }.Select(exif => new ImageOrientation(exif)).Should().OnlyContain(turn => turn == ImageOrientation.Upright);
    }

    /// <summary>Six pixels stored 0 1 2 over 3 4 5, and the rows each turn shows.</summary>
    [Theory]
    [InlineData(1, 3, "012345")]
    [InlineData(2, 3, "210543")]
    [InlineData(3, 3, "543210")]
    [InlineData(4, 3, "345012")]
    [InlineData(5, 2, "031425")]
    [InlineData(6, 2, "304152")]
    [InlineData(7, 2, "524130")]
    [InlineData(8, 2, "251403")]
    public void ThePixelsAreTurned(int exif, int width, string shown)
    {
        var stored = new RgbaImage(3, 2, [.. Enumerable.Range(0, 6).SelectMany(pixel => (byte[])[(byte)pixel, 10, 20, (byte)(200 + pixel)])]);

        var turned = stored.Turned(new ImageOrientation(exif));

        (turned.Width, turned.Height).Should().Be((width, 6 / width));
        string.Concat(turned.Rgba.Chunk(4).Select(pixel => pixel[0])).Should().Be(shown);
        turned.Rgba.Chunk(4).Should().OnlyContain(pixel => pixel[1] == 10 && pixel[2] == 20 && pixel[3] == 200 + pixel[0], "a pixel moves whole");
        stored.Rgba[0].Should().Be(0, "the picture turned is another");
    }

    /// <summary>The catalog's fixtures, which are asked of the browsers too: an AVIF on its side is among them.</summary>
    [MacFact]
    public void OnApple_EachFixtureIsAsBigAsTheBrowsersShowIt() => HoldsTheFixtures(new CoreGraphicsImageLoader(), ".png", ".jpg", ".gif", ".webp", ".avif");

    [WindowsFact]
    [SupportedOSPlatform("windows")]
    public void OnWindows_EachFixtureIsAsBigAsTheBrowsersShowIt()
    {
        using var loader = new WicImageLoader();
        HoldsTheFixtures(loader, ".png", ".jpg", ".gif");
    }

    private static string Fixtures([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "Fixtures", "Pictures");

    private static void HoldsTheFixtures(IImageLoader loader, params string[] decoded)
    {
        var folder = Fixtures();
        using var sizes = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "sizes.json")));
        var pictures = sizes.RootElement.EnumerateObject().Where(size => decoded.Contains(Path.GetExtension(size.Name))).ToArray();

        pictures.Should().HaveCountGreaterThan(5);
        pictures.Select(size => loader.Load(Path.Combine(folder, size.Name)) is { } image ? $"{size.Name} {image.Width}x{image.Height}" : $"{size.Name} none")
            .Should().Equal(pictures.Select(size => $"{size.Name} {size.Value.GetProperty("width")}x{size.Value.GetProperty("height")}"));
    }
}
