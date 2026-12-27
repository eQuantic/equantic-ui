using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The developer's surface the API analyzer cannot see (#322). <c>PublicApiAnalyzers</c> holds
/// every C# signature; the product principle puts the rest of what a developer writes in three
/// other places — the SDKs' MSBuild properties in the csproj, the configuration sections in
/// appsettings, and the <c>dotnet new</c> template parameters — and renaming any of them is a
/// break a consumer meets as a setting silently ignored, never as a compiler error.
/// <para>
/// So this reads the three from the SOURCE — every developer-facing property and every item metadata
/// the two SDKs' <c>Sdk.props</c>/<c>Sdk.targets</c> define or read (parsed as MSBuild reads them,
/// never matched as text), every configuration section name the
/// source binds, every template parameter and choice — and compares them with a committed
/// baseline. Regenerate with <c>EQ_UPDATE_DEVELOPER_SURFACE=1</c> and read the diff: in preview a
/// line may change with the diff read, and from 1.0 a line may only be added.
/// </para>
/// </summary>
public class DeveloperSurfaceContractTests
{
    private static string RepoRoot([System.Runtime.CompilerServices.CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    private static string BaselinePath => Path.Combine(RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "developer-surface.baseline.txt");

    /// <summary>A property read as MSBuild reads it: <c>$(Name)</c> (or <c>$(Name.Member(…))</c>) in an
    /// attribute or in the text of an element. A comment is not a reading, and a child of an item is
    /// metadata, never a property.</summary>
    private static readonly Regex PropertyReference = new(@"\$\(([A-Za-z0-9_]+)[).\[]", RegexOptions.Compiled);

    /// <summary>Metadata the SDK reads from an item type: <c>@(Type->WithMetadataValue('Name', …))</c>.</summary>
    private static readonly Regex MetadataRead = new(
        @"@\(\s*([A-Za-z0-9_]+)\s*->\s*WithMetadataValue\(\s*'([^']+)'", RegexOptions.Compiled);

    /// <summary>A name the developer writes: the product's prefix, and no underscore, which is the SDK's
    /// own (<c>EqcCliPath</c> is eqc's, and follows the same rule).</summary>
    private static bool IsTheDevelopers(string name) =>
        !name.StartsWith('_') && name.StartsWith("Eq", StringComparison.Ordinal);

    private static IEnumerable<string> AttributeAndTextValues(XDocument document) =>
        document.Descendants().SelectMany(element =>
            element.Attributes().Select(attribute => attribute.Value)
                .Concat(element.Nodes().OfType<XText>().Select(text => text.Value)));

    private static SortedSet<string> PropertiesOf(IEnumerable<XDocument> documents)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var document in documents)
        {
            foreach (var element in document.Descendants().Where(e => e.Parent?.Name.LocalName == "PropertyGroup"))
                names.Add(element.Name.LocalName);
            foreach (var value in AttributeAndTextValues(document))
                foreach (Match match in PropertyReference.Matches(value))
                    names.Add(match.Groups[1].Value);
        }
        names.RemoveWhere(name => !IsTheDevelopers(name));
        return names;
    }

