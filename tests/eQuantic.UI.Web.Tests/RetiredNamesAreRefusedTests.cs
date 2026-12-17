using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A name the SDKs retired fails the build and names its replacement (#2375, EQ4011). MSBuild ignores a
/// property nothing reads, so an app that kept <c>EQuanticSigningIdentity</c> would ship unsigned and see no
/// error: the silent failure is the one the developer surface exists to prevent. The old name is never read;
/// <c>EqRetiredNames.targets</c> reads it only to fail.
/// <para>
/// Asked of MSBuild over a consumer laid out as the SDK's package is. The names reach the table wherever an
/// app writes them: the project, <c>Directory.Build.props</c> (a global property stands in for it, as it
/// overrides every assignment the same way), <c>-p:</c> and the environment, where a CI keeps a secret.
/// </para>
/// </summary>
public class RetiredNamesAreRefusedTests
{
    /// <summary>One retired name of each SDK, and the one that replaces it.</summary>
    public static TheoryData<string, string, string> OneName => new()
    {
        { "eQuantic.UI.Sdk", "EQuanticSourceMaps", "EqSourceMaps" },
        { "eQuantic.UI.Sdk.Native", "EQuanticSigningIdentity", "EqSigningIdentity" },
    };

    public static TheoryData<string> Sdks => ["eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native"];

    /// <summary>The table of <paramref name="sdk"/>: each retired name and what replaces it.</summary>
    private static List<(string Old, string Now)> Table(string sdk) =>
        XDocument.Load(Path.Combine(SdkProbe.RepoRoot(), "src", sdk, "Sdk", "EqRetiredNames.targets"))
            .Descendants("_EqRetiredName")
            .Select(item => ((string)item.Attribute("Include")!, (string)item.Attribute("Now")!))
            .ToList();

    private static int RefusalsIn(string output) =>
        output.Split('\n').Where(line => line.Contains("error EQ4011", StringComparison.Ordinal)).Distinct().Count();

    [Theory]
    [MemberData(nameof(OneName))]
    public void AnOldNameInTheProject_FailsTheRestoreAndTheBuild_NamingTheNewOne(string sdk, string old, string now)
    {
        foreach (var target in new[] { "CollectPackageReferences", "PrepareForBuild" })
        {
            using var consumer = new SdkConsumer(sdk, $"<{old}>x</{old}>");
            var (exitCode, output) = consumer.Msbuild(null, $"-t:{target}");

            exitCode.Should().NotBe(0, $"{target}: {output}");
            output.Should().Contain("EQ4011").And.Contain($"{old} is now {now}", target);
        }
    }

    [Theory]
    [MemberData(nameof(OneName))]
    public void AnOldNameInTheEnvironment_AndInDashP_IsRefusedToo(string sdk, string old, string now)
    {
        using var consumer = new SdkConsumer(sdk);

        var (environmentExit, environmentOutput) = consumer.Msbuild(
            new Dictionary<string, string> { [old] = "a-secret" }, "-t:CollectPackageReferences");
        var (globalExit, globalOutput) = consumer.Msbuild(null, "-t:CollectPackageReferences", $"-p:{old}=x");

        environmentExit.Should().NotBe(0, environmentOutput);
        environmentOutput.Should().Contain($"{old} is now {now}", "a CI keeps its notary password in the environment");
        environmentOutput.Should().NotContain("a-secret", "the name is refused, never the value printed");
        globalExit.Should().NotBe(0, globalOutput);
        globalOutput.Should().Contain($"{old} is now {now}");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void EveryRetiredNameAtOnce_IsOneErrorListingAllOfThem(string sdk)
    {
        var table = Table(sdk);
        table.Should().HaveCountGreaterThan(8, "the table must have been read, or this checked nothing");
        using var consumer = new SdkConsumer(sdk,
            string.Concat(table.Select(row => $"<{row.Old}>x</{row.Old}>")),
            items: "<EmbeddedResource Include=\"a.ttf\" EQuanticFont=\"true\" />");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences");

        exitCode.Should().NotBe(0, output);
        RefusalsIn(output).Should().Be(1, "one error lists every pair: a build that stops on the first makes an app fix them one by one");
        foreach (var (old, now) in table) output.Should().Contain($"{old} is now {now}");
        output.Should().Contain("EQuanticFont is now EqFont");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheFontMetadataAlone_IsRefused(string sdk)
    {
        using var consumer = new SdkConsumer(sdk, items: "<EmbeddedResource Include=\"a.ttf\" EQuanticFont=\"true\" />");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences");

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4011").And.Contain("EQuanticFont is now EqFont");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void AProjectThatSetsOnlyNewNames_Builds(string sdk)
    {
        var properties = string.Concat(Table(sdk).Where(row => Regex.IsMatch(row.Now, "^Eq[A-Za-z]+$"))
            .Select(row => $"<{row.Now}>x</{row.Now}>"));
        using var consumer = new SdkConsumer(sdk, properties,
            items: "<EmbeddedResource Include=\"a.ttf\" EqFont=\"true\" />");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences");

        exitCode.Should().Be(0, output);
        output.Should().NotContain("EQ4011");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheTableAndTheSurfaceAgree(string sdk)
    {
        var baseline = File.ReadAllLines(Path.Combine(SdkProbe.RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "developer-surface.baseline.txt"));
        var table = Table(sdk);

        foreach (var (old, now) in table)
        {
            baseline.Should().NotContain($"msbuild {sdk} {old}", "a retired name is no longer the surface");
            if (Regex.IsMatch(now, "^Eq[A-Za-z]+$"))
                baseline.Should().Contain($"msbuild {sdk} {now}", $"{old} is retired in favour of a name the surface must hold");
            else
                now.Should().StartWith("(", "a row with no new name says so in words, in parentheses");
        }
        // And the other way round: every name of the surface that the old spelling had is in the table.
        baseline.Where(line => line.StartsWith($"msbuild {sdk} Eq", StringComparison.Ordinal))
            .Select(line => line.Split(' ')[2]).Where(name => name != "EqcCliPath")
            .Should().OnlyContain(name => table.Any(row => row.Now == name),
                "a name an app may write that the table does not know as a replacement was never renamed from anything");
    }

    /// <summary>A password is a retired name's value too: the table holds whether a name is set, never what it is set to,
    /// since an item's metadata is written into every log of the build, a binary log included.</summary>
    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheTable_KeepsNoValue_OnAnyRow(string sdk)
    {
        const string secret = "hunter2-the-notary-password";
        var table = Table(sdk);
        using var consumer = new SdkConsumer(sdk, string.Concat(table.Select(row => $"<{row.Old}>{secret}</{row.Old}>")));

        var (exitCode, output) = consumer.Msbuild(null, "-getItem:_EqRetiredName");

        exitCode.Should().Be(0, output);
        output.Should().NotContain(secret, "no row of the table carries the value of the name it watches");
        output.Should().Contain(table[0].Old, "the rows are there, so a table that vanished does not pass this");

        // And in the file itself: a row names the old name and its replacement, and watches the name by a condition.
        XDocument.Load(Path.Combine(SdkProbe.RepoRoot(), "src", sdk, "Sdk", "EqRetiredNames.targets"))
            .Descendants("_EqRetiredName").SelectMany(item => item.Attributes()).Select(attribute => attribute.Name.LocalName)
            .Distinct().Should().BeEquivalentTo(["Include", "Now", "Condition"]);
    }

    private static string AnIconPack(string root, string markerName)
    {
        var dll = Path.Combine(root, "pack", "lib", "net10.0", "Third.Party.Icons.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(dll)!);
        File.WriteAllText(dll, "");
        Directory.CreateDirectory(Path.Combine(root, "pack", "tools", "source"));
        File.WriteAllText(Path.Combine(root, "pack", "tools", "source", markerName), "");
        return dll;
    }

    [Fact]
    public void AnIconPackThatDeclaresItselfWithTheOldMarker_IsRefused_NamingThePackageAndTheNewMarker()
    {
        var root = Directory.CreateTempSubdirectory("eq-marker-").FullName;
        try
        {
            var dll = AnIconPack(root, "EQuanticIconPack.marker");
            using var consumer = new SdkConsumer("eQuantic.UI.Sdk",
                items: $"""<ReferencePathWithRefAssemblies Include="{dll}" />""");

            var (exitCode, output) = consumer.Msbuild(null, "-t:_EqRefuseRetiredIconPacks");

            exitCode.Should().NotBe(0, output);
            output.Should().Contain("EQ4011").And.Contain("Third.Party.Icons").And.Contain("EqIconPack.marker");
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }

    [Fact]
    public void AnIconPackWithTheNewMarker_IsNotRefused()
    {
        var root = Directory.CreateTempSubdirectory("eq-marker-").FullName;
        try
        {
            var dll = AnIconPack(root, "EqIconPack.marker");
            using var consumer = new SdkConsumer("eQuantic.UI.Sdk",
                items: $"""<ReferencePathWithRefAssemblies Include="{dll}" />""");

            var (exitCode, output) = consumer.Msbuild(null, "-t:_EqRefuseRetiredIconPacks");

            exitCode.Should().Be(0, output);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }

    /// <summary>The row of the version says what is true: the SDK no longer reads the property, and a project
    /// outside the SDK that does read it names it for itself (two real solutions set it in Directory.Build.props and
    /// read it from projects the SDK is not imported into).</summary>
    [Theory]
    [MemberData(nameof(Sdks))]
    public void TheVersionRow_SaysTheSdkNoLongerReadsIt_AndWhatToDoIfAProjectOutsideDoes(string sdk)
    {
        using var consumer = new SdkConsumer(sdk, "<EQuanticUIVersion>1.2.3</EQuanticUIVersion>");

        var (exitCode, output) = consumer.Msbuild(null, "-t:CollectPackageReferences");

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQuanticUIVersion").And.Contain("no longer reads it")
            .And.Contain("every eQuantic.UI package takes the SDK's version").And.Contain("name of your own");
        output.Should().NotContain("remove it)", "removing it is not true for a project outside the SDK that reads it");
    }

    /// <summary>The table's end, and the start check of the configuration root's (design D4): through 0.x and
    /// 1.x, and gone in 2.0's first preview, which is when the rule that lets anything leave applies. The
    /// version decides it, never memory (#323).</summary>
    private static List<string> Overdue(string version, IEnumerable<string> leftovers) =>
        ReleaseVersion.Major(version) >= 2 ? [.. leftovers] : [];

    private static List<string> Leftovers()
    {
        var src = Path.Combine(SdkProbe.RepoRoot(), "src");
        var separator = Path.DirectorySeparatorChar;
        return [.. Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}")
                           && !path.Contains($"{separator}node_modules{separator}"))
            .Where(path => Path.GetFileName(path) == "EqRetiredNames.targets"
                           || (Path.GetFileName(path).StartsWith("RetiredConfigurationRoot", StringComparison.Ordinal)
                               && path.EndsWith(".cs", StringComparison.Ordinal)))
            .Select(path => Path.GetRelativePath(SdkProbe.RepoRoot(), path))
            .Order(StringComparer.Ordinal)];
    }

    [Fact]
    public void TheRefusalLeavesInTheFirstPreviewOfTwo()
    {
        var leftovers = Leftovers();
        leftovers.Should().NotBeEmpty("the refusal is in the tree until 2.0, and a scan that finds none has lost its way");

        var version = ReleaseVersion.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly);
        Overdue(version, leftovers).Should().BeEmpty(
            $"at {version} the names retired in 0.3 may go: delete the table (EqRetiredNames.targets) and the start check of the "
            + "configuration root (RetiredConfigurationRoot*.cs), and put the line in the release notes");
    }

    [Theory]
    [InlineData("0.3.0-preview.2", false)]
    [InlineData("1.3.0", false)]
    [InlineData("2.0.0-preview.1", true)]
    [InlineData("2.0.0", true)]
    public void TheTripWire_FiresAtAMajorOfTwoOrMore(string version, bool fires) =>
        Overdue(version, ["src/eQuantic.UI.Sdk/Sdk/EqRetiredNames.targets"]).Any().Should().Be(fires);
}
