using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An app's id is stated once and reaches the Mac's bundle, the iPhone's and Android's package (#2798). The Mac read
/// <c>EqBundleId</c> alone and the phones .NET's <c>ApplicationId</c> alone, so an app that stated one of them had two ids,
/// and one that stated neither did not build for the iPhone.
/// </summary>
public class AnAppStatesItsIdOnceTests
{
    private const string Native = "eQuantic.UI.Sdk.Native";
    private const string NoApplicationId = "<ApplicationId></ApplicationId>";

    /// <summary>The words of Java, none of which can be a part of a package's name.</summary>
    private static readonly HashSet<string> JavaWords =
    [
        "abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default",
        "do", "double", "else", "enum", "extends", "false", "final", "finally", "float", "for", "goto", "if", "implements",
        "import", "instanceof", "int", "interface", "long", "native", "new", "null", "package", "private", "protected",
        "public", "return", "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws",
        "transient", "true", "try", "void", "volatile", "while",
    ];

    private static Dictionary<string, string> Ids(SdkConsumer app)
    {
        var (exitCode, output) = app.Msbuild(null, "-getProperty:ApplicationId", "-getProperty:_EqBundleId", "-getProperty:_EqDefaultBundleId");
        exitCode.Should().Be(0, output);
        return JsonDocument.Parse(output).RootElement.GetProperty("Properties").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString() ?? "");
    }

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net10.0-ios")]
    [InlineData("net10.0-android")]
    public void TheIdTheAppStates_IsTheOneEveryPlatformReads(string framework)
    {
        using var app = new SdkConsumer(Native, $"""
            <TargetFramework>{framework}</TargetFramework><OutputType>Exe</OutputType>{NoApplicationId}
            <EqBundleId>com.acme.cash</EqBundleId>
            """);

        var ids = Ids(app);

        ids["_EqBundleId"].Should().Be("com.acme.cash", "the Mac's bundle and its signature read it");
        ids["ApplicationId"].Should().Be("com.acme.cash", "the phones' builds read .NET's name");
    }

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net10.0-ios")]
    [InlineData("net10.0-android")]
    public void AnAppThatStatesNone_HasOneOnEveryPlatform(string framework)
    {
        using var app = new SdkConsumer(Native, $"""
            <TargetFramework>{framework}</TargetFramework><OutputType>Exe</OutputType>{NoApplicationId}
            <AssemblyName>Cash_Flow</AssemblyName>
            """);

        var ids = Ids(app);

        ids["_EqBundleId"].Should().Be("com.equantic.cashflow");
        ids["ApplicationId"].Should().Be("com.equantic.cashflow");
    }

    [Fact]
    public void AnIdStatedUnderDotNetsOwnName_IsTheMacsToo()
    {
        using var app = new SdkConsumer(Native, "<OutputType>Exe</OutputType><ApplicationId>com.acme.cash</ApplicationId>");

        Ids(app)["_EqBundleId"].Should().Be("com.acme.cash");
    }

    /// <summary>A library is in no store.</summary>
    [Fact]
    public void ALibrary_IsGivenNone()
    {
        using var library = new SdkConsumer(Native, $"<OutputType>Library</OutputType>{NoApplicationId}");

        Ids(library).Values.Should().OnlyContain(value => value == "");
    }

    /// <summary>Every row in one MSBuild, which evaluates the file for each name.</summary>
    [Fact]
    public void TheIdOfAnAppThatStatesNone_IsValidOnBothSystems()
    {
        var expected = new Dictionary<string, string>
        {
            ["EQuanticNativeApp"] = "com.equantic.equanticnativeapp",
            ["Acme.Cash"] = "com.equantic.acme.cash",
            ["Cash_Flow-2"] = "com.equantic.cashflow2", // Apple refuses the first mark and Android the second
            ["2048"] = "com.equantic.app2048",
            ["Acme.New.3D"] = "com.equantic.acme.appnew.app3d", // a word of Java, and a digit first
            ["News.Newer"] = "com.equantic.news.newer", // a word that only begins as one
            ["New.Switch"] = "com.equantic.appnew.appswitch", // two in a row
            ["Acme..Cash."] = "com.equantic.acme.cash",
            ["_"] = "com.equantic.app",
            ["Погода"] = "com.equantic.app",
        };
        var folder = Directory.CreateTempSubdirectory("eq-app-id-").FullName;
        try
        {
            var probe = Path.Combine(folder, "probe.proj");
            new XDocument(new XElement("Project",
                new XElement("Import", new XAttribute("Project",
                    Path.Combine(SdkProbe.RepoRoot(), "src", Native, "Sdk", "EqAppId.targets"))),
                new XElement("ItemGroup", expected.Keys.Select(name => new XElement("Case", new XAttribute("Include", name)))),
                new XElement("Target", new XAttribute("Name", "Each"),
                    new XElement("MSBuild", new XAttribute("Projects", "$(MSBuildProjectFullPath)"), new XAttribute("Targets", "Say"),
                        new XAttribute("Properties", "OutputType=Exe;AssemblyName=%(Case.Identity)"))),
                new XElement("Target", new XAttribute("Name", "Say"),
                    new XElement("Message", new XAttribute("Importance", "high"), new XAttribute("Text", "[$(AssemblyName)]=[$(ApplicationId)]")))))
                .Save(probe);

            var output = SdkProbe.Dotnet(null, null, "msbuild", probe, "-nologo", "-t:Each");

            var given = Regex.Matches(output, @"\[(.*?)\]=\[(.*?)\]").ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
            given.Should().BeEquivalentTo(expected);
            given.Values.Should().OnlyContain(id => Regex.IsMatch(id, @"^[a-z][a-z0-9]*(\.[a-z][a-z0-9]*)+$"));
            given.Values.SelectMany(id => id.Split('.')).Should().NotContain(part => JavaWords.Contains(part));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("com.acme.cash", "com.acme.other", true)]
    [InlineData("com.acme.cash", "com.acme.cash", false)]
    [InlineData("com.acme.cash", "", false)]
    [InlineData("", "com.acme.cash", false)]
    public void TwoIds_AreRefused(string bundle, string application, bool refused)
    {
        using var app = new SdkConsumer(Native,
            $"<OutputType>Exe</OutputType><EqBundleId>{bundle}</EqBundleId><ApplicationId>{application}</ApplicationId>");

        // CollectPackageReferences is where a restore asks, so an app with two ids is told before it restores anything.
        var (exitCode, output) = app.Msbuild(null, "-t:CollectPackageReferences");

        if (refused)
        {
            exitCode.Should().NotBe(0);
            output.Should().Contain("EQ4014").And.Contain(bundle).And.Contain(application);
        }
        else
        {
            exitCode.Should().Be(0, output);
            output.Should().NotContain("EQ4014");
        }
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("<EqBundleId>com.acme.cash</EqBundleId>", false)]
    public void AnIdTheSdkChose_IsSaid(string stated, bool said)
    {
        using var app = new SdkConsumer(Native,
            $"<OutputType>Exe</OutputType><AssemblyName>Cash</AssemblyName>{NoApplicationId}{stated}");

        var (exitCode, output) = app.Msbuild(null, "-t:PrepareForBuild");

        exitCode.Should().Be(0, output);
        if (said) output.Should().Contain("com.equantic.cash").And.Contain("EqBundleId");
        else output.Should().NotContain("states no id");
    }
}
