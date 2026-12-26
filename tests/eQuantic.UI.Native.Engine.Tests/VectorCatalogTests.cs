using eQuantic.UI.Build;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The generator that turns an app's <c>Assets/**/*.svg</c> into C#. It is the DOOR to everything
/// else here: without it a drawing is a library with no way to point at a file, and with it an app
/// writes <c>Vectors.Mark</c> — a compile error when it is wrong, where a path string would have
/// been a blank space at runtime.
/// </summary>
public class VectorCatalogTests
{
    private const string Mark = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 40">
          <rect width="120" height="40" fill="#4F46E5"/>
          <path d="M8 8h20v8H8z" fill="currentColor" fill-opacity="0.5"/>
        </svg>
        """;

    private static (string Source, int Count) Generate(params (string Name, string Svg)[] files)
    {
        var assets = Path.Combine(Path.GetTempPath(), "eq-vectors-" + Guid.NewGuid().ToString("n"));
        var output = Path.Combine(assets, "obj", "Vectors.g.cs");
        try
        {
            foreach (var (name, svg) in files)
            {
                var path = Path.Combine(assets, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, svg);
            }
            Directory.CreateDirectory(assets);
            var count = VectorCatalog.Write(assets, output, "Sample.App", TextWriter.Null);
            return (File.Exists(output) ? File.ReadAllText(output) : "", count);
        }
        finally
        {
            if (Directory.Exists(assets)) Directory.Delete(assets, recursive: true);
        }
    }

    [Fact]
    public void AFileBecomesATypedMemberCarryingItsShapes()
    {
        var (source, count) = Generate(("mark.svg", Mark));

        count.Should().Be(1);
        source.Should().Contain("public static readonly VectorDrawing Mark");
        source.Should().Contain("0f, 0f, 120f, 40f");
        source.Should().Contain("VectorPaint.Solid(Color.FromRgba(79, 70, 229, 255))");
        // The inherited paint keeps the fraction the file asked for — 255 × 0.5.
        source.Should().Contain("VectorPaintKind.Inherit, Color.FromRgba(0, 0, 0, 128)");
    }

    /// <summary>
    /// The catalog puts ITSELF in scope, and the directive goes FIRST. A `Using` item in the SDK
    /// would have done the same job and would have depended on this file existing before MSBuild
    /// evaluated the project — which on a COLD build it does not: the first build failed on
    /// `Vectors` not existing and the second passed, which reads as flaky and is not.
    /// </summary>
    [Fact]
    public void TheCatalogPutsItselfInScope()
    {
        var (source, _) = Generate(("mark.svg", Mark));

        var lines = source.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        var globalUsing = lines.FindIndex(line => line.StartsWith("global using"));
        var ordinaryUsing = lines.FindIndex(line => line.StartsWith("using "));
        globalUsing.Should().BeGreaterThan(-1);
        globalUsing.Should().BeLessThan(ordinaryUsing, "C# refuses a global using after an ordinary one");
        lines[globalUsing].Should().Be("global using Sample.App;");
    }

    /// <summary>Folders and dashes are how designers name files, and none of it is C#.</summary>
    [Theory]
    [InlineData("logo-dark.svg", "LogoDark")]
    [InlineData("brand/app_icon.svg", "BrandAppIcon")]
    [InlineData("2024/report.svg", "_2024Report")]
    public void AFilePathBecomesAMemberName(string file, string member)
    {
        var (source, _) = Generate((file, Mark));

        source.Should().Contain($"VectorDrawing {member} =");
    }

    /// <summary>
    /// A file this subset cannot carry is SKIPPED, not emitted empty: a member that draws nothing
    /// is a compile-time promise the screen does not keep. The others still generate.
    /// </summary>
    /// <summary>Both catalogs name by one rule (#682), so a folder that says the catalog's own name is not said twice, and a
    /// drawing named as the class itself has no member, which would not compile.</summary>
    [Fact]
    public void AFolderNamedAsTheCatalog_IsNotSaidTwice_AndNoMemberTakesTheClasssName()
    {
        var (source, count) = Generate(("vectors/mark.svg", Mark), ("vectors.svg", Mark));

        count.Should().Be(1);
        source.Should().Contain("public static readonly VectorDrawing Mark").And.NotContain("VectorsMark")
            .And.NotContain("VectorDrawing Vectors =");
    }

    [Fact]
    public void AFileTheSubsetCannotCarryIsLeftOut()
    {
        var (source, count) = Generate(
            ("mark.svg", Mark),
            ("gradient.svg", """
                <svg viewBox="0 0 10 10">
                  <defs><linearGradient id="g"/></defs>
                  <rect width="10" height="10" fill="url(#g)"/>
                </svg>
                """));

        count.Should().Be(1);
        source.Should().Contain("Mark").And.NotContain("Gradient");
    }

    /// <summary>No artwork, no file — an app without an Assets folder gets no empty class to
    /// wonder about, and no global using naming a namespace nothing declares.</summary>
    [Fact]
    public void NoArtworkWritesNothingAtAll()
    {
        var (source, count) = Generate();

        count.Should().Be(0);
        source.Should().BeEmpty();
    }

    /// <summary>
    /// The last SVG gone, or left with nothing the subset can carry, takes the catalog an earlier build
    /// wrote with it (#1946): left in place, it kept `Vectors.Mark` compiling on Photon, whose SDK prunes
    /// no stale generated file, for artwork the app no longer has.
    /// </summary>
    [Theory]
    [InlineData("removed")]
    [InlineData("left with no shape")]
    [InlineData("taken out with its folder")]
    public void TheLastDrawingGone_TakesTheCatalogAnEarlierBuildWrote(string how)
    {
        var assets = Directory.CreateTempSubdirectory("eq-vectors-").FullName;
        var output = Path.Combine(assets, "obj", "Vectors.g.cs");
        try
        {
            var mark = Path.Combine(assets, "mark.svg");
            File.WriteAllText(mark, Mark);
            VectorCatalog.Write(assets, output, "Sample.App", TextWriter.Null).Should().Be(1);
            File.Exists(output).Should().BeTrue();

            var folder = assets;
            if (how == "removed") File.Delete(mark);
            else if (how == "left with no shape") File.WriteAllText(mark, """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"/>""");
            else folder = Path.Combine(assets, "an assets folder taken out");

            VectorCatalog.Write(folder, output, "Sample.App", TextWriter.Null).Should().Be(0);
            File.Exists(output).Should().BeFalse("a catalog of drawings the app no longer has is not compiled into it");
        }
        finally
        {
            Directory.Delete(assets, recursive: true);
        }
    }

    /// <summary>A name the catalog cannot write inside the comment or the literal it goes in: the file gets no
    /// member, the build says so on one line, and the class holds the other drawings and nothing else.</summary>
    [SkippableTheory]
    [InlineData("mark\nmore.svg")]
    [InlineData("mark\rmore.svg")]
    [InlineData("mark\u0085more.svg")]
    [InlineData("mark\u2028more.svg")]
    [InlineData("mark\u2029more.svg")]
    [InlineData("mark\ttab.svg")]
    [InlineData("back\\slash.svg")]
    [InlineData("folder\u2028name/mark.svg")]
    public void AFileWhoseNameCannotBeWritten_IsLeftOutAndSaid(string name)
    {
        var assets = Directory.CreateTempSubdirectory("eq-vectors-").FullName;
        var output = Path.Combine(assets, "obj", "Vectors.g.cs");
        var log = new StringWriter();
        try
        {
            WrittenNames.OnDisk(assets, "good.svg", System.Text.Encoding.UTF8.GetBytes(Mark));
            WrittenNames.OnDisk(assets, name, System.Text.Encoding.UTF8.GetBytes(Mark));

            var count = VectorCatalog.Write(assets, output, "Sample.App", log);

            WrittenNames.MembersOf(File.ReadAllText(output), "Vectors").Should().Equal("Good");
            count.Should().Be(1);
            WrittenNames.OneLine(log);
        }
        finally
        {
            Directory.Delete(assets, recursive: true);
        }
    }

    /// <summary>What a name holds is text of the comment it is written in, not markup of it.</summary>
    [SkippableFact]
    public void ANameThatReadsAsMarkup_IsWrittenAsText()
    {
        Skip.If(OperatingSystem.IsWindows(), "a Windows file name holds no angle bracket");
        var (source, _) = Generate(("a<b>&c.svg", Mark));

        source.Should().Contain("<c>a&lt;b&gt;&amp;c.svg</c>");
    }

    /// <summary>A name the class keeps, its own and each of object's: a member of it would hide one, or not compile.</summary>
    [Fact]
    public void ADrawingNamedLikeAMemberEveryClassHas_GetsNoMember()
    {
        var assets = Directory.CreateTempSubdirectory("eq-vectors-").FullName;
        var output = Path.Combine(assets, "obj", "Vectors.g.cs");
        var log = new StringWriter();
        try
        {
            foreach (var name in new[] { "good.svg", "equals.svg", "to-string.svg", "get-type.svg", "vectors.svg" })
                File.WriteAllText(Path.Combine(assets, name), Mark);

            var count = VectorCatalog.Write(assets, output, "Sample.App", log);

            WrittenNames.MembersOf(File.ReadAllText(output), "Vectors").Should().Equal("Good");
            count.Should().Be(1);
            log.ToString().Should().Contain("equals.svg would be 'Equals', a name the class keeps")
                .And.Contain("to-string.svg would be 'ToString', a name the class keeps")
                .And.Contain("get-type.svg would be 'GetType', a name the class keeps")
                .And.Contain("vectors.svg would be 'Vectors', a name the class keeps");
        }
        finally
        {
            Directory.Delete(assets, recursive: true);
        }
    }
}
