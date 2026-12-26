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
        File.WriteAllText(Path.Combine(_root, "Images", "notes.txt"), "not a picture");

        var (count, catalog) = Write();

        count.Should().Be(4);
        _warnings.ToString().Should().BeEmpty();
        catalog.Should().Contain("global using Acme.Probe;").And.Contain("namespace Acme.Probe;")
            .And.Contain("public static class Images")
            .And.Contain("public static readonly ImageSource CaregiverAtHome = new(\"/Images/caregiver-at-home.png\", 31f, 17f);")
            .And.Contain("public static readonly ImageSource Upright = new(\"/Images/upright.JPG\", 20f, 40f);")
            .And.Contain("public static readonly ImageSource BrandMark = new(\"/brand/mark.svg\", 348.82f, 432f);")
            .And.Contain("public static readonly ImageSource Desk2024Photo1 = new(\"/desk/2024 photo%231.gif\", 33f, 19f);")
            .And.NotContain("icon-192");
        Errors(catalog).Should().BeEmpty("what the build writes is what it compiles");
    }

    [Fact]
    public void PicturesServedUnderABasePath_AreAddressedUnderIt()
    {
        Put("logo.png", "png-31x17.png");

        var (_, catalog) = Write("_content/Acme.Probe");

        catalog.Should().Contain("new(\"/_content/Acme.Probe/logo.png\", 31f, 17f);");
    }

    [Fact]
    public void APictureThatStatesNoSize_GetsNoMember_AndIsSaidWithEq4016()
    {
        Put("images/hero.png", "png-31x17.png");
        File.WriteAllText(Path.Combine(_root, "images", "broken.png"), "text under a picture's name");

        var (count, catalog) = Write();

        count.Should().Be(1);
        catalog.Should().NotContain("Broken");
        _warnings.ToString().Trim().Should().Be($"{Path.Combine(_root, "images", "broken.png")}: warning EQ4016: "
            + "no member of Images for 'images/broken.png', since it is not a PNG.", "MSBuild reads a warning in this form");
    }

    /// <summary>Two files that take one name, and one that takes a name the class keeps: each gets no member, and the
    /// warning names what holds the name.</summary>
    [Fact]
    public void AMemberIsWrittenOnce_AndNeverAsANameTheClassKeeps()
    {
        Put("images/logo.png", "png-31x17.png");
        Put("logo.gif", "gif-33x19.gif");
        Put("images.png", "png-31x17.png");
        Put("equals.png", "png-31x17.png");
        Put("to-string.gif", "gif-33x19.gif");
        Put("get_type.png", "png-31x17.png");
        Put("prototype.png", "png-31x17.png");
        Put("constructor.png", "png-31x17.png");

        var (count, catalog) = Write();

        count.Should().Be(1);
        catalog.Should().Contain("Logo = new(\"/images/logo.png\"").And.NotContain("logo.gif");
        WrittenNames.MembersOf(catalog, "Images").Should().Equal("Logo");
        Errors(catalog).Should().BeEmpty("a member that hides one of object's is a warning of the app's build");
        var said = _warnings.ToString().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        said.Should().BeEquivalentTo(
        [
            $"{Path.Combine(_root, "logo.gif")}: warning EQ4016: no member of Images for 'logo.gif', since 'Logo' is already images/logo.png.",
            $"{Path.Combine(_root, "images.png")}: warning EQ4016: no member of Images for 'images.png', since 'Images' is a name the class keeps.",
            $"{Path.Combine(_root, "equals.png")}: warning EQ4016: no member of Images for 'equals.png', since 'Equals' is a name the class keeps.",
            $"{Path.Combine(_root, "to-string.gif")}: warning EQ4016: no member of Images for 'to-string.gif', since 'ToString' is a name the class keeps.",
            $"{Path.Combine(_root, "get_type.png")}: warning EQ4016: no member of Images for 'get_type.png', since 'GetType' is a name the class keeps.",
            $"{Path.Combine(_root, "prototype.png")}: warning EQ4016: no member of Images for 'prototype.png', since 'Prototype' is a name the class keeps.",
            $"{Path.Combine(_root, "constructor.png")}: warning EQ4016: no member of Images for 'constructor.png', since 'Constructor' is a name the class keeps.",
        ]);
    }

    [SkippableTheory]
    [InlineData("photo\nmore.png")]
    [InlineData("photo\u0085more.png")]
    [InlineData("photo\u2028more.png")]
    [InlineData("photo\u2029more.png")]
    [InlineData("back\\slash.png")]
    public void APictureWhoseNameCannotBeWritten_GetsNoMember_AndIsSaidWithEq4014(string name)
    {
        Put("good.png", "png-31x17.png");
        WrittenNames.OnDisk(_root, name, File.ReadAllBytes(Path.Combine(Fixtures(), "png-31x17.png")));

        var (count, catalog) = Write();

        WrittenNames.MembersOf(catalog, "Images").Should().Equal("Good");
        count.Should().Be(1);
        WrittenNames.OneLine(_warnings);
        _warnings.ToString().Should().Contain("warning EQ4016: no member of Images for '")
            .And.Contain("since the catalog cannot write its name.");
    }

    /// <summary>A side the source's constructor would refuse, or one past the largest a format states, is no size: what
    /// is written would be 0, or no float a box can be laid out with.</summary>
    [Theory]
    [InlineData(0.0001f, true)]
    [InlineData(0.00009f, false)]
    [InlineData(4294967296f, true)]
    [InlineData(8589934592f, false)]
    public void ASideOutsideWhatACatalogCanWrite_IsNoSize(float side, bool read)
    {
        (ImageRead.Of(side, 10).Refusal is null).Should().Be(read);
        (ImageRead.Of(10, side).Refusal is null).Should().Be(read);
    }

    [Fact]
    public void APictureWithASideTooSmallToWrite_GetsNoMember()
    {
        Put("hero.png", "png-31x17.png");
        File.WriteAllText(Path.Combine(_root, "speck.svg"), """<svg xmlns="http://www.w3.org/2000/svg" width="0.00001" height="10"/>""");

        var (count, catalog) = Write();

        count.Should().Be(1);
        WrittenNames.MembersOf(catalog, "Images").Should().Equal("Hero");
        _warnings.ToString().Should().Contain("no member of Images for 'speck.svg'");
    }

    /// <summary>A link is followed by nothing: what it points at may be outside the web root, and a folder of links can
    /// point back at itself.</summary>
    [SkippableFact]
    public void ALinkUnderTheWebRoot_IsNotRead()
    {
        Skip.If(OperatingSystem.IsWindows(), "making a link takes a privilege there");
        var outside = Directory.CreateTempSubdirectory("eq-images-outside-").FullName;
        try
        {
            Put("hero.png", "png-31x17.png");
            File.Copy(Path.Combine(Fixtures(), "png-31x17.png"), Path.Combine(outside, "elsewhere.png"));
            File.CreateSymbolicLink(Path.Combine(_root, "linked.png"), Path.Combine(outside, "elsewhere.png"));
            Directory.CreateSymbolicLink(Path.Combine(_root, "folder"), outside);

            var (count, catalog) = Write();

            count.Should().Be(1);
            WrittenNames.MembersOf(catalog, "Images").Should().Equal("Hero");
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [SkippableFact]
    public void APictureThatCannotBeOpened_GetsNoMember_AndTheBuildGoesOn()
    {
        Skip.If(OperatingSystem.IsWindows(), "a file mode is not how Windows says this");
        Put("hero.png", "png-31x17.png");
        Put("locked.png", "png-31x17.png");
        var locked = Path.Combine(_root, "locked.png");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(locked, UnixFileMode.None);
        try
        {
            var (count, catalog) = Write();

            count.Should().Be(1);
            WrittenNames.MembersOf(catalog, "Images").Should().Equal("Hero");
            _warnings.ToString().Trim().Should().Be($"{locked}: warning EQ4016: no member of Images for 'locked.png', "
                + "since it cannot be read.");
        }
        finally
        {
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    /// <summary>What the file holds is not quoted back: the warning gives where the reading stopped.</summary>
    [Fact]
    public void AnSvgThatIsNotXml_IsSaidByItsLineAndPosition()
    {
        var read = new SvgHeader().Read("<svg xmlns=\"http://www.w3.org/2000/svg\">\n<g></secret></svg>"u8.ToArray());
        var broken = new SvgHeader().Read("<svg xmlns=\"http://www.w3.org/2000/svg\"\n width=\"1\" secret></svg>"u8.ToArray());

        broken.Refusal.Should().Be("it is not XML (line 2, position 18)");
        (read.Refusal ?? "").Should().NotContain("secret");
    }

    /// <summary>A drawing exported with entities of its own is XML, and the build reads no DTD: the warning says which.</summary>
    [Fact]
    public void AnSvgWithEntitiesOfItsOwn_IsSaidAsOne()
    {
        var read = new SvgHeader().Read(
            "<!DOCTYPE svg [ <!ENTITY ns_svg \"http://www.w3.org/2000/svg\"> ]>\n<svg xmlns=\"&ns_svg;\" width=\"8\" height=\"8\"/>"u8.ToArray());

        read.Refusal.Should().Be("it states entities of its own, which the build does not read");
    }

    /// <summary>The web SDK decides what eqicon starts for, and eqicon what it reads: one list, written twice.</summary>
    [Fact]
    public void TheSdksPictureExtensions_AreTheOnesEqiconReads()
    {
        var targets = File.ReadAllText(Path.Combine(Fixtures(), "..", "..", "..", "..", "src", "eQuantic.UI.Sdk", "Sdk", "Sdk.targets"));
        var pattern = System.Text.RegularExpressions.Regex.Match(targets, @"\(\?i\)\^\\\.\(([^)]*)\)\$").Groups[1].Value;
        var sdk = pattern.Split('|').SelectMany(alternative => alternative.IndexOf('?') is var at and > 0
            ? [alternative.Remove(at, 1), alternative.Remove(at - 1, 2)]
            : new[] { alternative });

        sdk.Select(extension => "." + extension).Should().BeEquivalentTo(PictureHeader.Extensions);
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
            .Select(TestReferences.Of)
            .Append(TestReferences.Of(typeof(Primitives.ImageSource)));
        var compilation = CSharpCompilation.Create("Probe",
            [
                CSharpSyntaxTree.ParseText(catalog),
                CSharpSyntaxTree.ParseText("global using Acme.Probe;\nnamespace Acme.Probe;\npublic static class Vectors { }"),
            ],
            references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        return compilation.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).Select(d => d.ToString());
    }
}
