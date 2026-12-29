using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The web SDK's image step, run as it ships (#682): a consumer with pictures under <c>wwwroot</c> gets the <c>Images</c>
/// catalog, written by the eqicon of this build, is told of a file it could not read, and gets the catalog written again
/// only when a picture changes. The twin of <see cref="VectorCatalogSdkTests"/>, on the one SDK that serves a web root.
/// </summary>
public sealed class ImageCatalogSdkTests : IDisposable
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(3);
    private readonly string _dir = Directory.CreateTempSubdirectory("eq-image-sdk-").FullName;

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* a temp dir */ }
    }

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    private static string Fixture(string name) =>
        Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Native.Engine.Tests", "Fixtures", "Pictures", name);

    private string CatalogFile => Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Images", "Images.g.cs");

    [Fact]
    public void ThePicturesUnderTheWebRoot_AreTheAppsImageCatalog()
    {
        Put("images/hero.PNG", "png-31x17.png");
        Put("brand/mark.svg", "sized-132x35.svg");
        Put("_equantic/icons/icon-192.png", "png-31x17.png");
        File.WriteAllText(Path.Combine(_dir, "wwwroot", "images", "broken.png"), "text under a picture's name");

        // A run that asks for items prints no log, so the first one is read for what was said and a second, which skips
        // the target, for the items it still gives the compiler and a clean.
        var said = ImageStep();
        var output = ImageStep("-getItem:Compile", "-getItem:FileWrites");

        File.ReadAllText(CatalogFile).Should().Contain("global using Acme.Probe;")
            .And.Contain("public static readonly ImageSource Hero = new(\"/images/hero.PNG\", 31f, 17f);",
                "a picture's extension is read whatever its case")
            .And.Contain("public static readonly ImageSource BrandMark = new(\"/brand/mark.svg\", 132f, 35f);")
            .And.NotContain("icon-192").And.NotContain("Broken");
        said.Should().Contain("warning EQ4016: no member of Images for 'images/broken.png'");
        Items(output, "Compile").Should().Contain(Path.GetFullPath(CatalogFile));
        Items(output, "FileWrites").Should().Contain(Path.GetFullPath(CatalogFile), "a clean removes the catalog");
    }

    /// <summary>A build that changes no picture starts no eqicon: the target is skipped, the catalog keeps its time, and
    /// it is still a compile input. A picture replaced, one added and the last one deleted each run it again.</summary>
    [Fact]
    public void TheCatalog_IsWrittenAgainOnlyWhenThePicturesChange()
    {
        Put("hero.png", "png-31x17.png");
        ImageStep("-v:n").Should().Contain("eqicon:", "the log says when the tool runs");
        var written = File.GetLastWriteTimeUtc(CatalogFile);

        ImageStep("-v:n").Should().NotContain("eqicon:", "a skipped target starts no tool");

        File.GetLastWriteTimeUtc(CatalogFile).Should().Be(written);
        Items(ImageStep("-getItem:Compile"), "Compile").Should().Contain(Path.GetFullPath(CatalogFile));

        // Replaced by one of another size, with a time of its own, as a designer's export has.
        Put("hero.png", "turned-17x31.png");
        File.SetLastWriteTimeUtc(Path.Combine(_dir, "wwwroot", "hero.png"), DateTime.UtcNow);
        ImageStep();
        File.ReadAllText(CatalogFile).Should().Contain("new(\"/hero.png\", 17f, 31f);");

        // Replaced by one older than the catalog, as a copy keeps the file's own time.
        Put("hero.png", "png-31x17.png");
        File.SetLastWriteTimeUtc(Path.Combine(_dir, "wwwroot", "hero.png"), DateTime.UtcNow.AddDays(-30));
        ImageStep();
        File.ReadAllText(CatalogFile).Should().Contain("new(\"/hero.png\", 31f, 17f);");

        // Added with an old time: only the record of the set sees it.
        Put("old.gif", "gif-33x19.gif");
        File.SetLastWriteTimeUtc(Path.Combine(_dir, "wwwroot", "old.gif"), DateTime.UtcNow.AddDays(-30));
        ImageStep();
        File.ReadAllText(CatalogFile).Should().Contain("Old = new(\"/old.gif\", 33f, 19f);");

        File.Delete(Path.Combine(_dir, "wwwroot", "hero.png"));
        File.Delete(Path.Combine(_dir, "wwwroot", "old.gif"));
        var last = ImageStep("-getItem:Compile");
        File.Exists(CatalogFile).Should().BeFalse("the catalog of pictures the app no longer has is gone");
        Items(last, "Compile").Should().NotContain(Path.GetFullPath(CatalogFile));
    }

    /// <summary>A project another one references is asked what it compiled (<c>EqProjectSources</c>), and that question runs
    /// no other target of it: the catalogs its own build left are among its sources, since a component of it that names a
    /// member needs the class in the app's bundle.</summary>
    [Fact]
    public void AProjectAskedForItsSources_NamesItsCatalogs()
    {
        Put("hero.png", "png-31x17.png");
        ImageStep();

        var output = Step("EqProjectSources", "Acme.Probe", "-getItem:_EqProjectSourcesLine",
            $"-p:CustomAfterMicrosoftCommonTargets={Path.Combine(RepoRoot(), "src", "eQuantic.UI.Sdk", "Sdk", "EqProjectSources.targets")}");

        using var json = JsonDocument.Parse(output[Regex.Match(output, @"^\{", RegexOptions.Multiline).Index..]);
        json.RootElement.GetProperty("Items").GetProperty("_EqProjectSourcesLine").EnumerateArray()
            .Select(line => line.GetProperty("Value").GetString())
            .Should().Contain(Path.GetFullPath(CatalogFile), "a line with no kind before the path is the project's own source");
    }

    /// <summary>A picture the project took out of its content is not published, so a page has no name for it.</summary>
    [Fact]
    public void APictureTakenOutOfTheContent_HasNoMember()
    {
        Put("hero.png", "png-31x17.png");
        Put("drafts/next.gif", "gif-33x19.gif");
        ImageStepWith("<Content Remove=\"wwwroot/drafts/**\" />");

        File.ReadAllText(CatalogFile).Should().Contain("Hero = new(\"/hero.png\"").And.NotContain("next.gif");
    }

    [Fact]
    public void AWebRootWithNoPicture_StartsNoTool()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "wwwroot", "_equantic"));
        File.WriteAllText(Path.Combine(_dir, "wwwroot", "robots.txt"), "User-agent: *");

        var output = ImageStep("-v:n");

        output.Should().NotContain("eqicon.dll");
        File.Exists(CatalogFile).Should().BeFalse();

        Put("hero.png", "png-31x17.png");
        ImageStep("-v:n").Should().Contain("eqicon.dll", "the log names the tool when it runs");
    }

    [Fact]
    public void AWebRootServedUnderABasePath_AddressesItsPicturesThere()
    {
        Put("hero.png", "png-31x17.png");

        ImageStep("-p:StaticWebAssetBasePath=_content/Acme.Probe");

        File.ReadAllText(CatalogFile).Should().Contain("new(\"/_content/Acme.Probe/hero.png\", 31f, 17f);");
    }

    [Theory]
    [InlineData("my-app", "my_app")]
    [InlineData("shop.2-go", "shop._2_go")]
    public void TheCatalogsNamespace_IsTheRootNamespaceAsAnIdentifier(string name, string @namespace)
    {
        Put("hero.png", "png-31x17.png");

        ImageStepOf(name);

        File.ReadAllText(CatalogFile).Should().Contain($"global using {@namespace};").And.Contain($"namespace {@namespace};");
    }

    private void Put(string path, string fixture)
    {
        var file = Path.Combine(_dir, "wwwroot", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.Copy(Fixture(fixture), file, overwrite: true);
    }

    private static IEnumerable<string?> Items(string output, string name)
    {
        // The answer to -getItem is the one object whose brace stands alone at the start of a line.
        using var json = JsonDocument.Parse(output[Regex.Match(output, @"^\{", RegexOptions.Multiline).Index..]);
        return json.RootElement.GetProperty("Items").TryGetProperty(name, out var items)
            ? items.EnumerateArray().Select(item => item.GetProperty("FullPath").GetString()).ToList()
            : [];
    }

    private string ImageStep(params string[] more) => ImageStepOf("Acme.Probe", more);

    private string ImageStepOf(string name, params string[] more) => Step("EqImages", name, more);

    private string ImageStepWith(string items) => Step("EqImages", "Acme.Probe", [], items);

    private string Step(string target, string name, params string[] more) => Step(target, name, more, items: "");

    private string Step(string target, string name, string[] more, string items)
    {
        var sdkDir = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Sdk", "Sdk");
        var project = Path.Combine(_dir, $"{name}.csproj");
        File.WriteAllText(project, $"""
            <Project>
                <Import Project="{Path.Combine(sdkDir, "Sdk.props")}" />
                <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <Configuration>Debug</Configuration>
                </PropertyGroup>
                <ItemGroup>{items}</ItemGroup>
                <Import Project="{Path.Combine(sdkDir, "Sdk.targets")}" />
            </Project>
            """);
        var tools = AppContext.BaseDirectory;
        var (exit, output, error) = ChildProcess.Dotnet(
        [
            "msbuild", project, "-nologo", $"-t:{target}",
            $"-p:_EqIconToolDir={tools}", $"-p:_EqTasksAssembly={Path.Combine(tools, "eQuantic.UI.Sdk.Tasks.dll")}",
            .. more,
        ], Deadline, RepoRoot());
        exit.Should().Be(0, output + error);
        return output;
    }
}
