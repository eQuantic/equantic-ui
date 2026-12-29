using System.Runtime.CompilerServices;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The SDKs' vector step, run as it ships (#1946): a consumer of EACH SDK with an SVG under its
/// <c>Assets</c> folder gets the <c>Vectors</c> catalog, written by the eqicon of this build, so a screen
/// that names <c>Vectors.Mark</c> compiles on the web and on Photon alike. Only the web SDK wrote it, and a
/// Photon app carried its artwork as SVG text in C# and parsed it itself.
/// </summary>
public sealed class VectorCatalogSdkTests : IDisposable
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(3);
    private readonly string _dir = Directory.CreateTempSubdirectory("eq-vector-sdk-").FullName;

    /// <summary>A brand mark: one solid rectangle and one shape that takes the colour of whatever holds it.</summary>
    private const string Mark = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 40">
          <rect width="120" height="40" fill="#4F46E5"/>
          <circle cx="20" cy="20" r="8" fill="currentColor"/>
        </svg>
        """;

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* a temp dir */ }
    }

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void TheSvgsUnderAssets_AreTheAppsVectorCatalog(string sdk)
    {
        Svg("Brand/mark.svg", Mark);

        var project = Consumer(sdk, "net10.0");
        var tools = AppContext.BaseDirectory;
        var (exit, output, error) = ChildProcess.Dotnet(
        [
            "msbuild", project, "-nologo", "-t:EqVectors", "-getItem:Compile",
            $"-p:_EqIconToolDir={tools}", $"-p:_EqTasksAssembly={Path.Combine(tools, "eQuantic.UI.Sdk.Tasks.dll")}",
        ], Deadline, RepoRoot());

        exit.Should().Be(0, output + error);
        var catalog = Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Vectors", "Vectors.g.cs");
        File.Exists(catalog).Should().BeTrue($"{sdk} writes the catalog from the app's Assets folder:\n{output}{error}");
        File.ReadAllText(catalog).Should().Contain("global using Acme.Probe;", "the catalog puts itself in scope")
            .And.Contain("public static class Vectors")
            .And.Contain("public static readonly VectorDrawing BrandMark = new VectorDrawing(")
            .And.Contain("0f, 0f, 120f, 40f")
            .And.Contain("VectorPaint.Solid(Color.FromRgba(79, 70, 229, 255))");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        json.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray()
            .Select(item => item.GetProperty("FullPath").GetString())
            .Should().Contain(Path.GetFullPath(catalog), "the catalog is compiled into the app, so `Vectors.BrandMark` resolves");
    }

    /// <summary>A project's name may hold what no namespace does: the catalog takes it as an identifier, as the resx
    /// step does.</summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk", "my-app", "my_app")]
    [InlineData("eQuantic.UI.Sdk.Native", "my-app", "my_app")]
    [InlineData("eQuantic.UI.Sdk", "shop.2-go", "shop._2_go")]
    public void TheCatalogsNamespace_IsTheRootNamespaceAsAnIdentifier(string sdk, string name, string @namespace)
    {
        Svg("Brand/mark.svg", Mark);

        VectorStepOf(sdk, name, []);

        File.ReadAllText(Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Vectors", "Vectors.g.cs"))
            .Should().Contain($"global using {@namespace};").And.Contain($"namespace {@namespace};");
    }

    /// <summary>
    /// The app's last SVG deleted between two builds: the catalog goes with it, and is compiled no more, so
    /// a screen that still names <c>Vectors.BrandMark</c> fails to compile, on Photon too, where no prune of
    /// stale generated files would have taken it out.
    /// </summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void TheLastSvgDeleted_TakesTheCatalogOutOfTheCompile(string sdk)
    {
        Svg("Brand/mark.svg", Mark);
        File.WriteAllText(Path.Combine(_dir, "Assets", "Brand", "notes.txt"), "the folder stays");
        var catalog = Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Vectors", "Vectors.g.cs");
        VectorStep(sdk);
        File.Exists(catalog).Should().BeTrue("the first build writes the catalog");

        File.Delete(Path.Combine(_dir, "Assets", "Brand", "mark.svg"));
        var output = VectorStep(sdk);

        File.Exists(catalog).Should().BeFalse("the catalog of an artwork the app no longer has is gone");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        json.RootElement.GetProperty("Items").TryGetProperty("Compile", out var compile).Should().BeTrue();
        compile.EnumerateArray().Select(item => item.GetProperty("FullPath").GetString())
            .Should().NotContain(Path.GetFullPath(catalog), "nothing compiles Vectors.BrandMark any more");
    }

    /// <summary>
    /// A build that changes no SVG skips the catalog's target, whose inputs are all older than the catalog,
    /// and still compiles the catalog: MSBuild runs a skipped target's item groups (output inference), which
    /// is why the <c>Compile</c> is added inside the target. A target that ran would have touched the file, so
    /// a time that did not move is the skip. Both secondary review rounds of #1946 read the item as dropped
    /// on a skip, which would have been <c>CS0103</c> on every build after the first.
    /// </summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void ABuildThatChangesNoSvg_SkipsTheCatalogsTarget_AndStillCompilesIt(string sdk)
    {
        Svg("Brand/mark.svg", Mark);
        var catalog = Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Vectors", "Vectors.g.cs");
        VectorStep(sdk);
        var written = File.GetLastWriteTimeUtc(catalog);

        var output = VectorStep(sdk);

        File.GetLastWriteTimeUtc(catalog).Should().Be(written, "nothing the catalog is made from changed, so its target is skipped");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        json.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray()
            .Select(item => item.GetProperty("FullPath").GetString())
            .Should().Contain(Path.GetFullPath(catalog), "the skipped target's Compile still holds the catalog");
    }

    /// <summary>A drawing replaced by one older than the catalog, as a copy that keeps the file's time is, is read again:
    /// the record the catalog is made from holds each file's time.</summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void ADrawingReplacedByAnOlderOne_WritesTheCatalogAgain(string sdk)
    {
        Svg("Brand/mark.svg", Mark);
        var catalog = Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Vectors", "Vectors.g.cs");
        VectorStep(sdk);
        var before = File.ReadAllText(catalog);

        Svg("Brand/mark.svg", Mark.Replace("r=\"8\"", "r=\"9\""));
        File.SetLastWriteTimeUtc(Path.Combine(_dir, "Assets", "Brand", "mark.svg"), DateTime.UtcNow.AddDays(-30));
        VectorStep(sdk);

        File.ReadAllText(catalog).Should().NotBe(before, "the drawing is another one");
    }

    /// <summary>
    /// The catalog is written again when the app takes another version of the SDK (#2762). A package's eqicon.dll has the
    /// time it was packed at, so a catalog the app built after that day, with the SDK it had, was newer than every input,
    /// and stayed as the older SDK wrote it.
    /// </summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void AnotherVersionOfTheSdk_WritesTheCatalogAgain(string sdk)
    {
        Svg("Brand/mark.svg", Mark);
        var catalog = Path.Combine(_dir, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Vectors", "Vectors.g.cs");
        VectorStep(sdk, "-p:_EqSdkVersion=1.0.0");
        File.WriteAllText(catalog, "// what the older SDK wrote");
        VectorStep(sdk, "-p:_EqSdkVersion=1.0.0");
        File.ReadAllText(catalog).Should().StartWith("// what", "nothing the catalog is made from changed, so this test is about the version alone");

        VectorStep(sdk, "-p:_EqSdkVersion=1.0.1");

        File.ReadAllText(catalog).Should().Contain("VectorDrawing BrandMark", "the SDK the app has now writes its own catalog");
    }

    /// <summary>What the build says it wrote is what `dotnet clean` removes, and a catalog left behind is compiled by the
    /// next build of an app that has it.</summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void TheCatalog_IsOneOfTheFilesTheBuildWrote(string sdk)
    {
        Svg("Brand/mark.svg", Mark);

        foreach (var build in new[] { "that writes it", "that skips it" })
        {
            var output = VectorStep(sdk, "-getItem:FileWrites");

            using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
            json.RootElement.GetProperty("Items").GetProperty("FileWrites").EnumerateArray()
                .Select(item => item.GetProperty("Filename").GetString())
                .Should().Contain("Vectors.g", $"a clean after a build {build} removes the catalog");
        }
    }

    /// <summary>The SDK's vector target on the consumer in the test's folder, with this build's eqicon and tasks.</summary>
    private string VectorStep(string sdk, params string[] more) => VectorStepOf(sdk, "Acme.Probe", more);

    private string VectorStepOf(string sdk, string name, string[] more)
    {
        var project = Consumer(sdk, "net10.0", name);
        var tools = AppContext.BaseDirectory;
        var (exit, output, error) = ChildProcess.Dotnet(
        [
            "msbuild", project, "-nologo", "-t:EqVectors", "-getItem:Compile",
            $"-p:_EqIconToolDir={tools}", $"-p:_EqTasksAssembly={Path.Combine(tools, "eQuantic.UI.Sdk.Tasks.dll")}",
            .. more,
        ], Deadline, RepoRoot());
        exit.Should().Be(0, output + error);
        return output;
    }

    /// <summary>
    /// Android packs every file under <c>Assets/</c> into the package's assets by default, and the SVGs
    /// leave that set, since the catalog carries the drawing and nothing at runtime reads the file. A text
    /// file beside them stays, which is what shows the defaults ran at all.
    /// </summary>
    [SkippableFact]
    public void OnAndroid_AnSvgIsNotPackedBesideItsDrawing()
    {
        Svg("Brand/mark.svg", Mark);
        File.WriteAllText(Path.Combine(_dir, "Assets", "Brand", "notes.txt"), "beside the artwork");
        var project = Consumer("eQuantic.UI.Sdk.Native", "net10.0-android");

        var (exit, output, error) = ChildProcess.Dotnet(
            ["msbuild", project, "-nologo", "-getProperty:UsingAndroidNETSdk", "-getItem:AndroidAsset"], Deadline, RepoRoot());

        exit.Should().Be(0, output + error);
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        // Skipped by the workload's own word, never by an empty list: a removal that took every asset under
        // Assets left none, and was told as a workload that is not installed.
        Skip.IfNot(json.RootElement.GetProperty("Properties").GetProperty("UsingAndroidNETSdk").GetString() == "true",
            "the Android workload is not installed here, so no default asset is packed to ask about");
        var assets = json.RootElement.GetProperty("Items").TryGetProperty("AndroidAsset", out var found)
            ? found.EnumerateArray().Select(item => item.GetProperty("Identity").GetString()!).ToList()
            : [];
        assets.Should().Contain(asset => asset.EndsWith("notes.txt"), "the defaults ran")
            .And.NotContain(asset => asset.EndsWith(".svg"), "the catalog carries the drawing");
    }

    private void Svg(string path, string text)
    {
        var file = Path.Combine(_dir, "Assets", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>A consumer of <paramref name="sdk"/> in the test's folder, for <paramref name="targetFramework"/>.</summary>
    private string Consumer(string sdk, string targetFramework, string name = "Acme.Probe")
    {
        var sdkDir = Path.Combine(RepoRoot(), "src", sdk, "Sdk");
        var project = Path.Combine(_dir, $"{name}.csproj");
        File.WriteAllText(project, $"""
            <Project>
                <Import Project="{Path.Combine(sdkDir, "Sdk.props")}" />
                <PropertyGroup>
                    <TargetFramework>{targetFramework}</TargetFramework>
                    <OutputType>Exe</OutputType>
                    <Configuration>Debug</Configuration>
                    <ApplicationId>tech.equantic.probe</ApplicationId>
                    <ApplicationTitle>Probe</ApplicationTitle>
                </PropertyGroup>
                <Import Project="{Path.Combine(sdkDir, "Sdk.targets")}" />
            </Project>
            """);
        return project;
    }
}
