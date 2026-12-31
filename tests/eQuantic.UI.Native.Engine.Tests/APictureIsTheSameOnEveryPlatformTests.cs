using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every platform decodes a picture into the same pixels, held to one table (<see cref="PictureCases"/>), and every
/// shell gives its window the loader that does. Android's loader reads the same table on a device, which no suite has:
/// <c>scripts/check-android-pictures.sh</c> runs <c>tests/AndroidPictures</c> there (#302).
/// </summary>
public partial class APictureIsTheSameOnEveryPlatformTests
{
    public static TheoryData<string> OnEveryPlatform => [.. PictureCases.Everywhere.Select(picture => picture.Name)];

    public static TheoryData<string> OnApple =>
        [.. ((PictureCase[])[.. PictureCases.Everywhere, .. PictureCases.WebP, PictureCases.WideGamut, PictureCases.Heif]).Select(picture => picture.Name)];

    [MacTheory]
    [MemberData(nameof(OnApple))]
    public void CoreGraphicsDecodesIt(string name) => Holds(new CoreGraphicsImageLoader(), name);

    [WindowsTheory]
    [MemberData(nameof(OnEveryPlatform))]
    [SupportedOSPlatform("windows")]
    public void WicDecodesIt(string name)
    {
        using var loader = new WicImageLoader();
        Holds(loader, name);
    }

    [GeneratedRegex(@"\bnew PhotonHost\(")]
    private static partial Regex BuildsAHost();

    /// <summary>The host's own property, set where it is built, and to something.</summary>
    [GeneratedRegex(@"\bnew PhotonHost\([^;]*\bImageLoader = (?!null\b)")]
    private static partial Regex GivesALoader();

    /// <summary>A line that is commented out sets nothing, and a comment's own punctuation ends no expression.</summary>
    [GeneratedRegex(@"//[^\n]*")]
    private static partial Regex Comments();

    /// <summary>
    /// Android's shell set none, and an <c>Image</c> there drew nothing where the same C# drew the picture on the other
    /// shells. The phones' shells build only for their own targets, so what a suite can read on any machine is their source.
    /// </summary>
    [Fact]
    public void AShellThatBuildsAWindowsHost_GivesItALoader()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", typeof(PhotonThemeController).Assembly.GetName().Name!)))
            here = here.Parent;
        here.Should().NotBeNull("the guard reads the shells' source, so it has to find the tree");

        var shells = Directory.EnumerateDirectories(Path.Combine(here!.FullName, "src"), "eQuantic.UI.Native.Shell.*")
            .Select(shell => (Name: Path.GetFileName(shell), Hosts: Directory.EnumerateFiles(shell, "*.cs")
                .Select(file => Comments().Replace(File.ReadAllText(file), "")).Where(code => BuildsAHost().IsMatch(code)).ToArray()))
            .Where(shell => shell.Hosts.Length > 0).ToArray();

        shells.Should().HaveCount(4, "Android, iOS, macOS and Windows each build a window's host");
        shells.Where(shell => !shell.Hosts.All(code => GivesALoader().IsMatch(code))).Select(shell => shell.Name).Should().BeEmpty(
            "a host with no loader draws every picture as an empty box, and says nothing");
    }

    private static void Holds(IImageLoader loader, string name)
    {
        var picture = ((PictureCase[])[.. PictureCases.Everywhere, .. PictureCases.WebP, PictureCases.WideGamut, PictureCases.Heif])
            .Single(each => each.Name == name);
        var image = loader.Load(picture.Source);
        image.Should().NotBeNull("the platform decodes {0}", picture.MediaType);
        picture.Difference(image!.Width, image.Height, image.Rgba).Should().BeNull();
    }
}