    private static SortedSet<string> MetadataOf(IEnumerable<XDocument> documents)
    {
        var lines = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var document in documents)
            foreach (var value in AttributeAndTextValues(document))
                foreach (Match match in MetadataRead.Matches(value))
                    if (!match.Groups[1].Value.StartsWith('_') && IsTheDevelopers(match.Groups[2].Value))
                        lines.Add($"{match.Groups[1].Value} {match.Groups[2].Value}");
        return lines;
    }

    /// <summary>A configuration section the source binds: a literal given to GetSection or
    /// BindConfiguration, or a SectionName constant.</summary>
    private static readonly Regex SectionBinding = new(
        @"(?:GetSection|BindConfiguration)\(\s*""([^""]+)""|SectionName\s*=\s*""([^""]+)""", RegexOptions.Compiled);

    /// <summary>Every MSBuild SDK the tree ships, DERIVED rather than listed: a project with an
    /// <c>Sdk/Sdk.props</c> is one. A third SDK is then on record the day it appears.</summary>
    private static IReadOnlyList<string> Sdks() =>
        Directory.EnumerateDirectories(Path.Combine(RepoRoot(), "src"))
            .Where(project => File.Exists(Path.Combine(project, "Sdk", "Sdk.props")))
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>The files of the SDK's own folder that a document imports: a setting read in one of them is as much the
    /// developer's as one read in Sdk.targets, and moving it there must not take it off the record.</summary>
    private static IEnumerable<string> ImportedBeside(XDocument document, string directory) =>
        document.Descendants().Where(element => element.Name.LocalName == "Import" && element.Attribute("Sdk") is null)
            .Select(element => Path.Combine(directory, element.Attribute("Project")?.Value ?? ""))
            .Where(File.Exists);

    private static IEnumerable<string> Surface()
    {
        var root = RepoRoot();
        foreach (var sdk in Sdks())
        {
            var directory = Path.Combine(root, "src", sdk, "Sdk");
            var documents = new[] { "Sdk.props", "Sdk.targets" }.Select(f => Path.Combine(directory, f)).Where(File.Exists)
                .Select(file => XDocument.Load(file)).ToList();
            documents.AddRange(documents.SelectMany(document => ImportedBeside(document, directory)).Distinct().ToList()
                .Select(file => XDocument.Load(file)));
            foreach (var name in PropertiesOf(documents)) yield return $"msbuild {sdk} {name}";
            foreach (var read in MetadataOf(documents)) yield return $"metadata {sdk} {read}";
        }

        var sections = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
                     .Where(IsSource))
        {
            foreach (Match match in SectionBinding.Matches(File.ReadAllText(file)))
                sections.Add(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
        }
        foreach (var section in sections) yield return $"config {section}";

        var templates = Path.Combine(root, "src", "eQuantic.UI.Templates", "templates");
        // The pack's stamped copy lives in the project's own obj/, beside templates/ rather than under
        // it, but a template built in place grows one of its own — same filter as the section scan.
        foreach (var manifest in Directory.EnumerateFiles(templates, "template.json", SearchOption.AllDirectories)
                     .Where(IsSource).Order(StringComparer.Ordinal))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(manifest));
            var shortName = json.RootElement.GetProperty("shortName").GetString();
            if (!json.RootElement.TryGetProperty("symbols", out var symbols)) continue;
            foreach (var symbol in symbols.EnumerateObject().OrderBy(s => s.Name, StringComparer.Ordinal))
            {
                if (!symbol.Value.TryGetProperty("type", out var type) || type.GetString() != "parameter") continue;
                yield return $"template {shortName} --{symbol.Name}";
                if (!symbol.Value.TryGetProperty("choices", out var choices)) continue;
                foreach (var choice in choices.EnumerateArray().Select(c => c.GetProperty("choice").GetString()).Order(StringComparer.Ordinal))
                    yield return $"template {shortName} --{symbol.Name}={choice}";
            }
        }
    }

    private static bool IsSource(string path)
    {
        var separator = Path.DirectorySeparatorChar;
        return !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}");
    }

    [Fact]
    public void TheSurfaceAnAppWritesOutsideCSharp_IsTheCommittedOne()
    {
        var current = Surface().ToList();

        // Each scan must have REACHED something before this compares or regenerates: a scan that
        // silently stopped matching would otherwise write a baseline without that part, and every
        // run after it would accept the part unpinned.
        var sdks = Sdks();
        sdks.Should().NotBeEmpty("the tree ships MSBuild SDKs, and a scan that finds none has lost its way");
        foreach (var sdk in sdks)
            current.Should().Contain(line => line.StartsWith($"msbuild {sdk} ", StringComparison.Ordinal),
                $"{sdk} defines developer-facing properties, and the scan must reach them");
        current.Should().Contain(line => line.StartsWith("metadata ", StringComparison.Ordinal),
            "the SDKs read item metadata an app may put on its items, and the scan must reach it");
        current.Should().Contain(line => line.StartsWith("config ", StringComparison.Ordinal),
            "the source binds configuration sections, and the scan must reach them");
        current.Should().Contain(line => line.StartsWith("template ", StringComparison.Ordinal),
            "the templates declare parameters, and the scan must reach them");

        // From 1.0 a line of the contract may only be added (#323). At a stable version neither the
        // comparison nor the regeneration lets one go, since an app may still write it. During a
        // preview, and for the native track's lines at any version, the regeneration writes what it
        // finds and the diff is read into the notes.
        var version = ReleaseVersion.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly);
        if (DeveloperSurfaceRule.BaselineRequired(version))
            File.Exists(BaselinePath).Should().BeTrue(
                $"at {version} the committed baseline is the contract an app relies on, and a regeneration "
                + "needs it to know what may not leave");
        var refused = DeveloperSurfaceRule.Refused(version, Committed().Except(current, StringComparer.Ordinal));
        refused.Should().BeEmpty(
            $"at {version}, which carries no prerelease label, a setting an app may write stays until a "
            + "major: keep reading it beside its replacement, or move the version to the next major's "
            + "preview, where it may go");

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_DEVELOPER_SURFACE") == "1")
        {
            File.WriteAllText(BaselinePath, string.Join("\n", current) + "\n");
            return;
        }

        File.Exists(BaselinePath).Should().BeTrue(
            "no committed baseline — run once with EQ_UPDATE_DEVELOPER_SURFACE=1 and commit the file");
        var committed = Committed();

        var gone = committed.Except(current, StringComparer.Ordinal).ToList();
        var added = current.Except(committed, StringComparer.Ordinal).ToList();
        gone.Should().BeEmpty(
            "each of these is something an app's csproj, appsettings or `dotnet new` line may name, and "
            + "it no longer means anything — a setting that is now silently ignored. If the rename is "
            + "intended, regenerate with EQ_UPDATE_DEVELOPER_SURFACE=1 and put the line in the migration notes");
        added.Should().BeEmpty(
            "the developer's surface grew — regenerate with EQ_UPDATE_DEVELOPER_SURFACE=1 so the new "
            + "setting is on record");
    }

    /// <summary>The rule at both versions, on lines made for the case: the comparison above reads one
    /// version, the one this tree is at, and the other one has to be proved here.</summary>
    [Theory]
    [InlineData("1.1.0", "msbuild eQuantic.UI.Sdk EqSourceMaps", true)]
    [InlineData("1.1.0", "config Eq:ServerActions", true)]
    [InlineData("1.1.0", "template equantic-app shell", true)]
    [InlineData("1.1.0", "msbuild eQuantic.UI.Sdk.Native EqBundleId", false)]
    [InlineData("1.1.0", "template equantic-native shell", false)]
    [InlineData("1.1.0", "metadata eQuantic.UI.Sdk.Native EmbeddedResource EqFont", false)]
    [InlineData("1.1.0", "metadata eQuantic.UI.Sdk EmbeddedResource EqFont", true)]
    [InlineData("1.1.0", "config Eq:Photon", false)]
    [InlineData("1.1.0", "config Eq:Photon:Desktop", false)]
    [InlineData("1.1.0", "config Eq:PhotonWeb", true)]
    [InlineData("2.0.0-preview.1", "msbuild eQuantic.UI.Sdk EqSourceMaps", false)]
    [InlineData("0.2.0-preview.63", "config Eq:ServerActions", false)]
    public void ALineThatLeaves_IsRefused_OnlyWhenItIsTheContractsAtAStableVersion(string version, string line, bool refused)
    {
        DeveloperSurfaceRule.Refused(version, [line]).Should().HaveCount(refused ? 1 : 0);
    }

    [Theory]
    [InlineData("1.1.0", true)]
    [InlineData("2.0.0", true)]
    [InlineData("0.2.0-preview.63", false)]
    public void TheBaselineHasToBeThere_AtAStableVersion(string version, bool required)
    {
        DeveloperSurfaceRule.BaselineRequired(version).Should().Be(required);
    }

    private static List<string> Committed() =>
        File.Exists(BaselinePath)
            ? File.ReadAllText(BaselinePath).Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList()
            : [];
}
