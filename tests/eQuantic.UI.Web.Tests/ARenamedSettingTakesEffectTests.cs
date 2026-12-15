using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A renamed setting does what its old name did (#2375). A guard that reads the SDK's files can only say the
/// names agree with each other; a setting that is spelled one way in the SDK and another in what reads it
/// passes every such guard and is silently ignored.
/// <para>
/// So the proof is the narrowest run of the real path: a project shaped as <c>samples/DefaultUIDashboard</c>
/// is, importing the web SDK's own <c>Sdk.props</c> and <c>Sdk.targets</c> from the source tree, restored and
/// evaluated by a real MSBuild, runs the shipped target that writes eqc's arguments with
/// <c>-p:EqSourceMaps=external</c>, and eqc's own reader reads the mode from the file the target wrote. With
/// nothing set, Debug's answer is <c>Full</c>, and <c>none</c> is read as <c>None</c>. It runs no bun and no transpile: from the project
/// to eqc's options the path is MSBuild's and eqc's reader, both real. It is not the sample itself because a
/// build that reaches the sample's project references builds projects of this checkout, whose outputs another
/// test's build writes too, and <c>ChildProcess.Dotnet</c> refuses that (#2011). The source-tree SDK finds eqc
/// and its tasks under each project's own <c>bin/&lt;Configuration&gt;</c>, so neither <c>ArtifactsPath</c>
/// nor another configuration can move them.
/// </para>
/// <para>
/// The native SDK's twin is an evaluation of the real <c>samples/PhotonDesktop</c>: a folder named by
/// <c>EqAssetsDir</c> moves the generated one, which <c>EqGeneratedAssetsDir</c> follows.
/// </para>
/// </summary>
public class ARenamedSettingTakesEffectTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(10);

    private static SourceMapMode ModeEqcIsHanded(string? sourceMaps)
    {
        var root = Directory.CreateTempSubdirectory("eq-renamed-").FullName;
        try
        {
            var sdk = Path.Combine(SdkProbe.RepoRoot(), "src", "eQuantic.UI.Sdk", "Sdk");
            var project = Path.Combine(root, "app", "App.csproj");
            Directory.CreateDirectory(Path.GetDirectoryName(project)!);
            // The shape of a sample's project file, with no reference to a project of this checkout.
            File.WriteAllText(project, $"""
                <Project>
                    <Import Project="{Path.Combine(sdk, "Sdk.props")}" />
                    <PropertyGroup>
                        <TargetFramework>net10.0</TargetFramework>
                    </PropertyGroup>
                    <ItemGroup>
                        <ProjectReference Remove="@(ProjectReference)" />
                    </ItemGroup>
                    <Import Project="{Path.Combine(sdk, "Sdk.targets")}" />
                </Project>
                """);
            // No bun is run, so none is unpacked: a zip that is not there makes the unpack a no-op, where the real one
            // would write the user's cache.
            var noBun = Path.Combine(root, "no-bun.zip");
            string[] arguments =
            [
                "msbuild", project, "-restore", "-nologo", "-v:m", "-t:_EqCompilerArguments", $"-p:BunZipPath={noBun}",
                .. sourceMaps is null ? [] : new[] { $"-p:EqSourceMaps={sourceMaps}" },
            ];
            var (exitCode, output, error) = ChildProcess.Dotnet(arguments, Deadline, SdkProbe.RepoRoot());
            exitCode.Should().Be(0, output + error);

            var file = Directory.EnumerateFiles(Path.GetDirectoryName(project)!, "equantic.eqc.rsp", SearchOption.AllDirectories).Single();
            return AppBuildOptions.FromArguments(AppBuildOptions.ReadArguments(["@" + file])).SourceMaps;
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }

    [Fact]
    public void TheWebSdksSourceMapsSetting_ReachesEqcsOptions()
    {
        ModeEqcIsHanded("external").Should().Be(SourceMapMode.External,
            "EqSourceMaps is the setting an app writes, and eqc's reader is what the build ends in");
        ModeEqcIsHanded("none").Should().Be(SourceMapMode.None);
        ModeEqcIsHanded(null).Should().Be(SourceMapMode.Full,
            "the same run with nothing set is Debug's default, so the answers above came from the setting");
    }

    [Fact]
    public void TheNativeSdksAssetsFolder_MovesTheGeneratedOneWithIt()
    {
        var project = Path.Combine(SdkProbe.RepoRoot(), "samples", "PhotonDesktop", "PhotonDesktop.csproj");

        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["msbuild", project, "-nologo", "-p:EqAssetsDir=Art", "-getProperty:EqGeneratedAssetsDir"], Deadline, SdkProbe.RepoRoot());

        exitCode.Should().Be(0, output + error);
        output.Trim().Should().Be("Art/.generated");
    }
}
