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

    private readonly FakeFeed _feed = new();

    public AnOptInPackageTakesTheSdksVersionTests()
    {
        _feed.Add(Pack, SdkConsumer.PackageVersion);
        _feed.Add(Pack, Other);
    }

    public void Dispose() => _feed.Dispose();

    /// <summary>What a restore of a consumer answered: the exit code and words, what NuGet resolved for the pack, and the
    /// properties read from the consumer once restored (the <c>Pkg…</c> paths NuGet generates).</summary>
    private sealed record Restored(
        int ExitCode, string Output, string? Resolved, IReadOnlyDictionary<string, string> Properties, string Items, string Assets);

    /// <summary>Restores a consumer whose body holds <paramref name="reference"/>, and answers what NuGet resolved
    /// for the pack, or the restore's own words when it fails.</summary>
    private Restored Restore(string sdk, string reference, bool staticGraph, string centralProps = "", string[]? read = null)
    {
        var files = new List<(string File, string Text)> { _feed.NuGetConfig };
        if (centralProps.Length > 0) files.Add(("Directory.Packages.props", centralProps));
        using var consumer = new SdkConsumer(sdk, items: reference, beside: files);
        // The SDK's own references stay: what an app restores is the SDK's whole set beside the opt-in package, and
        // Central Package Management refuses a Version on a reference that is not implicitly defined (NU1008).
        _feed.AddWhatTheSdkReferences(consumer, SdkConsumer.PackageVersion, except: Pack);
        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["restore", consumer.Project, "-nologo", $"-p:RestoreUseStaticGraphEvaluation={staticGraph}",
             $"-p:RestorePackagesPath={_feed.Packages}"], Deadline, SdkProbe.RepoRoot());
        string? resolved = null;
        var properties = new Dictionary<string, string>();
        string items = "", assetsText = "";
        var assets = Path.Combine(Path.GetDirectoryName(consumer.Project)!, "obj", "project.assets.json");
        if (exitCode == 0 && File.Exists(assets))
        {
            assetsText = File.ReadAllText(assets);
            using var json = JsonDocument.Parse(assetsText);
            resolved = json.RootElement.GetProperty("libraries").EnumerateObject()
                .Select(library => library.Name).SingleOrDefault(name => name.StartsWith(Pack + "/", StringComparison.Ordinal));
            if (read is { Length: > 0 })
            {
                var (_, answer) = consumer.Msbuild(null, [.. read.Select(name => $"-getProperty:{name}")]);
                // One property answers as its bare value, several as JSON.
                if (read.Length == 1) properties[read[0]] = answer.Trim();
                else
                {
                    using var values = JsonDocument.Parse(answer[answer.IndexOf('{')..]);
                    foreach (var name in read)
                        properties[name] = values.RootElement.GetProperty("Properties").GetProperty(name).GetString() ?? "";
                }
            }
            // The references as the build collects them, after the SDK's targets have had their say.
            var (_, collected) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-getItem:PackageReference");
            items = collected;
        }
        return new Restored(exitCode, output + error, resolved, properties, items, assetsText);
    }

    /// <summary>The metadata of the reference to <paramref name="id"/> in <see cref="Restored.Items"/>.</summary>
    private static JsonElement ReferenceTo(Restored restored, string id)
    {
        using var json = JsonDocument.Parse(restored.Items[restored.Items.IndexOf('{')..(restored.Items.LastIndexOf('}') + 1)]);
        return json.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray()
            .Single(item => item.GetProperty("Identity").GetString() == id).Clone();
    }

    private static string Metadata(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) ? value.GetString() ?? "" : "";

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
        var (exitCode, output, resolved, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph);

        exitCode.Should().Be(0, output);
        resolved.Should().Be(Expected);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void TheIdInAnotherCase_ResolvesAtTheSdksVersionToo(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack.ToLowerInvariant()}" />""", staticGraph);

        exitCode.Should().Be(0, output);
        resolved.Should().Be(Expected, "NuGet ids are case-insensitive, and so is the SDK's reading of them");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void TheSdksOwnVersionWritten_IsAcceptedAsRedundant(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved, _, _, _) = Restore(sdk,
            $"""<PackageReference Include="{Pack}" Version="{SdkConsumer.PackageVersion}" />""", staticGraph);

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        resolved.Should().Be(Expected);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void AnotherVersion_FailsWithEq4010_NamingBoth_AndIsNeverRewritten(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" Version="{Other}" />""", staticGraph);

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
        var (exitCode, output, resolved, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, ""));

        exitCode.Should().Be(0, output);
        resolved.Should().Be(Expected);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_AnotherPackageVersion_FailsWithEq4010(string sdk, bool staticGraph)
    {
        var (exitCode, output, _, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, $"""<ItemGroup><PackageVersion Include="{Pack}" Version="{Other}" /></ItemGroup>"""));

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4010").And.Contain(Other);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_AVersionOverride_FailsWithEq4010(string sdk, bool staticGraph)
    {
        var (exitCode, output, _, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" VersionOverride="{Other}" />""", staticGraph,
            centralProps: string.Format(Central, $"""<ItemGroup><PackageVersion Include="{Pack}" Version="{SdkConsumer.PackageVersion}" /></ItemGroup>"""));

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4010").And.Contain(Other);
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void AReferenceWrittenWithTheRetiredVersionProperty_StillResolvesWhenNothingSetsIt(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved, _, _, _) = Restore(sdk,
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
        var (exitCode, output, _, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, ""));

        exitCode.Should().Be(0, output);
        output.Should().NotContain("NU1008", "the SDK's references carry their version as an implicitly defined reference does");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void WithCentralPackageManagementOff_APackageVersionItemIsNoneOfTheSdksBusiness(string sdk, bool staticGraph)
    {
        // A solution with several projects keeps PackageVersion items its other projects use, and one that has the
        // management switched off still reads them: they say nothing here, whatever they hold.
        var (exitCode, output, resolved, _, _, _) = Restore(sdk,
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
            items: $"""<PackageReference Include="{Pack}" Version="{Other}" /><PackageReference Include="eQuantic.UI.Lucide" /><PackageReference Include="eQuantic.UI.Components" Version="1.2.3" />""");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-getItem:PackageReference");

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..(output.LastIndexOf('}') + 1)]);
        var lucide = json.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray()
            .Single(item => item.GetProperty("Identity").GetString() == "eQuantic.UI.Lucide");
        // No version metadata at all, or an empty one: a wildcard would exclude prereleases, and the SDK has none to give.
        (lucide.TryGetProperty("Version", out var version) ? version.GetString() : "").Should().BeEmpty();
        // And an explicit version on an id the SDK brings is the app's own: it does not become the wildcard.
        json.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray()
            .Single(item => item.GetProperty("Identity").GetString() == "eQuantic.UI.Components")
            .GetProperty("Version").GetString().Should().Be("1.2.3");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void AnExactRangeEqualToTheSdksVersion_IsTheSdksVersion_AndAnotherIsRefused(string sdk, bool staticGraph)
    {
        var (exitCode, output, resolved, _, _, _) = Restore(sdk,
            $"""<PackageReference Include="{Pack}" Version="[{SdkConsumer.PackageVersion}]" />""", staticGraph);
        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010", "[x] is the version x, written as NuGet writes an exact one");
        resolved.Should().Be(Expected);

        var (otherExit, otherOutput, _, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" Version="[{Other}]" />""", staticGraph);
        otherExit.Should().NotBe(0, otherOutput);
        otherOutput.Should().Contain("EQ4010");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void UnderCentralPackageManagement_APackageVersionOfAnIdTheProjectNeverReferences_IsNoneOfTheSdksBusiness(string sdk, bool staticGraph)
    {
        // A solution-wide Directory.Packages.props lists every package every project uses: the ones this project does
        // not reference say nothing about it, at whatever version.
        var (exitCode, output, resolved, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central, $"""<ItemGroup><PackageVersion Include="eQuantic.UI.NeverReferenced" Version="{Other}" /></ItemGroup>"""));

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4010");
        resolved.Should().Be(Expected);
    }

    /// <summary>The ids the web SDK brings and reads the path of a package of, and one written with its version.</summary>
    public static TheoryData<string, string, bool, bool> AnIdTheSdkBrings => new()
    {
        { "eQuantic.UI.Charts", "", false, false },
        { "eQuantic.UI.Charts", "", true, true },
        { "eQuantic.UI.Components", SdkConsumer.PackageVersion, false, false },
        { "eQuantic.UI.Components", SdkConsumer.PackageVersion, true, true },
        { "eQuantic.UI.Server", "", false, false },
        { "eQuantic.UI.Spreadsheets", "", true, true },
    };

    [Theory, MemberData(nameof(AnIdTheSdkBrings))]
    public void AnExplicitReferenceToAnIdTheSdkBrings_CannotLoseThePathProperty(string id, string version, bool central, bool staticGraph)
    {
        // The SDK's own reference is implicitly defined, and .NET's SDK removes such an item when the project writes the
        // same id (NETSDK1023), taking its GeneratePathProperty with it: the app's item is filled with the version, the
        // Pkg… property is never generated, and the SDK's targets that read it fail with "not found" or leave the
        // package's sources out of the compile in silence.
        var property = "Pkg" + id.Replace('.', '_');
        var attribute = version.Length > 0 ? $""" Version="{version}" """ : " ";
        var restored = Restore("eQuantic.UI.Sdk", $"""<PackageReference Include="{id}"{attribute}/>""", staticGraph,
            centralProps: central ? string.Format(Central, "") : "", read: [property]);
        var (exitCode, output, properties) = (restored.ExitCode, restored.Output, restored.Properties);

        exitCode.Should().Be(0, output);
        output.Should().NotContain("NETSDK1023");
        properties[property].Should().NotBeEmpty($"{property} is what the SDK's targets read the package's files by");

        // And nothing leaked onto the ids the app did not write: a path property that every item carries passes the
        // assertion above whatever the deduplication does with the app's own.
        var untouched = ReferenceTo(restored, "eQuantic.UI.Primitives");
        Metadata(untouched, "GeneratePathProperty").Should().BeEmpty("the SDK's reference to Primitives asks for none");
        Metadata(untouched, "PrivateAssets").Should().BeEmpty();
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void ACentralPackageVersionOfAnIdTheSdkBrings_AtTheSdksVersion_IsTheSdksToo(string sdk, bool staticGraph)
    {
        // A solution's Directory.Packages.props lists every package any project of it uses, and a plain class library
        // that references Components puts it there. For an SDK project that id is implicitly defined, and NuGet refuses a
        // PackageVersion for one (NU1009): the SDK's item is the only one, and its version is already the SDK's.
        var (exitCode, output, _, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central,
                $"""<ItemGroup><PackageVersion Include="eQuantic.UI.Components" Version="{SdkConsumer.PackageVersion}" /></ItemGroup>"""));

        exitCode.Should().Be(0, output);
        output.Should().NotContain("NU1009");
    }

    [Theory, MemberData(nameof(EverySdkInBothModes))]
    public void ACentralPackageVersionOfAnIdTheSdkBrings_AtAnotherVersion_FailsWithEq4010First(string sdk, bool staticGraph)
    {
        var (exitCode, output, _, _, _, _) = Restore(sdk, $"""<PackageReference Include="{Pack}" />""", staticGraph,
            centralProps: string.Format(Central,
                $"""<ItemGroup><PackageVersion Include="eQuantic.UI.Components" Version="{Other}" /></ItemGroup>"""));

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4010").And.Contain(Other);
    }

    /// <summary>The properties of an SDK project in a solution: nothing the SDK would try to compile or serve.</summary>
    private const string AppProperties =
        "<OutputType>Library</OutputType><EqEnableCompilation>false</EqEnableCompilation><ImplicitUsings>disable</ImplicitUsings>"
        + "<EqImplicitFactoryUsing>false</EqImplicitFactoryUsing><EqImplicitComponentAliases>false</EqImplicitComponentAliases>";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASolutionWithAPlainLibraryAndAnSdkApp_SharingOneDirectoryPackagesProps_RestoresAndBuildsBoth(bool staticGraph)
    {
        // The shape of samples/SharedLibrary under Central Package Management: a plain class library references
        // Components and ONE Directory.Packages.props, at the solution's root, lists it for both projects.
        var central = string.Format(Central,
            $"""<ItemGroup><PackageVersion Include="eQuantic.UI.Components" Version="{SdkConsumer.PackageVersion}" /></ItemGroup>""");
        using var consumer = new SdkConsumer("eQuantic.UI.Sdk", AppProperties,
            items: """<Using Remove="eQuantic.UI.Masking" /><Compile Include="App.cs" />""",
            beside:
            [
                ("../" + _feed.NuGetConfig.File, _feed.NuGetConfig.Text), ("../Directory.Packages.props", central),
                ("App.cs", "namespace App; public static class Entry { }"),
                ("../lib/Lib.csproj", """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include="eQuantic.UI.Components" /></ItemGroup></Project>"""),
                ("../lib/Lib.cs", "namespace Lib; public static class Thing { }"),
            ]);
        _feed.AddWhatTheSdkReferences(consumer, SdkConsumer.PackageVersion);
        var lib = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(consumer.Project)!, "..", "lib", "Lib.csproj"));

        foreach (var project in new[] { lib, consumer.Project })
        {
            var (exitCode, output, error) = ChildProcess.Dotnet(
                ["build", project, "-nologo", $"-p:RestoreUseStaticGraphEvaluation={staticGraph}", $"-p:RestorePackagesPath={_feed.Packages}",
                 "-p:UseSharedCompilation=false"], Deadline, SdkProbe.RepoRoot());
            exitCode.Should().Be(0, $"{Path.GetFileName(project)}: {output}{error}");
        }
    }

    [Fact]
    public void AnAppsMetadataOnAnIdTheSdkBrings_SurvivesTheDeduplication_AndThePathPropertyStays()
    {
        const string server = "eQuantic.UI.Server";
        var restored = Restore("eQuantic.UI.Sdk",
            $"""<PackageReference Include="{server}" PrivateAssets="all" ExcludeAssets="runtime" Aliases="EqSrv" NoWarn="NU1603" />""",
            staticGraph: false, read: ["PkgeQuantic_UI_Server"]);

        restored.ExitCode.Should().Be(0, restored.Output);
        restored.Properties["PkgeQuantic_UI_Server"].Should().NotBeEmpty("the SDK's reference asks for its path property");

        var reference = ReferenceTo(restored, server);
        Metadata(reference, "PrivateAssets").Should().Be("all");
        Metadata(reference, "ExcludeAssets").Should().Be("runtime");
        Metadata(reference, "Aliases").Should().Be("EqSrv");
        Metadata(reference, "NoWarn").Should().Be("NU1603");
        Metadata(reference, "Version").Should().Be(SdkConsumer.PackageVersion);

        using var assets = JsonDocument.Parse(restored.Assets);
        var dependency = assets.RootElement.GetProperty("project").GetProperty("frameworks").GetProperty("net10.0")
            .GetProperty("dependencies").GetProperty(server);
        var raw = dependency.GetRawText();
        // ExcludeAssets="runtime" is the include list without Runtime, which is how restore writes it.
        dependency.GetProperty("include").GetString().Should().NotContain("Runtime", raw).And.Contain("Compile", raw);
        raw.Should().Contain("\"suppressParent\": \"All\"", raw).And.Contain("\"aliases\": \"EqSrv\"", raw).And.Contain("NU1603", raw);
    }

    [Fact]
    public void APathPropertyAnAppAsksForOnAnIdTheSdkGivesNone_IsKept()
    {
        var restored = Restore("eQuantic.UI.Sdk",
            """<PackageReference Include="eQuantic.UI.Web" GeneratePathProperty="true" />""", staticGraph: false, read: ["PkgeQuantic_UI_Web"]);

        restored.ExitCode.Should().Be(0, restored.Output);
        restored.Properties["PkgeQuantic_UI_Web"].Should().NotBeEmpty("the app asked for it and the SDK's item for that id has none");
    }

    [Fact]
    public void WhatTheSdksOwnReferencesCarry_IsWhatTheDeduplicationKnows()
    {
        // The deduplication keeps the app's item and gives it the metadata the SDK's carried and the app did not write.
        // It knows two, by their values: derived here from both SDKs' props, so a third (or another value) is found the
        // day it is written, and not by an app that lost it.
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var values = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var sdk in BothSdks)
            foreach (var reference in System.Xml.Linq.XDocument.Load(Path.Combine(SdkProbe.RepoRoot(), "src", sdk, "Sdk", "Sdk.props"))
                         .Descendants("PackageReference"))
                foreach (var attribute in reference.Attributes().Where(a => a.Name.LocalName is not ("Include" or "Condition" or "Version" or "IsImplicitlyDefined")))
                {
                    names.Add(attribute.Name.LocalName);
                    values.Add($"{attribute.Name.LocalName}={attribute.Value}");
                }

        names.Should().BeEquivalentTo(["GeneratePathProperty", "PrivateAssets"]);
        values.Should().BeEquivalentTo(["GeneratePathProperty=true", "PrivateAssets=all"]);
    }
}
