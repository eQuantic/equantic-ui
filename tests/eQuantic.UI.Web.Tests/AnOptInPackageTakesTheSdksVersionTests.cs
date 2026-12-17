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
/// <c>obj/project.assets.json</c>. The SDK's own references stay, with an empty package in the feed for each: they
/// are what Central Package Management meets in a real app (NU1008 refuses a version on a reference that is not
/// implicitly defined), and a case that removed them hid exactly that.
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
        AddPackage(Pack, SdkConsumer.PackageVersion);
        AddPackage(Pack, Other);
    }

    /// <summary>An empty package of <paramref name="id"/> at <paramref name="version"/> in the feed, once.</summary>
    private void AddPackage(string id, string version)
    {
        var path = Path.Combine(_feed, $"{id}.{version}.nupkg");
        if (File.Exists(path)) return;
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var writer = new StreamWriter(archive.CreateEntry($"{id}.nuspec").Open()))
            writer.Write($"""<?xml version="1.0"?><package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>{id}</id><version>{version}</version><authors>t</authors><description>t</description></metadata></package>""");
        using (var writer = new StreamWriter(archive.CreateEntry("lib/net10.0/_._").Open())) writer.Write("");
        using (var writer = new StreamWriter(archive.CreateEntry("[Content_Types].xml").Open()))
            writer.Write("""<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="nuspec" ContentType="application/octet" /><Default Extension="_" ContentType="application/octet" /><Default Extension="xml" ContentType="application/octet" /></Types>""");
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
        using var consumer = new SdkConsumer(sdk, items: reference, beside: files);
        // The SDK's own references stay: what an app restores is the SDK's whole set beside the opt-in package, and
        // Central Package Management refuses a Version on a reference that is not implicitly defined (NU1008). So the
        // feed holds an empty package for each id the SDK references, at the SDK's version.
        var (listed, listing) = consumer.Msbuild(null, "-getItem:PackageReference");
        listed.Should().Be(0, listing);
        using (var items = JsonDocument.Parse(listing[listing.IndexOf('{')..]))
            foreach (var item in items.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray())
            {
                var id = item.GetProperty("Identity").GetString()!;
                if (id.StartsWith("eQuantic.UI.", StringComparison.OrdinalIgnoreCase) && !id.Equals(Pack, StringComparison.OrdinalIgnoreCase))
                    AddPackage(id, SdkConsumer.PackageVersion);
            }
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

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_TheSdksOwnReferences_AreNotRefusedForTheirVersion(string sdk, bool staticGraph)
    {
        var (exitCode, output, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, ""));

        exitCode.Should().Be(0, output);
        output.Should().NotContain("NU1008", "the SDK's references carry their version as an implicitly defined reference does");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void WithCentralPackageManagementOff_APackageVersionItemIsNoneOfTheSdksBusiness(string sdk, bool staticGraph)
    {
        // A solution with several projects keeps PackageVersion items its other projects use, and one that has the
        // management switched off still reads them: they say nothing here, whatever they hold.
        var (exitCode, output, resolved) = Restore(sdk,
            $"""<PackageReference Include="{Pack}" /><PackageVersion Include="{Pack}" Version="{Other}" /><PackageVersion Include="eQuantic.UI.Other" />""",
            staticGraph);

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        resolved.Should().Be(Expected);
    }

    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void AnSdkWithNoNuspec_AndNoSourceTree_RefusesAndFillsNothing(string sdk)
    {
        // Outside the tree and with no package beside it, the SDK has no version of its own and _EqVersion is a
        // wildcard: an explicit version is the app's, and a versionless reference is left for NuGet to refuse.
        using var consumer = new SdkConsumer(sdk, nuspec: false,
            items: $"""<PackageReference Include="{Pack}" Version="{Other}" /><PackageReference Include="eQuantic.UI.Lucide" />""");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-getItem:PackageReference");

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..]);
        var lucide = json.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray()
            .Single(item => item.GetProperty("Identity").GetString() == "eQuantic.UI.Lucide");
        // No version metadata at all, or an empty one: a wildcard would exclude prereleases, and the SDK has none to give.
        (lucide.TryGetProperty("Version", out var version) ? version.GetString() : "").Should().BeEmpty();
    }
}
