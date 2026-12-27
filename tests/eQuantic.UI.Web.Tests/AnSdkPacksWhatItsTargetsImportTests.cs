using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A file an SDK's <c>Sdk.props</c> or <c>Sdk.targets</c> imports by a relative path is in the package wherever the
/// importer is (#2375). The web SDK's package carries its two files twice, at <c>Sdk/</c> for an app that writes
/// <c>&lt;Project Sdk="eQuantic.UI.Sdk"&gt;</c> and at <c>build/eQuantic.UI.Sdk.{props,targets}</c> for one that
/// references the package, and a relative import resolves beside the importer: under <c>build/</c> a file packed only
/// at <c>Sdk/</c> is not there, and evaluation fails with MSB4019. Read from the csproj of each SDK, so a file added to
/// an import tomorrow is held the day it is.
/// </summary>
public class AnSdkPacksWhatItsTargetsImportTests
{
    public static TheoryData<string> Sdks => ["eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native"];

    /// <summary>A file named relative to the importer's own folder: an <c>Import</c> of a bare file name, and a value that
    /// builds a path from <c>$(MSBuildThisFileDirectory)</c> and names a <c>.targets</c> or <c>.props</c> file (the web SDK
    /// hands one to the projects it reads the sources of, as <c>CustomAfterMicrosoftCommonTargets</c>), which resolves
    /// beside the importer the same way.</summary>
    private static readonly Regex BesideTheImporter = new(@"\$\(MSBuildThisFileDirectory\)([A-Za-z0-9_.]+\.(?:targets|props))\b", RegexOptions.Compiled);

    private static IEnumerable<string> RelativeImports(string sdk)
    {
        var documents = new[] { "Sdk.props", "Sdk.targets" }
            .Select(file => XDocument.Load(Path.Combine(SdkProbe.RepoRoot(), "src", sdk, "Sdk", file))).ToList();
        var imported = documents
            .SelectMany(document => document.Descendants("Import"))
            .Where(import => import.Attribute("Sdk") is null) // another SDK's file, which that SDK's package carries
            .Select(import => (string?)import.Attribute("Project"))
            .OfType<string>()
            .Where(path => !path.Contains("$(", StringComparison.Ordinal) && !path.Contains('/') && !path.Contains('\\'));
        var named = documents.SelectMany(document => document.Descendants())
            .SelectMany(element => element.Attributes().Select(attribute => attribute.Value).Concat(element.Nodes().OfType<XText>().Select(text => text.Value)))
            .SelectMany(value => BesideTheImporter.Matches(value).Select(match => match.Groups[1].Value));
        return imported.Concat(named).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void EveryRelativeImport_IsPackedBesideEveryCopyOfTheImporter(string sdk)
    {
        var imports = RelativeImports(sdk).ToList();
        imports.Should().Contain("EqRetiredNames.targets", "the scan must have reached the SDK's imports");
        if (sdk == "eQuantic.UI.Sdk")
            imports.Should().Contain("EqProjectSources.targets", "the scan must have reached a file the SDK names from its own folder");

        var csproj = XDocument.Load(Path.Combine(SdkProbe.RepoRoot(), "src", sdk, sdk + ".csproj"));
        var packed = csproj.Descendants("Content")
            .Select(content => (Include: (string?)content.Attribute("Include") ?? "", Path: (string?)content.Attribute("PackagePath") ?? ""))
            .ToList();

        // Where the importer is copied to: every PackagePath of Sdk.props or Sdk.targets, which is the folder an import
        // of a bare file name resolves in.
        var folders = packed.Where(item => item.Include is @"Sdk\Sdk.props" or @"Sdk\Sdk.targets" or @"Sdk\**")
            .Select(item => item.Path is "Sdk" ? "Sdk" : Path.GetDirectoryName(item.Path.Replace('\\', '/'))!.Replace('\\', '/'))
            .Distinct().ToList();
        folders.Should().Contain("Sdk");

        foreach (var import in imports)
            foreach (var folder in folders)
            {
                var covered = packed.Any(item =>
                    (item.Include == @"Sdk\**" && folder == "Sdk")
                    || (item.Include == $@"Sdk\{import}" && item.Path.Replace('\\', '/').TrimEnd('/') == folder)
                    || (item.Include == $@"Sdk\{import}" && item.Path.Replace('\\', '/') == $"{folder}/{import}"));
                covered.Should().BeTrue($"{import} is imported by a file packed under {folder}/, and must be packed there too");
            }
    }
}
