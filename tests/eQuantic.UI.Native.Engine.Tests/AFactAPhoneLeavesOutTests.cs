using eQuantic.UI.Native.Generators;
using eQuantic.UI.Native.Hosting;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A fact stated by NAME that an iPhone's manifest leaves out is a warning at its line, <c>EQ3009</c> (found by the
/// review of #878). The build's tool said so in a line of its log, and the terminal a developer builds in shows no such
/// line at any importance: <c>builder.Bundle.Key("MinimumOSVersion", "18.0")</c> built with nothing said and the app
/// installed on the project's older minimum.
/// </summary>
public class AFactAPhoneLeavesOutTests
{
    /// <summary>Where the test host has no phone, a stand-in type is what tells the generator it builds for one.</summary>
    private const string IPhone = "namespace UIKit { public sealed class UIApplication { } }";
    private const string Android = "namespace Android.App { public sealed class ActivityAttribute : System.Attribute { } }";

    private static (IReadOnlyList<Diagnostic> Diagnostics, string Declared) Run(string body, string? platform = IPhone)
    {
        var program = $$"""
            using System;
            using eQuantic.UI.Native.Hosting;

            public partial class Program
            {
                public static PhotonApplication CreateApp(string[] args)
                {
                    var builder = PhotonApplication.CreateBuilder(args);
                    {{body}}
                    return builder.Build();
                }
            }
            """;
        var trees = new List<SyntaxTree> { CSharpSyntaxTree.ParseText(program, path: "Program.cs") };
        if (platform is not null) trees.Add(CSharpSyntaxTree.ParseText(platform, path: "Platform.cs"));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(PhotonApplication).Assembly.Location));
        var compilation = CSharpCompilation.Create("App", trees, references,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication));

        var result = CSharpGeneratorDriver.Create(new PhotonProgramGenerator())
            .RunGenerators(compilation).GetRunResult().Results.Single();
        return (result.Diagnostics, string.Concat(result.GeneratedSources
            .Where(source => source.HintName == "PhotonBundle.g.cs").Select(source => source.SourceText.ToString())));
    }

    [Theory]
    [InlineData("CFBundleIdentifier", "the project's ApplicationId")]
    [InlineData("MinimumOSVersion", "the project's SupportedOSPlatformVersion")]
    [InlineData("CFBundleExecutable", "the project's AssemblyName")]
    [InlineData("LSMinimumSystemVersion", "only a Mac reads it")]
    [InlineData("LSApplicationCategoryType", "only a Mac reads it")]
    public void ItIsAWarningAtTheLine_SayingWhereTheValueComesFrom(string key, string reason)
    {
        var (diagnostics, declared) = Run($"builder.Bundle.Key(\"{key}\", \"stated\");");

        var warned = diagnostics.Should().ContainSingle().Which;
        warned.Id.Should().Be("EQ3009");
        warned.Severity.Should().Be(DiagnosticSeverity.Warning, "the app is built without the fact, and runs");
        warned.GetMessage().Should().Contain(key).And.Contain(reason).And.Contain("OperatingSystem.IsMacOS()");
        warned.Location.GetLineSpan().Path.Should().Be("Program.cs");
        declared.Should().Contain(key, "the Mac's Info.plist is written from the same line");
    }

    [Fact]
    public void AFlagIsNamedToo() =>
        Run("builder.Bundle.Flag(\"LSUIElement\", true);").Diagnostics.Should().ContainSingle()
            .Which.GetMessage().Should().Contain("LSUIElement");

    /// <summary>The methods are <c>CA1416</c>'s, by the mark they carry: one line is not named twice.</summary>
    [Theory]
    [InlineData("builder.Bundle.Agent().MinimumSystemVersion(\"13.0\").Category(AppCategory.Utilities);")]
    [InlineData("builder.Bundle.Key(\"CFBundleName\", \"Acme\").Flag(\"ITSAppUsesNonExemptEncryption\", false);")]
    [InlineData("builder.Bundle.UrlScheme(\"acme\").Copyright(\"Acme\");")]
    public void AMethodWithAMark_AndAFactAnIPhoneReads_AreNot(string body) =>
        Run(body).Diagnostics.Should().BeEmpty();

    /// <summary>A Mac's build and an Android one read the same line and have nothing to say of an iPhone.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(Android)]
    public void OnlyAnIPhonesBuildSaysIt(string? platform) =>
        Run("builder.Bundle.Key(\"CFBundleIdentifier\", \"com.acme.mac\");", platform).Diagnostics.Should().BeEmpty();

    /// <summary>
    /// One <c>Program.cs</c> serves a Mac and a phone, and .NET's own guard says which one a line is for. The guard kept
    /// the warning quiet and the fact went into the iPhone's manifest all the same, over the name the phone's app has
    /// (found by the review of #878): a line that never runs on a system states nothing in its manifest.
    /// </summary>
    [Theory]
    [InlineData("if (OperatingSystem.IsMacOS()) FACT", false, true)]
    [InlineData("if (OperatingSystem.IsMacOSVersionAtLeast(14)) FACT", false, true)]
    [InlineData("if (OperatingSystem.IsMacOS()) { if (args.Length > 0) FACT }", false, true)]
    [InlineData("if ((args.Length > 0) && OperatingSystem.IsMacOS()) FACT", false, true)]
    [InlineData("if (OperatingSystem.IsMacOS() || OperatingSystem.IsWindows()) FACT", false, true)]
    [InlineData("if (!OperatingSystem.IsIOS()) FACT", false, true)]
    [InlineData("if (OperatingSystem.IsIOS()) { } else FACT", false, true)]
    [InlineData("if (OperatingSystem.IsIOS() || args.Length > 0) { } else FACT", false, true)]
    [InlineData("if (OperatingSystem.IsMacOS()) { } else FACT", true, false)]
    [InlineData("if (!OperatingSystem.IsMacOS()) FACT", true, false)]
    [InlineData("if (OperatingSystem.IsIOS()) FACT", true, false)]
    [InlineData("if (OperatingSystem.IsAndroid() || OperatingSystem.IsWindows()) FACT", false, false)]
    [InlineData("if (OperatingSystem.IsMacOS() || args.Length > 0) FACT", true, true)]
    [InlineData("if (OperatingSystem.IsIOS() && args.Length > 0) { } else FACT", true, true)]
    [InlineData("if (OperatingSystem.IsIOSVersionAtLeast(18)) { } else FACT", true, true)]
    [InlineData("if (OperatingSystem.IsOSPlatform(\"macOS\")) FACT", true, true)]
    [InlineData("if (args.Length > 0) FACT", true, true)]
    public void DotNetsOwnGuard_SaysWhichSystemTheLineIsFor(string body, bool onAnIPhone, bool onAMac)
    {
        body = body.Replace("FACT", "builder.Bundle.Key(\"CFBundleIdentifier\", \"com.acme.other\");");

        var phone = Run(body);
        phone.Declared.Contains("com.acme.other").Should().Be(onAnIPhone);
        phone.Diagnostics.Select(diagnostic => diagnostic.Id).Should().Equal(onAnIPhone ? ["EQ3009"] : []);
        var mac = Run(body, platform: null);
        mac.Declared.Contains("com.acme.other").Should().Be(onAMac);
        mac.Diagnostics.Should().BeEmpty();
    }

    /// <summary>
    /// A name for each system, written in the two branches of one <c>if</c>: the last line of the file won on both, so
    /// a Mac's app took the phone's name.
    /// </summary>
    [Fact]
    public void ANameForEachSystem_IsTheOneItsManifestTakes()
    {
        const string body = """
            if (OperatingSystem.IsMacOS()) builder.Bundle.Key("CFBundleDisplayName", "Acme for Mac").UrlScheme("acme-mac");
            else builder.Bundle.Key("CFBundleDisplayName", "Acme").UrlScheme("acme");
            """;

        foreach (var (platform, own, other) in new[]
                 { (IPhone, "\"Acme\"", "Acme for Mac"), (Android, "\"Acme\"", "Acme for Mac"), (null, "\"Acme for Mac\"", "\"Acme\"") })
        {
            var declared = Run(body, platform).Declared;
            declared.Should().Contain(own).And.NotContain(other);
            declared.Contains("\"acme-mac\"").Should().Be(platform is null);
        }
    }

    /// <summary>
    /// A desktop's build is one for a Mac and for Windows, whose shell registers the schemes it finds in it: a line for
    /// either is in it, and in no phone's.
    /// </summary>
    [Theory]
    [InlineData("if (OperatingSystem.IsWindows()) SCHEME", true)]
    [InlineData("if (!OperatingSystem.IsMacOS()) SCHEME", true)]
    [InlineData("if (OperatingSystem.IsMacOS()) SCHEME", true)]
    [InlineData("if (OperatingSystem.IsAndroid()) SCHEME", false)]
    public void ASchemeForWindows_IsInTheDesktopsBuild(string body, bool onADesktop) =>
        Run(body.Replace("SCHEME", "builder.Bundle.UrlScheme(\"acme\");"), platform: null)
            .Declared.Contains("\"acme\"").Should().Be(onADesktop);

    /// <summary>A value only the other system's line builds at run time is no mistake of this system's manifest.</summary>
    [Fact]
    public void AValueBuiltAtRunTime_IsRefusedWhereTheLineRuns()
    {
        const string body = "if (OperatingSystem.IsMacOS()) builder.Bundle.Copyright(args[0]);";

        Run(body).Diagnostics.Should().BeEmpty();
        Run(body, platform: null).Diagnostics.Should().ContainSingle().Which.Id.Should().Be("EQ3005");
    }
}
