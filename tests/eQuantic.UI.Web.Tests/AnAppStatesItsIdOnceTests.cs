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

    /// <summary>What .NET for Android leaves of an executable where its workload is installed: a library that says it is an
    /// app. Stated here, since a machine without the workload never rewrites it.</summary>
    [Fact]
    public void AnAndroidAppThatStatesNone_HasOneWhereDotNetMadeItALibrary()
    {
        using var app = new SdkConsumer(Native, $"""
            <TargetFramework>net10.0-android</TargetFramework><OutputType>Library</OutputType><AndroidApplication>true</AndroidApplication>
            {NoApplicationId}<AssemblyName>Cash</AssemblyName>
            """);

        Ids(app)["ApplicationId"].Should().Be("com.equantic.cash");
    }

    [Fact]
    public void AnIdStatedUnderDotNetsOwnName_IsTheMacsToo()
    {
        using var app = new SdkConsumer(Native, "<OutputType>Exe</OutputType><ApplicationId>com.acme.cash</ApplicationId>");

        Ids(app)["_EqBundleId"].Should().Be("com.acme.cash");
    }

    /// <summary>MSBuild reads these after the project's body, inside .NET's own targets. The phones' builds read an id stated
    /// there, so the Mac's bundle has to as well.</summary>
    [Theory]
    [InlineData("Directory.Build.targets", "EqBundleId")]
    [InlineData("Directory.Build.targets", "ApplicationId")]
    [InlineData("App.csproj.user", "EqBundleId")]
    [InlineData("App.csproj.user", "ApplicationId")]
    public void AnIdStatedInAFileMSBuildReadsAfterTheProject_IsTheAppsToo(string file, string name)
    {
        using var app = new SdkConsumer(Native, $"<OutputType>Exe</OutputType>{NoApplicationId}",
            beside: [(file, $"<Project><PropertyGroup><{name}>com.acme.cash</{name}></PropertyGroup></Project>")]);

        var ids = Ids(app);

        ids["_EqBundleId"].Should().Be("com.acme.cash");
        ids["ApplicationId"].Should().Be("com.acme.cash");
        ids["_EqDefaultBundleId"].Should().BeEmpty("the app stated it");
    }

    [Fact]
    public void AnAppMadeExecutableInAFileMSBuildReadsAfterTheProject_HasAnIdToo()
    {
        using var app = new SdkConsumer(Native, $"{NoApplicationId}<AssemblyName>Cash</AssemblyName>",
            beside: [("Directory.Build.targets", "<Project><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>")]);

        Ids(app)["_EqBundleId"].Should().Be("com.equantic.cash");
    }

    /// <summary>.NET for Android's next version takes an executable with no id and no manifest for a console program, and asks
    /// before the SDK has given the app its id.</summary>
    [Fact]
    public void AnAndroidApp_IsNoConsoleProgram()
    {
        using var app = new SdkConsumer(Native, $"<TargetFramework>net10.0-android</TargetFramework><OutputType>Exe</OutputType>{NoApplicationId}");

        var (exitCode, output) = app.Msbuild(null, "-getProperty:AndroidConsoleApplication");

        exitCode.Should().Be(0, output);
        output.Trim().Should().Be("false");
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
    [InlineData("com.acme.cash", "com.acme.Cash", true)] // two apps to Android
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

    /// <summary>A build that may reach a store or a customer says the id is the SDK's choice. <c>_EqMacHead</c> is given, so
    /// that a Linux and a Windows machine ask what a Mac does.</summary>
    [Theory]
    [InlineData("Release", "", true)]
    [InlineData("Debug", "", false)]
    [InlineData("Release", "<EqBundleId>com.acme.cash</EqBundleId>", false)]
    public void AnIdTheSdkChose_IsAWarningInABuildThatMayBeShipped(string configuration, string stated, bool warned)
    {
        using var app = new SdkConsumer(Native,
            $"<OutputType>Exe</OutputType><AssemblyName>Cash</AssemblyName>{NoApplicationId}{stated}");

        var (exitCode, output) = app.Msbuild(null, "-t:PrepareForBuild", $"-p:Configuration={configuration}", "-p:_EqMacHead=true");

        exitCode.Should().Be(0, output);
        if (warned) output.Should().Contain("warning EQ4015").And.Contain("'com.equantic.cash'").And.Contain("EqBundleId");
        else output.Should().NotContain("EQ4015");
    }

    /// <summary>What each platform reads the id from: a desktop that is no Mac has none, and a phone's own manifest that names
    /// one wins over the properties, so there the default is nobody's id.</summary>
    [Theory]
    [InlineData("net10.0", "", "", false)]
    [InlineData("net10.0-ios", "", "", true)]
    [InlineData("net10.0-ios", "Info.plist", "<plist><dict><key>CFBundleIdentifier</key><string>com.acme.own</string></dict></plist>", false)]
    [InlineData("net10.0-ios", "Info.plist", "<plist><dict><key>UIFileSharingEnabled</key><true/></dict></plist>", true)]
    [InlineData("net10.0-android", "", "", true)]
    [InlineData("net10.0-android", "AndroidManifest.xml", """<manifest package="com.acme.own" />""", false)]
    [InlineData("net10.0-android", "AndroidManifest.xml", """<manifest><uses-permission android:name="com.acme.package" /></manifest>""", true)]
    public void ADefaultId_IsWarnedOfWhereItIsTheAppsId(string framework, string file, string text, bool warned)
    {
        using var app = new SdkConsumer(Native, $"""
            <TargetFramework>{framework}</TargetFramework><OutputType>Exe</OutputType>{NoApplicationId}
            <AndroidManifest Condition="'{file}' == 'AndroidManifest.xml'">{file}</AndroidManifest>
            """, beside: file.Length > 0 ? [(file, text)] : []);

        // The target alone: a machine without the phones' workloads builds nothing for them.
        var (exitCode, output) = app.Msbuild(null, "-t:_EqSayDefaultBundleId", "-p:Configuration=Release", "-p:EqMacAppBundle=false");

        exitCode.Should().Be(0, output);
        output.Contains("EQ4015").Should().Be(warned, output);
    }
}
