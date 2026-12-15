using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// "Is this SDK the one in the repository's <c>src/</c>?" is asked once, and answered by one property,
/// <c>_EqSourceTree</c>, which <c>Sdk.props</c> defines (design D7). It was two, <c>IsEQuanticDevMode</c>
/// in <c>Sdk.props</c> and <c>_EqSourceTree</c> in <c>Sdk.targets</c>, probing two files of the same
/// folder, and an app that set one meant a build that read the other.
/// <para>
/// Three things hold it. The SDK files define the property once each; a build beside the source tree
/// answers <c>true</c> on a real sample; and a copy of the SDK laid out as its package is, beside a
/// nuspec, answers nothing and reads its version from that nuspec.
/// </para>
/// </summary>
public class TheSourceTreeIsOneSwitchTests
{
    public static TheoryData<string> Sdks => ["eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native"];

    public static TheoryData<string> Samples => ["DefaultUIDashboard", "PhotonDesktop"];

    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheSwitchIsDefinedOnce_InTheSdksProps(string sdk)
    {
        var definitions = new[] { "Sdk.props", "Sdk.targets" }
            .Select(file => (file, document: XDocument.Load(Path.Combine(SdkProbe.RepoRoot(), "src", sdk, "Sdk", file))))
            .SelectMany(entry => entry.document.Descendants()
                .Where(element => element.Parent?.Name.LocalName == "PropertyGroup" && element.Name.LocalName == "_EqSourceTree")
                .Select(_ => entry.file))
            .ToList();

        definitions.Should().Equal(["Sdk.props"],
            "one question is asked once: a second definition in Sdk.targets is a second answer to it");
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void BesideTheSourceTree_TheAnswerIsTrue(string sample)
    {
        var project = Path.Combine(SdkProbe.RepoRoot(), "samples", sample, sample + ".csproj");
        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["msbuild", project, "-nologo", "-getProperty:_EqSourceTree"], TimeSpan.FromMinutes(3), SdkProbe.RepoRoot());

        exitCode.Should().Be(0, output + error);
        output.Trim().Should().Be("true", "a sample lives in the tree, and its SDK is the tree's");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void AsAPackageLaysItOut_TheAnswerIsNothing_AndTheVersionIsTheNuspecs(string sdk)
    {
        using var consumer = new SdkConsumer(sdk);

        var (exitCode, output) = consumer.Msbuild(null, "-getProperty:_EqSourceTree", "-getProperty:_EqVersion");

        exitCode.Should().Be(0, output);
        output.Should().Contain($"\"_EqSourceTree\": \"\"").And.Contain($"\"_EqVersion\": \"{SdkConsumer.PackageVersion}\"");
    }
}
