using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every entry point the ONE shader source declares is in every output generated from it (#1937). The
/// Metal backend loads the committed <c>Sdf.metallib</c> first and the Vulkan one a single-entry SPIR-V
/// module per stage, so an entry added to <c>Sdf.slang</c> and missing from either output is a device that
/// cannot create its pipeline, on a Mac or on Windows, while every Reference test stays green. The entries
/// are read from the source, never listed here: a list would be a second place the shader lives.
/// </summary>
public class GeneratedShaderEntryTests
{
    private static string Shaders([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..",
            "src", "eQuantic.UI.Native.Engine", "Shaders"));

    /// <summary>Every <c>[shader("…")]</c> function of <c>Sdf.slang</c>, by name.</summary>
    private static IReadOnlyList<string> Entries()
    {
        var source = File.ReadAllText(Path.Combine(Shaders(), "Sdf.slang"));
        return Regex.Matches(source, @"\[shader\(""\w+""\)\]\s*\w+\s+(?<name>\w+)\s*\(")
            .Select(match => match.Groups["name"].Value)
            .ToList();
    }

    [Fact]
    public void TheSource_DeclaresTheTileLayersEntry()
    {
        Entries().Should().Contain("tiled_rgba_fragment").And.Contain("sdf_fragment");
    }

    [Fact]
    public void TheSource_DeclaresTheOpacityMasksEntry()
    {
        Entries().Should().Contain("opacity_mask_composite");
    }

    [Fact]
    public void EveryEntryOfTheSource_IsInTheMetalSourceAndTheCommittedMetallib()
    {
        var generated = Path.Combine(Shaders(), "Generated");
        var metal = File.ReadAllText(Path.Combine(generated, "Sdf.metal"));
        var metallib = Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(generated, "Sdf.metallib")));

        foreach (var entry in Entries())
        {
            metal.Should().Contain(entry, $"Sdf.metal is generated from the source, entry {entry} included");
            metallib.Should().Contain(entry,
                $"the Metal backend loads Sdf.metallib first, so {entry} must be compiled into it "
                + "(./scripts/generate-shaders.sh with the Xcode Metal Toolchain)");
        }
    }

    /// <summary>
    /// The committed metallib is the one the script compiled from the committed <c>Sdf.metal</c> (#2226, #2528). The
    /// script records the SHA-256 of both, only when it compiles: a run on a machine without the Metal toolchain writes a
    /// new <c>Sdf.metal</c> and leaves the metallib, which a Mac loads first, drawing the old program, and a library copied
    /// in by hand is one nothing says the source of. Neither is an entry missing for the other tests here to see. The files
    /// are read as their bytes, which <c>.gitattributes</c> marks binary, so no checkout rewrites them.
    /// </summary>
    [Fact]
    public void TheCommittedMetallib_IsTheOneCompiledFromTheCommittedMetalSource()
    {
        var generated = Path.Combine(Shaders(), "Generated");
        var committed = new[] { "Sdf.metal", "Sdf.metallib" }.Select(file =>
            $"{Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(generated, file))))}  {file}");

        File.ReadAllLines(Path.Combine(generated, "Sdf.metallib.source")).Should().Equal(committed,
            "a Mac loads Sdf.metallib first, so it must be the one compiled from Sdf.metal: run "
            + "./scripts/generate-shaders.sh on a Mac with the Xcode Metal Toolchain "
            + "(xcodebuild -downloadComponent MetalToolchain) and commit what it writes");
    }

    /// <summary>
    /// The committed metallib runs on every macOS an app of the SDK does (#2226): each of its functions names the version
    /// it was compiled for, and that is the one <c>MacAppBundle</c> writes as an app's oldest. Compiled with no version,
    /// it named the macOS of the machine that ran the script, which was 27.2 for the one before this test.
    /// </summary>
    [Fact]
    public void TheCommittedMetallib_IsCompiledForTheOldestMacOSAnAppStates()
    {
        var metallib = Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(Shaders(), "Generated", "Sdf.metallib")));
        var bundle = File.ReadAllText(Path.Combine(Shaders(), "..", "..", "eQuantic.UI.Native.Build", "MacAppBundle.cs"));
        var oldest = Regex.Match(bundle, @"Text\(""LSMinimumSystemVersion"", ""(?<version>[0-9.]+)""\)").Groups["version"].Value;
        oldest.Should().NotBeEmpty("MacAppBundle states the oldest macOS an app runs on");

        var compiledFor = Regex.Matches(metallib, @"-apple-macosx(?<version>\d+\.\d+)").Select(match => match.Groups["version"].Value)
            .Distinct().ToList();

        compiledFor.Should().Equal([oldest],
            "a Mac loads Sdf.metallib first, and one older than the version it names is outside what it was compiled for: "
            + "scripts/generate-shaders.sh passes that version to the compiler");
    }

    [Fact]
    public void EveryEntryOfTheSource_HasItsSingleEntrySpirvModule()
    {
        var spirv = Path.Combine(Shaders(), "Generated", "spirv");
        Entries().Where(entry => !File.Exists(Path.Combine(spirv, entry + ".spv")))
            .Should().BeEmpty("the Vulkan backend creates each pipeline from spirv/<entry>.spv, "
                + "which ./scripts/generate-shaders.sh writes for every entry it lists");
    }
}
