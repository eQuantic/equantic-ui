using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// No MSBuild name the repository ships carries the company's name (PRINCIPLES §8, #2375). A property, an
/// item type, an item's metadata, a target and a reference to any of them begin with <c>Eq</c>, or with
/// <c>_Eq</c> when the SDK keeps them for itself, and so does every shipped MSBuild file and marker.
/// <para>
/// The scan reads each file as XML, so a name is what MSBuild reads as one: an element or an attribute, a
/// target's name, the targets a target is ordered against, and a <c>$(…)</c>, <c>@(…)</c> or
/// <c>%(…)</c> reference. A scan of properties alone passed a target still named
/// <c>CompileEQuanticUI</c>, which an app may hook and an IDE lists. Prose is not a name: a comment and
/// the text of a message are left alone, and a package id, <c>eQuantic.UI.*</c>, begins with a lower-case
/// letter and is not the company's name in this sense.
/// </para>
/// <para>
/// <c>EqRetiredNames.targets</c> is the one file that may spell the old names, since it exists to refuse
/// them. The guard of the retired names says when it goes.
/// </para>
/// </summary>
public class NoMsBuildNameCarriesTheCompanysNameTests
{
    private const string Company = "EQuantic";

    private static readonly string[] ShippedFiles = ["*.props", "*.targets", "*.marker"];

    /// <summary>The one file that spells the old names on purpose.</summary>
    private const string Exempt = "EqRetiredNames.targets";

    private static readonly string[] TargetLists =
        ["BeforeTargets", "AfterTargets", "DependsOnTargets", "Targets", "InitialTargets", "DefaultTargets", "Returns"];

    /// <summary>A reference to a property, an item or a metadatum: the first name, and the one after a dot when there is
    /// one, which is the metadata of <c>%(Content.EQuanticX)</c> and a property's own member of <c>$(Name.Member)</c>.</summary>
    private static readonly Regex Reference = new(@"[$@%]\(\s*([A-Za-z0-9_]+)(?:\.([A-Za-z0-9_]+))?", RegexOptions.Compiled);
    private static readonly Regex MetadataRead = new(@"WithMetadataValue\(\s*'([^']+)'", RegexOptions.Compiled);

    /// <summary>Every name <paramref name="document"/> writes or reads, as MSBuild reads names.</summary>
    private static IEnumerable<string> NamesIn(XDocument document)
    {
        foreach (var element in document.Descendants())
        {
            yield return element.Name.LocalName;
            foreach (var attribute in element.Attributes())
            {
                yield return attribute.Name.LocalName;
                var name = attribute.Name.LocalName;
                if (element.Name.LocalName == "Target" && name == "Name") yield return attribute.Value;
                if (TargetLists.Contains(name))
                    foreach (var target in attribute.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        yield return target;
                foreach (var read in ReadsIn(attribute.Value)) yield return read;
            }
            foreach (var text in element.Nodes().OfType<XText>())
                foreach (var read in ReadsIn(text.Value)) yield return read;
        }
    }

    private static IEnumerable<string> ReadsIn(string value) =>
        Reference.Matches(value).SelectMany(match => match.Groups.Cast<Group>().Skip(1).Where(group => group.Success).Select(group => group.Value))
            .Concat(MetadataRead.Matches(value).Select(match => match.Groups[1].Value));

    private static IEnumerable<string> Offending(XDocument document) =>
        NamesIn(document).Where(name => name.Contains(Company, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal);

    private static string RepoRoot() => SdkProbe.RepoRoot();

    /// <summary>Every shipped MSBuild file: under <c>src/</c> outside any build output, and the root's
    /// own <c>Directory.Build.*</c>.</summary>
    private static IReadOnlyList<string> Files()
    {
        var separator = Path.DirectorySeparatorChar;
        var inSource = ShippedFiles
            .SelectMany(pattern => Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), pattern, SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}")
                           && !path.Contains($"{separator}node_modules{separator}"));
        var atTheRoot = new[] { "Directory.Build.props", "Directory.Build.targets" }
            .Select(name => Path.Combine(RepoRoot(), name)).Where(File.Exists);
        return [.. inSource.Concat(atTheRoot).Order(StringComparer.Ordinal)];
    }

