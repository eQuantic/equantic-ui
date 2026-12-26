using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.UI.Build;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The build reads each picture's size from its header (#682) and writes the <c>Images</c> catalog. The fixtures under
/// <c>Fixtures/Pictures</c> are one small file a case, and <c>sizes.json</c> says what each states: the browsers are asked
/// the same of the same files by <c>tests/e2e/tests/image-headers.spec.ts</c>, so the list and a browser cannot disagree.
/// </summary>
public sealed class ImageCatalogTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("eq-images-").FullName;
    private readonly StringWriter _warnings = new();

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { /* a temp dir */ }
    }

    private static string Fixtures([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "Fixtures", "Pictures");

    private static Dictionary<string, (float Width, float Height)> Stated()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Fixtures(), "sizes.json")));
        return json.RootElement.EnumerateObject().ToDictionary(entry => entry.Name,
            entry => (entry.Value.GetProperty("width").GetSingle(), entry.Value.GetProperty("height").GetSingle()));
    }

    private static string[] Files => [.. Directory.GetFiles(Fixtures())
        .Select(file => Path.GetFileName(file)).Where(name => name != "sizes.json").Order(StringComparer.Ordinal)];

    public static TheoryData<string> Pictures => new(Files);

    [Theory]
    [MemberData(nameof(Pictures))]
    public void EachPicture_StatesTheSizeABrowserShowsItAt(string file)
    {
        var (width, height) = Stated().Should().ContainKey(file, "every fixture is asked of the browsers too").WhoseValue;

        var read = PictureHeader.For(Path.GetExtension(file))!.Read(Path.Combine(Fixtures(), file));

        read.Refusal.Should().BeNull();
        read.Width.Should().BeApproximately(width, 0.001f);
        read.Height.Should().BeApproximately(height, 0.001f);
    }

    [Fact]
    public void TheList_HoldsEveryFormatAndNamesNoFileThatIsGone()
    {
        Stated().Keys.Should().BeEquivalentTo(Files);
        Stated().Keys.Select(name => Path.GetExtension(name)).Distinct().Should().BeEquivalentTo(".png", ".jpg", ".gif", ".webp", ".avif", ".svg");
    }

    /// <summary>A file cut anywhere is refused or read, never an exception that stops a build.</summary>
    [Theory]
    [MemberData(nameof(Pictures))]
    public void APictureCutShort_StopsNothing(string file)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Fixtures(), file));
        var header = PictureHeader.For(Path.GetExtension(file))!;

        for (var length = 0; length < bytes.Length; length++)
        {
            var cut = () => header.Read(bytes[..length]);
            cut.Should().NotThrow($"{file} cut to {length} bytes");
        }
    }

    [Theory]
    [InlineData("width=\"240\" viewBox=\"0 0 120 40\"", 240, 80)]
    [InlineData("height=\"80\" viewBox=\"0 0 120 40\"", 240, 80)]
    [InlineData("width=\"100%\" height=\"100%\" viewBox=\"0 0 120 40\"", 120, 40)]
    [InlineData("width=\"72pt\" height=\"36pt\"", 96, 48)]
    [InlineData("width=\"1in\" height=\"2.54cm\"", 96, 96)]
    public void AnSvgsSize_IsReadFromItsRoot(string attributes, float width, float height)
    {
        var read = new SvgHeader().Read(System.Text.Encoding.UTF8.GetBytes($"<svg xmlns=\"http://www.w3.org/2000/svg\" {attributes}/>"));

        read.Refusal.Should().BeNull();
        read.Width.Should().BeApproximately(width, 0.001f);
        read.Height.Should().BeApproximately(height, 0.001f);
    }

    [Fact]
    public void EveryPictureUnderTheWebRoot_IsAMemberWithItsAddressAndSize()
    {
        Put("Images/caregiver-at-home.png", "png-31x17.png");
        Put("Images/upright.JPG", "turned-20x40.jpg");
        Put("brand/mark.svg", "viewbox-348.82x432.svg");
        Put("desk/2024 photo#1.gif", "gif-33x19.gif");
        Put("_equantic/icons/icon-192.png", "png-31x17.png");
        File.WriteAllText(Path.Combine(_root, "images", "notes.txt"), "not a picture");

        var (count, catalog) = Write();

        count.Should().Be(4);
        _warnings.ToString().Should().BeEmpty();
        catalog.Should().Contain("global using Acme.Probe;").And.Contain("namespace Acme.Probe;")
            .And.Contain("public static class Images")
            .And.Contain("public static readonly ImageSource CaregiverAtHome = new(\"/Images/caregiver-at-home.png\", 31, 17);")
            .And.Contain("public static readonly ImageSource Upright = new(\"/Images/upright.JPG\", 20, 40);")
            .And.Contain("public static readonly ImageSource BrandMark = new(\"/brand/mark.svg\", 348.82f, 432);")
            .And.Contain("public static readonly ImageSource Desk2024Photo1 = new(\"/desk/2024 photo%231.gif\", 33, 19);")
            .And.NotContain("icon-192");
        Errors(catalog).Should().BeEmpty("what the build writes is what it compiles");
    }

    [Fact]
    public void PicturesServedUnderABasePath_AreAddressedUnderIt()
    {
        Put("logo.png", "png-31x17.png");

        var (_, catalog) = Write("_content/Acme.Probe");

        catalog.Should().Contain("new(\"/_content/Acme.Probe/logo.png\", 31, 17);");
    }

    [Fact]
    public void APictureThatStatesNoSize_GetsNoMember_AndIsSaidWithEq4014()
    {
        Put("images/hero.png", "png-31x17.png");
        File.WriteAllText(Path.Combine(_root, "images", "broken.png"), "text under a picture's name");

        var (count, catalog) = Write();

        count.Should().Be(1);
        catalog.Should().NotContain("Broken");
        _warnings.ToString().Trim().Should().Be($"{Path.Combine(_root, "images", "broken.png")}: warning EQ4014: "
            + "no member of Images for 'images/broken.png', since it is not a PNG.", "MSBuild reads a warning in this form");
    }

    /// <summary>Two files that take one name, and one that takes the class's own: the second and that one get no member,
    /// and the build says which.</summary>
    [Fact]
    public void AMemberIsWrittenOnce_AndNeverAsTheClassItself()
    {
        Put("images/logo.png", "png-31x17.png");
        Put("logo.gif", "gif-33x19.gif");
        Put("images.png", "png-31x17.png");

        var (count, catalog) = Write();

        count.Should().Be(1);
        catalog.Should().Contain("Logo = new(\"/images/logo.png\"").And.NotContain("logo.gif").And.NotContain("Images = new");
        _warnings.ToString().Should().Contain("'Logo' is images/logo.png, so logo.gif has no member of its own.")
            .And.Contain("'Images' is the class itself, so images.png has no member of its own.");
        Errors(catalog).Should().BeEmpty();
    }

    [Fact]
    public void TheLastPictureGone_TakesTheCatalogWithIt()
    {
        Put("logo.png", "png-31x17.png");
        var (_, _) = Write();
        File.Delete(Path.Combine(_root, "logo.png"));

        var count = ImageCatalog.Write(_root, Catalog, "Acme.Probe", "", _warnings);

        count.Should().Be(0);
        File.Exists(Catalog).Should().BeFalse();
    }

    /// <summary>Both catalogs name by one rule, so a drawing under <c>Assets/vectors</c> is not
    /// <c>Vectors.VectorsMark</c>.</summary>
    [Theory]
    [InlineData("vectors/mark.svg", "Vectors", "Mark")]
    [InlineData("Vectors/brand/logo-dark.svg", "Vectors", "BrandLogoDark")]
    [InlineData("images/mark.svg", "Vectors", "ImagesMark")]
    [InlineData("images/caregiver-at-home.webp", "Images", "CaregiverAtHome")]
    [InlineData("vectors.svg", "Vectors", "Vectors")]
    [InlineData("2024/report.png", "Images", "_2024Report")]
    [InlineData("---.png", "Images", "Image")]
    public void AMember_IsNamedFromItsPath(string path, string catalog, string member) =>
        CatalogMemberName.From(path, catalog, "Image").Should().Be(member);

    private string Catalog => Path.Combine(_root, "obj", "Images.g.cs");

    private (int Count, string Text) Write(string basePath = "")
    {
        var count = ImageCatalog.Write(_root, Catalog, "Acme.Probe", basePath, _warnings);
        return (count, File.ReadAllText(Catalog));
    }

    private void Put(string path, string fixture)
    {
        var file = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.Copy(Path.Combine(Fixtures(), fixture), file);
    }

    /// <summary>What the compiler says of the catalog beside another of the SDK's catalogs that puts the same namespace in
    /// scope, warnings included.</summary>
    private static IEnumerable<string> Errors(string catalog)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(Primitives.ImageSource).Assembly.Location));
        var compilation = CSharpCompilation.Create("Probe",
            [
                CSharpSyntaxTree.ParseText(catalog),
                CSharpSyntaxTree.ParseText("global using Acme.Probe;\nnamespace Acme.Probe;\npublic static class Vectors { }"),
            ],
            references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        return compilation.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).Select(d => d.ToString());
    }
}
