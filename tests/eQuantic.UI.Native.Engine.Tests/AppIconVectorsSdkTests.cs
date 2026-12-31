using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.UI.Build;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A Photon app's icon written in C# draws its brand from the app's SVG (#2010): the native SDK writes the
/// <c>Vectors</c> catalog before each head's icon is drawn and hands it to eqicon beside the icon, as the web
/// SDK does. Each head's own target runs here, as it ships, with the eqicon of this build, on an
/// <c>Assets/AppIcon.cs</c> that draws <c>Vectors.Launcher</c>. Before, eqicon compiled the icon alone, so the
/// name was unknown and every head's icon failed: a native app's icon had to redraw its brand as shapes.
/// </summary>
public sealed class AppIconVectorsSdkTests : IDisposable
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(3);
    private readonly string _dir = Directory.CreateTempSubdirectory("eq-icon-vectors-").FullName;

    /// <summary>The brand: one square of the app's indigo, filling the whole canvas.</summary>
    private const string Launcher = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
          <rect width="100" height="100" fill="#4F46E5"/>
        </svg>
        """;

    /// <summary>An icon written as an app writes it: the factory, drawing the catalog's art across the icon.</summary>
    private const string Icon = """
        using eQuantic.UI.Primitives;

        namespace Acme.Probe;

        public sealed class AppIcon : IAppIcon
        {
            public VisualNode Build(ComponentContext context, AppIconUse use) =>
                Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill },
                    Drawing(Vectors.Launcher, SizeValue.Fill, label: "Probe"));
        }
        """;

    public AppIconVectorsSdkTests()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "Assets"));
        File.WriteAllText(Path.Combine(_dir, "Assets", "launcher.svg"), Launcher);
        File.WriteAllText(Path.Combine(_dir, "Assets", "AppIcon.cs"), Icon);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* a temp dir */ }
    }

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    /// <summary>The iOS asset catalog: the largest icon of the set is the indigo of the SVG.</summary>
    [Fact]
    public void OnIos_TheIconDrawsTheCatalogsArt()
    {
        Draw("-t:EqAppIcon", "-p:_EqPlatform=ios");

        var set = Path.Combine(_dir, "obj", "eQuantic", "Assets.xcassets");
        Directory.Exists(set).Should().BeTrue("the asset catalog is written");
        var largest = Directory.GetFiles(set, "*.png", SearchOption.AllDirectories).MaxBy(file => new FileInfo(file).Length);
        largest.Should().NotBeNull("the catalog holds the icon's sizes");
        CentreOf(largest!).Should().Be((79, 70, 229), "the icon draws Vectors.Launcher, the app's indigo");
    }

    /// <summary>
    /// The build that draws the icon hands it to Apple's packaging, with nothing left by a build before it. The catalog was
    /// collected before the tool wrote it, so an app built from nothing had no icon (#3393).
    /// </summary>
    [Fact]
    public void OnIos_TheBuildThatDrawsTheIconHandsItToThePackage()
    {
        var output = Draw("-t:EqAppIcon", "-p:_EqPlatform=ios", "-getItem:ImageAsset");

        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        json.RootElement.GetProperty("Items").GetProperty("ImageAsset").EnumerateArray()
            .Select(item => Path.GetFileName(item.GetProperty("Identity").GetString()!))
            .Should().BeEquivalentTo("AppIcon.png", "Contents.json");
    }

    /// <summary>
    /// The manifest names the catalog as the disk spells it, which is what Apple's packaging compares it with. A family from
    /// Google Fonts makes <c>obj/equantic</c> first, and where a disk reads both spellings as one folder the icon was left
    /// out of the app without a word (#3393). On Linux they are two folders, and what is held is that the right one is named.
    /// </summary>
    [Fact]
    public void OnIos_TheManifestNamesTheCatalogAsTheDiskSpellsIt()
    {
        var obj = Path.Combine(_dir, "obj");
        Directory.CreateDirectory(Path.Combine(obj, "equantic", "fonts"));

        Draw("-t:EqAppIcon", "-p:_EqPlatform=ios");

        var folder = Directory.GetDirectories(obj).Single(found => Directory.Exists(Path.Combine(found, "Assets.xcassets")));
        File.ReadAllText(Path.Combine(folder, "AppIcon.plist")).Should()
            .Contain($"<string>obj/{Path.GetFileName(folder)}/Assets.xcassets/AppIcon.appiconset</string>");
    }

    /// <summary>
    /// A manifest an earlier version wrote is newer than the icon, and still written again when it names another folder:
    /// who takes the new version has the icon with no clean (#3393).
    /// </summary>
    [Fact]
    public void OnIos_AManifestThatNamesAnotherFolderIsWrittenAgain()
    {
        Draw("-t:EqAppIcon", "-p:_EqPlatform=ios");
        var manifest = Directory.GetFiles(Path.Combine(_dir, "obj"), "AppIcon.plist", SearchOption.AllDirectories).Single();
        var right = File.ReadAllText(manifest);
        File.WriteAllText(manifest, right.Replace("Assets.xcassets", "Elsewhere.xcassets"));

        Draw("-t:EqAppIcon", "-p:_EqPlatform=ios");

        File.ReadAllText(manifest).Should().Be(right);
    }

    /// <summary>The Android launcher's mipmaps, drawn before the resources are collected.</summary>
    [Fact]
    public void OnAndroid_TheLauncherDrawsTheCatalogsArt()
    {
        Draw("-t:EqAndroidIcon", "-p:_EqPlatform=android");

        CentreOf(Mipmap("xxxhdpi")).Should().Be((79, 70, 229), "the launcher draws Vectors.Launcher");
    }

    /// <summary>
    /// Android is told of each file of its icon by name, before the file exists, so the names the SDK declares and the
    /// files the tool writes are the same, each under the name it has in the package (#3344).
    /// </summary>
    [Fact]
    public void OnAndroid_EveryFileTheSdkDeclaresIsWrittenWhereItSays()
    {
        var declared = Declared();

        declared.Select(file => file.Link).Should().BeEquivalentTo(
            AndroidIcons.Files("Resources").Select(file => file.Replace('\\', '/')));
        declared.Should().OnlyContain(file => File.Exists(Path.Combine(_dir, file.Path)));
        declared.Should().OnlyContain(file => file.Path.Replace('\\', '/').EndsWith(file.Link.Substring("Resources".Length)));
    }

    /// <summary>An app with an adaptive icon of its own, whose layers move apart, keeps it: two of one name do not build.</summary>
    [Fact]
    public void OnAndroid_AnAdaptiveIconOfTheAppsOwnStands()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "Resources", "mipmap-anydpi-v26"));
        File.WriteAllText(Path.Combine(_dir, "Resources", "mipmap-anydpi-v26", "ic_launcher.xml"), "<adaptive-icon/>");

        Declared().Select(file => file.Link).Should().HaveCount(5).And.OnlyContain(link => link.EndsWith("ic_launcher_artwork.png"));
    }

    /// <summary>The resources the SDK declares for the icon, once its target has run.</summary>
    private List<(string Path, string Link)> Declared()
    {
        var output = Draw("-t:EqAndroidIcon", "-p:_EqPlatform=android", "-getItem:AndroidResource");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        return json.RootElement.GetProperty("Items").GetProperty("AndroidResource").EnumerateArray()
            .Where(item => item.TryGetProperty("_EqAppIcon", out var mark) && mark.GetString() == "true")
            .Select(item => (item.GetProperty("Identity").GetString()!, item.GetProperty("Link").GetString()!)).ToList();
    }

    /// <summary>
    /// The icon drawn with no target framework, as restore draws it for every platform an app could ask for:
    /// its Android mipmaps come out of the same catalog.
    /// </summary>
    [Fact]
    public void WithNoTargetFramework_TheIconDrawsTheCatalogsArt()
    {
        Draw("-t:EqAppIcon", "-p:TargetFramework=");

        CentreOf(Mipmap("xxxhdpi")).Should().Be((79, 70, 229), "the icon restore draws is Vectors.Launcher too");
    }

    /// <summary>
    /// The Windows executable's icon, written before the compiler embeds it: its 256-pixel image, the one that
    /// travels as a PNG inside the <c>.ico</c>, is the indigo of the SVG.
    /// </summary>
    [Fact]
    public void OnWindows_TheExecutablesIconIsDrawnFromTheCatalog()
    {
        Draw("-t:EqAppIcon", "-p:_EqWindowsHead=true");

        var ico = Path.Combine(_dir, "obj", "eQuantic", "Acme.Probe.ico");
        File.Exists(ico).Should().BeTrue("the executable's icon is written");
        Centre(LargestImageOf(File.ReadAllBytes(ico))).Should().Be((79, 70, 229),
            "the executable's icon draws Vectors.Launcher");
    }

    /// <summary>
    /// The 256-pixel image of an <c>.ico</c>, a PNG inside it. Each entry of the directory after the six bytes of the
    /// header is sixteen bytes, its width first (0 for 256), its length at eight and its offset at twelve.
    /// </summary>
    private static byte[] LargestImageOf(byte[] ico)
    {
        var count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
        for (var i = 0; i < count; i++)
        {
            var entry = ico.AsSpan(6 + 16 * i, 16);
            if (entry[0] != 0) continue;
            var length = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
            var offset = BinaryPrimitives.ReadInt32LittleEndian(entry[12..]);
            return ico.AsSpan(offset, length).ToArray();
        }
        throw new Xunit.Sdk.XunitException("the .ico holds no 256-pixel image");
    }

    private string Mipmap(string bucket) =>
        Path.Combine(_dir, "Assets", ".generated", "android", "res", $"mipmap-{bucket}", "ic_launcher_artwork.png");

    /// <summary>The colour at the centre of the PNG at <paramref name="path"/>, as red, green and blue.</summary>
    private static (int R, int G, int B) CentreOf(string path)
    {
        File.Exists(path).Should().BeTrue($"{path} is written");
        return Centre(File.ReadAllBytes(path));
    }

    /// <summary>The colour at the centre of the PNG <paramref name="png"/>, as red, green and blue.</summary>
    private static (int R, int G, int B) Centre(byte[] png)
    {
        var (width, height, rgba) = PngCodec.Decode(png);
        var at = ((height / 2) * width + width / 2) * 4;
        return (rgba[at], rgba[at + 1], rgba[at + 2]);
    }

    /// <summary>
    /// The native SDK's <paramref name="target"/> on a consumer in the test's folder, with this build's eqicon
    /// and tasks. The catalog is not asked for: the icon's target writes it first, or this fails.
    /// </summary>
    private string Draw(string target, string platform, params string[] more)
    {
        var sdkDir = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Sdk.Native", "Sdk");
        var project = Path.Combine(_dir, "Acme.Probe.csproj");
        File.WriteAllText(project, $"""
            <Project>
                <Import Project="{Path.Combine(sdkDir, "Sdk.props")}" />
                <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <OutputType>Exe</OutputType>
                    <Configuration>Debug</Configuration>
                    <ApplicationId>tech.equantic.probe</ApplicationId>
                    <ApplicationTitle>Probe</ApplicationTitle>
                </PropertyGroup>
                <Import Project="{Path.Combine(sdkDir, "Sdk.targets")}" />
            </Project>
            """);
        var tools = AppContext.BaseDirectory;
        var (exit, output, error) = ChildProcess.Dotnet(
        [
            "msbuild", project, "-nologo", target, platform,
            $"-p:_EqIconToolDir={tools}", $"-p:_EqTasksAssembly={Path.Combine(tools, "eQuantic.UI.Sdk.Tasks.dll")}",
            .. more,
        ], Deadline, RepoRoot());
        exit.Should().Be(0, $"the icon draws Vectors.Launcher, which the catalog beside it defines:\n{output}{error}");
        return output;
    }
}