    [Fact]
    public void NoShippedMsBuildFile_NamesAnythingAfterTheCompany()
    {
        var files = Files();
        files.Select(Path.GetFileName).Should().Contain(["Sdk.props", "Sdk.targets", "Directory.Build.targets"],
            "the scan must have reached the SDKs and the root, or it checked nothing");

        var found = new List<string>();
        foreach (var file in files.Where(path => Path.GetFileName(path) != Exempt && Path.GetExtension(path) is ".props" or ".targets"))
            foreach (var name in Offending(XDocument.Load(file)))
                found.Add($"{Path.GetRelativePath(RepoRoot(), file)}: {name}");

        found.Should().BeEmpty(
            "an app writes `Eq…` and the SDK keeps `_Eq…` for itself; the company's name is in no name of the SDK's");
    }

    [Fact]
    public void NoShippedMsBuildFile_IsNamedAfterTheCompany()
    {
        Files().Select(path => Path.GetRelativePath(RepoRoot(), path))
            .Where(path => Path.GetFileName(path) != Exempt && Path.GetFileName(path).Contains(Company, StringComparison.Ordinal))
            .Should().BeEmpty("a file name an app's project may import or a pack may carry is a name too");
    }

    /// <summary>The scanner, on inputs made for it. Each of the first group is a shape a narrower scan
    /// lets through: the test above reads every file in the tree through the same code.</summary>
    [Theory]
    [InlineData("<Project><PropertyGroup><EQuanticSourceMaps>x</EQuanticSourceMaps></PropertyGroup></Project>", true)]
    [InlineData("<Project><Target Name=\"CompileEQuanticUI\" /></Project>", true)]
    [InlineData("<Project><Target Name=\"Eq\" AfterTargets=\"Build;CopyEQuanticRuntime\" /></Project>", true)]
    [InlineData("<Project><Target Name=\"Eq\" DependsOnTargets=\"_EQuanticInputs\" /></Project>", true)]
    [InlineData("<Project><ItemGroup><_EQuanticFile Include=\"a\" /></ItemGroup></Project>", true)]
    [InlineData("<Project><ItemGroup><Content Include=\"a\" EQuanticFont=\"true\" /></ItemGroup></Project>", true)]
    [InlineData("<Project><ItemGroup><Content Include=\"a\"><EQuanticFont>true</EQuanticFont></Content></ItemGroup></Project>", true)]
    [InlineData("<Project><PropertyGroup><X Condition=\"'$(EQuanticOutputPath)' != ''\">1</X></PropertyGroup></Project>", true)]
    [InlineData("<Project><PropertyGroup><X>@(EQuanticList)</X></PropertyGroup></Project>", true)]
    [InlineData("<Project><ItemGroup><X Include=\"a\" Condition=\"'%(Content.EQuanticX)' != ''\" /></ItemGroup></Project>", true)]
    [InlineData("<Project><ItemGroup><X Include=\"a\" Condition=\"'%(_EQuanticItem.Name)' != ''\" /></ItemGroup></Project>", true)]
    [InlineData("<Project><ItemGroup><X Include=\"a\" Condition=\"'%(Content.EqX)' != ''\" /></ItemGroup></Project>", false)]
    [InlineData("<Project><ItemGroup><X Include=\"@(Content->WithMetadataValue('EQuanticFont', 'true'))\" /></ItemGroup></Project>", true)]
    [InlineData("<Project><PropertyGroup><EqSourceMaps>x</EqSourceMaps><_EqFile>$(EqSourceMaps)</_EqFile></PropertyGroup><Target Name=\"EqCompile\" BeforeTargets=\"Build\" /></Project>", false)]
    [InlineData("<Project><!-- EQuanticSourceMaps, once --><Target Name=\"Eq\"><Message Text=\"EQuantic.UI: no\" /></Target><ItemGroup><PackageReference Include=\"eQuantic.UI.Lucide\" /></ItemGroup></Project>", false)]
    public void TheScanner_FindsTheCompanyInEveryKindOfName(string xml, bool offends) =>
        Offending(XDocument.Parse(xml)).Any().Should().Be(offends);
}
