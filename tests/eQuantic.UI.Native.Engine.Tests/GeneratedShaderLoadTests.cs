using eQuantic.UI.Native.Engine.Metal;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A Mac draws with the committed <c>Sdf.metallib</c> (#2226). <see cref="MetalDevice"/> compiles the Metal text when the
/// system refuses the file, and the pixels are the same either way, so a library no system but its author's loads costs
/// every launch a compile and passes every parity test. The device's constructor builds each pipeline of the registry,
/// so a file that loads and fails at its first pipeline throws here.
/// </summary>
public class GeneratedShaderLoadTests
{
    [SkippableFact]
    public void AMac_DrawsWithTheCommittedMetallib()
    {
        Skip.IfNot(OperatingSystem.IsMacOS() && MetalBackend.IsSupported, "The committed metallib is macOS's.");

        using var device = new MetalDevice();

        device.RunsTheCompiledLibrary.Should().BeTrue(
            "macOS {0} loads Sdf.metallib, which scripts/generate-shaders.sh compiles for the oldest macOS an app states",
            Environment.OSVersion.Version);
    }
}
