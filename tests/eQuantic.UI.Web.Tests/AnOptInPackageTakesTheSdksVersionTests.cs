using System.IO.Compression;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An app references an opt-in package by its id alone, and the SDK gives it its own version (#2375, D2): the way
/// .NET's SDK gives <c>Microsoft.AspNetCore.App</c> the version it carries. A version the app writes that is not
/// the SDK's fails with EQ4010, so an app never mixes versions, and one beside the source tree fails with EQ4012
/// where there is no version to give.
/// <para>
/// Proved through a real restore, never through the property: a consumer laid out as the SDK's package is, a local
/// feed holding one opt-in package at the SDK's version and at another, each case restored with the static-graph
/// evaluation off and on (the two restore modes read the references differently), and the answer read from
/// <c>obj/project.assets.json</c>. The SDK's own references are removed in the body, since the feed holds
/// no package of the SDK's; what is proved is the target's, which sees every reference whatever declared it.
/// </para>
/// <para>
/// The two wrong fixes are cases that must fail. An <c>Update</c> in <c>Sdk.props</c> runs before the project's
/// <c>Include</c> and matches nothing (NU1015 on the versionless reference, case a). A glob
/// <c>Update="eQuantic.UI.*"</c> in <c>Sdk.targets</c> fills case a, and then rewrites case d's explicit version to the
/// SDK's, in silence, and fails case e with NU1008: those two cases are what catch it.
/// </para>
/// </summary>
public class AnOptInPackageTakesTheSdksVersionTests : IDisposable
{
    private const string Other = "9.9.8-preview.4";
    private const string Pack = "eQuantic.UI.Fake";

    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(5);

    private readonly string _feed = Directory.CreateTempSubdirectory("eq-feed-").FullName;
    private readonly string _packages = Directory.CreateTempSubdirectory("eq-pkgs-").FullName;

    public AnOptInPackageTakesTheSdksVersionTests()
    {
        foreach (var version in new[] { SdkConsumer.PackageVersion, Other })
        {
            using var archive = ZipFile.Open(Path.Combine(_feed, $"{Pack}.{version}.nupkg"), ZipArchiveMode.Create);
            using (var writer = new StreamWriter(archive.CreateEntry($"{Pack}.nuspec").Open()))
                writer.Write($"""<?xml version="1.0"?><package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>{Pack}</id><version>{version}</version><authors>t</authors><description>t</description></metadata></package>""");
            using (var writer = new StreamWriter(archive.CreateEntry("lib/net10.0/_._").Open())) writer.Write("");
            using (var writer = new StreamWriter(archive.CreateEntry("[Content_Types].xml").Open()))
                writer.Write("""<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="nuspec" ContentType="application/octet" /><Default Extension="_" ContentType="application/octet" /><Default Extension="xml" ContentType="application/octet" /></Types>""");
        }
    }

    public void Dispose()
    {
        foreach (var folder in new[] { _feed, _packages })
        {
            try { Directory.Delete(folder, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }

    /// <summary>Restores a consumer whose body holds <paramref name="reference"/>, and answers what NuGet resolved
    /// for the pack, or the restore's own words when it fails.</summary>
    private (int ExitCode, string Output, string? Resolved) Restore(
        string sdk, string reference, bool staticGraph, string centralProps = "")
    {
        var files = new List<(string File, string Text)>
        {
            ("nuget.config", $"""<configuration><packageSources><clear /><add key="feed" value="{_feed}" /></packageSources></configuration>"""),
        };
        if (centralProps.Length > 0) files.Add(("Directory.Packages.props", centralProps));
        using var consumer = new SdkConsumer(sdk, items: $"""<PackageReference Remove="eQuantic.UI.*" />{reference}""", beside: files);
        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["restore", consumer.Project, "-nologo", $"-p:RestoreUseStaticGraphEvaluation={staticGraph}",
             $"-p:RestorePackagesPath={_packages}"], Deadline, SdkProbe.RepoRoot());
        string? resolved = null;
        var assets = Path.Combine(Path.GetDirectoryName(consumer.Project)!, "obj", "project.assets.json");
        if (exitCode == 0 && File.Exists(assets))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(assets));
            resolved = json.RootElement.GetProperty("libraries").EnumerateObject()
                .Select(library => library.Name).SingleOrDefault(name => name.StartsWith(Pack + "/", StringComparison.Ordinal));
        }
        return (exitCode, output + error, resolved);
    }

    private static readonly string[] BothSdks = ["eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native"];

    public static TheoryData<string, bool> EverySdkInBothModes
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var sdk in BothSdks) foreach (var mode in new[] { false, true }) data.Add(sdk, mode);
            return data;
        }
    }

    private const string Expected = Pack + "/" + SdkConsumer.PackageVersion;

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void AReferenceWithNoVersion_ResolvesAtTheSdksVersion(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph);

        exitCode.Should().Be(0, output);
        resolved.Should().Be(Expected);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void TheIdInAnotherCase_ResolvesAtTheSdksVersionToo(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved) = Restore(sdk, $"""<PackageReference Include="{Pack.ToLowerInvariant()}" />""", staticGraph);

        exitCode.Should().Be(0, output);
        resolved.Should().Be(Expected, "NuGet ids are case-insensitive, and so is the SDK's reading of them");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void TheSdksOwnVersionWritten_IsAcceptedAsRedundant(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved) = Restore(sdk,
            $"""<PackageReference Include="{Pack}" Version="{SdkConsumer.PackageVersion}" />""", staticGraph);

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        resolved.Should().Be(Expected);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void AnotherVersion_FailsWithEq4010_NamingBoth_AndIsNeverRewritten(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved) = Restore(sdk, $"""<PackageReference Include="{Pack}" Version="{Other}" />""", staticGraph);

        exitCode.Should().NotBe(0, "a version the app wrote is its own: replacing it in silence is the rewrite the design refuses; " + output);
        output.Should().Contain("EQ4010").And.Contain(Pack).And.Contain(Other).And.Contain(SdkConsumer.PackageVersion);
        resolved.Should().BeNull();
    }

    private const string Central = """
        <Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup>{0}</Project>
        """;

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_ANamedPackageWithNoPackageVersion_ResolvesAtTheSdksVersion(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, ""));

        exitCode.Should().Be(0, output);
        resolved.Should().Be(Expected);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_AnotherPackageVersion_FailsWithEq4010(string sdk, bool staticGraph)
    {
        var (exitCode, output, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, $"""<ItemGroup><PackageVersion Include="{Pack}" Version="{Other}" /></ItemGroup>"""));

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4010").And.Contain(Other);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_AVersionOverride_FailsWithEq4010(string sdk, bool staticGraph)
    {
        var (exitCode, output, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" VersionOverride="{Other}" />""", staticGraph,
            centralProps: string.Format(Central, $"""<ItemGroup><PackageVersion Include="{Pack}" Version="{SdkConsumer.PackageVersion}" /></ItemGroup>"""));

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4010").And.Contain(Other);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void AReferenceWrittenWithTheRetiredVersionProperty_StillResolvesWhenNothingSetsIt(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved) = Restore(sdk,
            $"""<PackageReference Include="{Pack}" Version="$(EQuanticUIVersion)" />""", staticGraph);

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4011", "nothing set the old name: an unset one is not a use of it");
        resolved.Should().Be(Expected, "the attribute is empty, which is a reference with no version");
    }

    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void TheSdksOwnReferences_StayAtItsVersion_AndPassTheCheck(string sdk)
    {
        using var consumer = new SdkConsumer(sdk, items: $"""<PackageReference Include="{Pack}" />""");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-getItem:PackageReference");

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        var references = json.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray()
            .Where(item => item.GetProperty("Identity").GetString()!.StartsWith("eQuantic.UI.", StringComparison.Ordinal))
            .ToDictionary(item => item.GetProperty("Identity").GetString()!, item => item.GetProperty("Version").GetString());
        references.Should().ContainKey("eQuantic.UI.Primitives").And.ContainKey(Pack);
        references.Values.Should().OnlyContain(version => version == SdkConsumer.PackageVersion,
            "the SDK's own references are equal to its version by construction, and the opt-in one is given it");
    }

    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void BesideTheSourceTree_AVersionlessReference_FailsWithEq4012_NamingTheProjectReference(string sdk)
    {
        using var consumer = new SdkConsumer(sdk, items: $"""<PackageReference Include="{Pack}" />""");

        // Beside the source tree: the switch the SDK's own props decide, handed as a global property.
        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-p:_EqSourceTree=true");

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4012").And.Contain(Pack).And.Contain("ProjectReference");
    }
}
