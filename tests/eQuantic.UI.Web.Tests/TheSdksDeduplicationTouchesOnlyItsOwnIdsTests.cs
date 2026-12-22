using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What an app writes about the ids the SDK already brings is made one item for each id (#2375), and nothing else it
/// references is the SDK's to touch. Proved through the paths a real consumer takes, because a case that read one
/// item's metadata passed while a batch modification of EVERY reference shipped: a library packed on the SDK, a plain
/// test project that references an SDK app, and the references as the build collects them.
/// <para>
/// Inside a target an item <c>Update</c> is read by MSBuild as a modification of every item of the type, so an app's
/// own <c>Third.Party</c> reference came out with <c>PrivateAssets=all</c> and <c>GeneratePathProperty=true</c>: the
/// package a library was packed with left its nuspec, and a project that referenced the app lost the package's
/// types (CS0103). And the same SDK id written twice (once in <c>Directory.Build.props</c>, once in the csproj) made
/// the .NET SDK remove every implicit item of that id, so the package was missing from the restore.
/// </para>
/// </summary>
public class TheSdksDeduplicationTouchesOnlyItsOwnIdsTests : IDisposable
{
    private const string ThirdParty = "Third.Party.Icons";
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(5);

    /// <summary>The properties of an SDK project that is a library, with nothing the SDK would compile or serve.</summary>
    private const string LibraryProperties =
        "<OutputType>Library</OutputType><EqEnableCompilation>false</EqEnableCompilation><ImplicitUsings>disable</ImplicitUsings>"
        + "<EqImplicitFactoryUsing>false</EqImplicitFactoryUsing><EqImplicitComponentAliases>false</EqImplicitComponentAliases>"
        + "<IsPackable>true</IsPackable><PackageId>Proof.Lib</PackageId><Version>1.0.0</Version><Authors>t</Authors><Description>t</Description>";

    private const string LibrarySources = """<Using Remove="eQuantic.UI.Masking" /><Compile Include="App.cs" />""";

    private readonly FakeFeed _feed = new();

    public void Dispose() => _feed.Dispose();

    public static TheoryData<string> Sdks => ["eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native"];

    private SdkConsumer Consumer(string sdk, string references, params (string File, string Text)[] beside)
    {
        var consumer = new SdkConsumer(sdk, sdk == "eQuantic.UI.Sdk" ? LibraryProperties : "<OutputType>Library</OutputType>",
            items: references + (sdk == "eQuantic.UI.Sdk" ? LibrarySources : ""),
            beside: [_feed.NuGetConfig, ("App.cs", "namespace App; public static class Entry { public static string Home => Third.Party.Icons.Home; }"), .. beside]);
        _feed.AddWhatTheSdkReferences(consumer, SdkConsumer.PackageVersion);
        return consumer;
    }

    private void FeedThirdParty() =>
        _feed.AddLibrary(ThirdParty, "1.0.0", "namespace Third.Party; public static class Icons { public const string Home = \"home\"; }");

    private static JsonElement ItemsOf(SdkConsumer consumer, string id)
    {
        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-getItem:PackageReference");
        exitCode.Should().Be(0, output);
        using var json = JsonDocument.Parse(output[output.IndexOf('{')..(output.LastIndexOf('}') + 1)]);
        return json.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray()
            .Single(item => item.GetProperty("Identity").GetString() == id).Clone();
    }

    private static bool Has(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && !string.IsNullOrEmpty(value.GetString());

    [Theory]
    [MemberData(nameof(Sdks))]
    public void AnUnrelatedReference_CarriesNoMetadataOfTheSdks(string sdk)
    {
        var references = $"""<PackageReference Include="{ThirdParty}" Version="1.0.0" /><PackageReference Include="eQuantic.UI.Components" PrivateAssets="none" />""";
        using var consumer = Consumer(sdk, references);

        var thirdParty = ItemsOf(consumer, ThirdParty);

        Has(thirdParty, "PrivateAssets").Should().BeFalse("PrivateAssets=all on an app's own reference stops its package at the app");
        Has(thirdParty, "GeneratePathProperty").Should().BeFalse("a path property is the SDK's for its own ids");
        Has(thirdParty, "IsImplicitlyDefined").Should().BeFalse("the reference is the app's own");
    }

    /// <summary>Packs a library built on the SDK with an unrelated reference and answers the nuspec's dependency ids.</summary>
    private IReadOnlyList<string> PackedDependencies(string componentsReference)
    {
        FeedThirdParty();
        using var consumer = Consumer("eQuantic.UI.Sdk", $"""<PackageReference Include="{ThirdParty}" Version="1.0.0" />{componentsReference}""");
        var output = Path.Combine(Path.GetDirectoryName(consumer.Project)!, "out");

        var (exitCode, text, error) = ChildProcess.Dotnet(
            ["pack", consumer.Project, "-nologo", $"-p:RestorePackagesPath={_feed.Packages}", "-p:UseSharedCompilation=false", "-o", output],
            Deadline, SdkProbe.RepoRoot());

        exitCode.Should().Be(0, text + error);
        using var archive = ZipFile.OpenRead(Path.Combine(output, "Proof.Lib.1.0.0.nupkg"));
        using var nuspec = archive.GetEntry("Proof.Lib.nuspec")!.Open();
        return [.. XDocument.Load(nuspec).Descendants().Where(element => element.Name.LocalName == "dependency")
            .Select(dependency => (string)dependency.Attribute("id")!)];
    }

    [Fact]
    public void ALibraryPackedOnTheSdk_KeepsAnUnrelatedDependency_AndEveryPackageOfTheSdks()
    {
        var dependencies = PackedDependencies("");

        dependencies.Should().Contain([ThirdParty, "eQuantic.UI.Primitives", "eQuantic.UI.Components", "eQuantic.UI.Charts", "eQuantic.UI.Server"]);
    }

    [Fact]
    public void ALibraryPackedOnTheSdk_LeavesOutAnSdkPackageTheAppKeepsPrivate_AndOnlyThat()
    {
        var dependencies = PackedDependencies("""<PackageReference Include="eQuantic.UI.Components" PrivateAssets="all" />""");

        dependencies.Should().NotContain("eQuantic.UI.Components", "the app asked for it not to flow");
        dependencies.Should().Contain([ThirdParty, "eQuantic.UI.Primitives", "eQuantic.UI.Charts", "eQuantic.UI.Server"]);
    }

    [Fact]
    public void ALibraryPackedOnTheSdk_KeepsAnSdkPackageTheAppWritesAgainWithNothing()
    {
        var dependencies = PackedDependencies("""<PackageReference Include="eQuantic.UI.Components" />""");

        dependencies.Should().Contain([ThirdParty, "eQuantic.UI.Components", "eQuantic.UI.Primitives"]);
    }

    [Fact]
    public void AProjectThatReferencesAnSdkApp_SeesThePackagesTheAppReferences()
    {
        FeedThirdParty();
        using var consumer = Consumer("eQuantic.UI.Sdk", $"""<PackageReference Include="{ThirdParty}" Version="1.0.0" /><PackageReference Include="eQuantic.UI.Components" PrivateAssets="none" />""");
        var test = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(consumer.Project)!, "..", "test"));
        Directory.CreateDirectory(test);
        File.WriteAllText(Path.Combine(test, "Test.csproj"),
            $"""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include="{consumer.Project}" /></ItemGroup></Project>""");
        File.WriteAllText(Path.Combine(test, "Uses.cs"), "namespace T; public static class Uses { public static string Home => Third.Party.Icons.Home; }");
        File.Copy(Path.Combine(Path.GetDirectoryName(consumer.Project)!, "nuget.config"), Path.Combine(test, "nuget.config"));

        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["build", Path.Combine(test, "Test.csproj"), "-nologo", $"-p:RestorePackagesPath={_feed.Packages}", "-p:UseSharedCompilation=false"],
            Deadline, SdkProbe.RepoRoot());

        exitCode.Should().Be(0, "the third-party type must reach the project that references the app: " + output + error);
        using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(test, "obj", "project.assets.json")));
        assets.RootElement.GetProperty("libraries").EnumerateObject().Select(library => library.Name)
            .Should().Contain(name => name.StartsWith(ThirdParty + "/", StringComparison.Ordinal),
                "the package flows through the app to the project that references it");
    }

    private const string ComponentsInTheProps =
        """<Project><ItemGroup><PackageReference Include="eQuantic.UI.Components" /></ItemGroup></Project>""";

    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheSameSdkIdWrittenInThePropsAndInTheProject_RestoresWithThePackage(string sdk)
    {
        using var consumer = Consumer(sdk, """<PackageReference Include="eQuantic.UI.Components" PrivateAssets="all" />""",
            ("Directory.Build.props", ComponentsInTheProps));

        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["restore", consumer.Project, "-nologo", $"-p:RestorePackagesPath={_feed.Packages}"], Deadline, SdkProbe.RepoRoot());

        exitCode.Should().Be(0, output + error);
        output.Should().NotContain("NETSDK1023");
        using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(consumer.Project)!, "obj", "project.assets.json")));
        assets.RootElement.GetProperty("libraries").EnumerateObject().Select(library => library.Name)
            .Should().Contain(name => name.StartsWith("eQuantic.UI.Components/", StringComparison.Ordinal),
                "the id is written twice and must not vanish from the restore");
        var written = assets.RootElement.GetProperty("project").GetProperty("frameworks").GetProperty("net10.0")
            .GetProperty("dependencies").GetProperty("eQuantic.UI.Components");
        written.GetProperty("suppressParent").GetString().Should().Be("All", "the copy that carries metadata is the one that stays");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheSameSdkIdWrittenTwiceWithDifferentMetadata_FailsWithEq4013_NamingTheIdAndBothValues(string sdk)
    {
        using var consumer = Consumer(sdk, """<PackageReference Include="eQuantic.UI.Components" PrivateAssets="all" />""",
            ("Directory.Build.props", """<Project><ItemGroup><PackageReference Include="eQuantic.UI.Components" PrivateAssets="none" /></ItemGroup></Project>"""));

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences");

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4013").And.Contain("eQuantic.UI.Components").And.Contain("PrivateAssets='all'").And.Contain("PrivateAssets='none'");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheSameSdkIdWrittenTwiceTheSame_IsOneReference(string sdk)
    {
        using var consumer = Consumer(sdk, """<PackageReference Include="eQuantic.UI.Components" PrivateAssets="all" />""",
            ("Directory.Build.props", """<Project><ItemGroup><PackageReference Include="eQuantic.UI.Components" PrivateAssets="all" /></ItemGroup></Project>"""));

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences", "-getItem:PackageReference");

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4013").And.NotContain("NETSDK1023");
    }

    /// <summary>MSBuild ignores the <c>Update</c> attribute of an item inside a target and reads the element as a modification
    /// of EVERY item of its type, filtered only by the conditions on its metadata: it looks like a selection and is not one,
    /// which is how an app's own references came out with the SDK's metadata. Derived from both SDKs' files, so the next one
    /// is found the day it is written.</summary>
    [Theory]
    [MemberData(nameof(Sdks))]
    public void NoItemInsideATarget_IsWrittenWithAnUpdate(string sdk)
    {
        var scanned = 0;
        var offences = new List<string>();
        foreach (var file in new[] { "Sdk.props", "Sdk.targets", "EqRetiredNames.targets", "EqProjectSources.targets" })
        {
            var path = Path.Combine(SdkProbe.RepoRoot(), "src", sdk, "Sdk", file);
            if (!File.Exists(path)) continue;
            foreach (var target in XDocument.Load(path).Descendants("Target"))
            {
                scanned++;
                offences.AddRange(target.Descendants("ItemGroup").SelectMany(group => group.Elements())
                    .Where(item => item.Attribute("Update") is not null)
                    .Select(item => $"{file}: target {(string?)target.Attribute("Name")}: <{item.Name.LocalName} Update=\"{(string?)item.Attribute("Update")}\">"));
            }
        }

        scanned.Should().BeGreaterThan(10, "the scan must have reached the SDK's targets");
        offences.Should().BeEmpty("inside a target an Update is a modification of every item of the type: set the metadata on a private list and include it");
    }
}
