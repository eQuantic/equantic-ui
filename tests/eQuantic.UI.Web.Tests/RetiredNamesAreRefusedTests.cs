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

    /// <summary>The names of the surface that were never spelled another way, so the table owes them no row: eqc's own
    /// path, and each name an app has written only since the rename, with why it writes it.</summary>
    private static readonly string[] NeverSpelledOtherwise =
    [
        "EqcCliPath",
        // Where the picture catalog is declared, for an app whose own `Images` it would collide with (#682).
        "EqImagesNamespace",
    ];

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
            .Select(line => line.Split(' ')[2]).Where(name => !NeverSpelledOtherwise.Contains(name))
            .Should().OnlyContain(name => table.Any(row => row.Now == name),
                "a name an app may write is a replacement the table knows, or one of NeverSpelledOtherwise, with its reason");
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

    /// <summary>The binary log of a build of the consumer, as bytes of text: the log is a gzip stream whose strings are
    /// kept as they are.</summary>
    private static string BinaryLogText(string path)
    {
        using var gzip = new System.IO.Compression.GZipStream(File.OpenRead(path), System.IO.Compression.CompressionMode.Decompress);
        using var memory = new MemoryStream();
        gzip.CopyTo(memory);
        return System.Text.Encoding.Latin1.GetString(memory.ToArray());
    }

    /// <summary>MSBuild writes a property it expands from the environment into the binary log with its value, so a
    /// condition that reads <c>$(EQuanticNotaryPassword)</c> put a CI's notary password there. A row asks the
    /// environment, which logs nothing, before it asks the property, which logs a value the environment gave it.</summary>
    public static TheoryData<string, string> EverySdkInEverySpelling
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var sdk in new[] { "eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native" })
                foreach (var spelling in new[] { "as written", "UPPER", "lower" }) data.Add(sdk, spelling);
            return data;
        }
    }

    /// <summary>The name as the environment spells it. On macOS and Linux an environment variable's name is case-sensitive
    /// where an MSBuild property's is not, and the usual spelling of a variable is upper case.</summary>
    private static string Spelled(string name, string spelling) => spelling switch
    {
        "UPPER" => name.ToUpperInvariant(),
        "lower" => name.ToLowerInvariant(),
        _ => name,
    };

    [Theory]
    [MemberData(nameof(EverySdkInEverySpelling))]
    public void ASecretInTheEnvironment_IsRefused_AndNeverReachesTheBinaryLog(string sdk, string spelling)
    {
        const string secret = "hunter2-the-notary-password-from-the-environment";
        var log = Path.Combine(Path.GetTempPath(), $"eq-secret-{Guid.NewGuid():n}.binlog");
        try
        {
            var names = Table(sdk).Select(row => row.Old).ToList();
            using var consumer = new SdkConsumer(sdk);
            var environment = names.ToDictionary(name => Spelled(name, spelling), _ => secret);

            // ChildProcess.Dotnet takes away what changes what a log holds (MSBUILDLOGALLENVIRONMENTVARIABLES writes every
            // variable of the environment into it), so the answer is the table's and not the machine's.
            var (exitCode, output) = consumer.Msbuild(environment, "-t:CollectPackageReferences", $"-bl:{log}");

            exitCode.Should().NotBe(0, output);
            output.Should().Contain($"{names[0]} is now").And.NotContain(secret);
            File.Exists(log).Should().BeTrue("the binary log is what is read here");
            BinaryLogText(log).Should().NotContain(secret, "no condition of the table expands a property the environment gave");
        }
        finally
        {
            try { File.Delete(log); }
            catch (IOException) { /* a temp file */ }
        }
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void ANameSetInTheProjectOrOnTheCommandLine_IsStillRefused(string sdk)
    {
        var name = Table(sdk)[0].Old;
        using var inBody = new SdkConsumer(sdk, $"<{name}>x</{name}>");
        using var onTheLine = new SdkConsumer(sdk);

        var (bodyExit, bodyOutput) = inBody.Msbuild(null, "-t:CollectPackageReferences");
        var (lineExit, lineOutput) = onTheLine.Msbuild(null, "-t:CollectPackageReferences", $"-p:{name}=x");

        bodyExit.Should().NotBe(0, bodyOutput);
        bodyOutput.Should().Contain("EQ4011").And.Contain($"{name} is now");
        lineExit.Should().NotBe(0, lineOutput);
        lineOutput.Should().Contain("EQ4011").And.Contain($"{name} is now");
    }

    /// <summary>A pack the project references through a project reference, built by a real <c>dotnet build</c> of the
    /// consumer: the SDK's refusal rides the build's own order, where a target called by name sees the items a test
    /// wrote and none of the ones the build had not filled yet.</summary>
    private static (int ExitCode, string Output) BuildAConsumerOfAPack(string markerName, bool asAPackage)
    {
        using var feed = new FakeFeed();
        var root = Directory.CreateTempSubdirectory("eq-pack-build-").FullName;
        try
        {
            var pack = Path.Combine(root, "pack");
            Directory.CreateDirectory(pack);
            File.WriteAllText(Path.Combine(pack, "Third.Party.Icons.csproj"),
                """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""");
            File.WriteAllText(Path.Combine(pack, "Icons.cs"), "namespace Third.Party; public static class Icons { public const string Home = \"home\"; }");

            string reference;
            if (asAPackage)
            {
                // As a package lays its files out: lib/<tfm>/X.dll, and tools/source/<marker> two folders above the assembly,
                // which is where the SDK looks for a pack's marker from the assembly NuGet resolved.
                var (built, buildOutput, buildError) = ChildProcess.Dotnet(
                    ["build", Path.Combine(pack, "Third.Party.Icons.csproj"), "-nologo", "-o", Path.Combine(root, "built"), "-p:UseSharedCompilation=false"],
                    TimeSpan.FromMinutes(5), SdkProbe.RepoRoot());
                built.Should().Be(0, buildOutput + buildError);
                var marker = Path.Combine(root, markerName);
                File.WriteAllText(marker, "");
                feed.Add("Third.Party.Icons", "1.0.0", new Dictionary<string, string>
                {
                    ["lib/net10.0/Third.Party.Icons.dll"] = Path.Combine(root, "built", "Third.Party.Icons.dll"),
                    [$"tools/source/{markerName}"] = marker,
                });
                reference = """<PackageReference Include="Third.Party.Icons" Version="1.0.0" />""";
            }
            else
            {
                File.WriteAllText(Path.Combine(pack, markerName), "");
                reference = $"""<ProjectReference Include="{Path.Combine(pack, "Third.Party.Icons.csproj")}" />""";
            }

            using var consumer = new SdkConsumer("eQuantic.UI.Sdk",
                properties: "<OutputType>Library</OutputType><EqEnableCompilation>false</EqEnableCompilation><ImplicitUsings>disable</ImplicitUsings><EqImplicitFactoryUsing>false</EqImplicitFactoryUsing><EqImplicitComponentAliases>false</EqImplicitComponentAliases>",
                items: reference + """<Using Remove="eQuantic.UI.Masking" /><Compile Include="App.cs" />""",
                beside: [feed.NuGetConfig, ("App.cs", "namespace App; public static class Entry { }")]);
            feed.AddWhatTheSdkReferences(consumer, SdkConsumer.PackageVersion);

            var (exitCode, output, error) = ChildProcess.Dotnet(
                ["build", consumer.Project, "-nologo", $"-p:RestorePackagesPath={feed.Packages}", "-p:UseSharedCompilation=false",
                 $"-p:BaseOutputPath={Path.Combine(root, "out")}/", $"-p:BaseIntermediateOutputPath={Path.Combine(root, "obj")}/"],
                TimeSpan.FromMinutes(5), SdkProbe.RepoRoot());
            return (exitCode, output + error);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABuildOfAProjectThatReferencesAPackWithTheOldMarker_FailsWithEq4011(bool asAPackage)
    {
        var (exitCode, output) = BuildAConsumerOfAPack("EQuanticIconPack.marker", asAPackage);

        exitCode.Should().NotBe(0, output);
        output.Should().Contain("EQ4011").And.Contain("Third.Party.Icons").And.Contain("EqIconPack.marker");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABuildOfAProjectThatReferencesAPackWithTheNewMarker_Builds(bool asAPackage)
    {
        var (exitCode, output) = BuildAConsumerOfAPack("EqIconPack.marker", asAPackage);

        exitCode.Should().Be(0, output);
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
