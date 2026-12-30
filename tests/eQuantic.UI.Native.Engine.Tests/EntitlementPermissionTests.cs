using eQuantic.UI.Native.Generators;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An app that declares its connections has the permission Android asks for them (#3342).
/// <para>
/// <c>RequireNetworkClient()</c> was a key of the Mac's signature and nothing on Android, which refuses every connection
/// of an app with no <c>INTERNET</c>. .NET for Android adds the permission to a debuggable package by itself, so the
/// app worked until the package that ships. <c>scripts/check-android-app.sh</c> reads that package.
/// </para>
/// </summary>
public sealed class EntitlementPermissionTests
{
    /// <summary>The part of .NET for Android the generator asks for, so an Android app's output is read on any machine.</summary>
    private const string Android = """
        namespace Android.App
        {
            public sealed class ActivityAttribute : System.Attribute { }

            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class UsesPermissionAttribute(string name) : System.Attribute { public string Name { get; } = name; }
        }
        """;

    private const string Internet = "android.permission.INTERNET";
    private const string NetworkClient = "com.apple.security.network.client";

    [Theory]
    [InlineData("RequireNetworkClient()")]
    [InlineData("Require(PhotonEntitlements.NetworkClient)")]
    [InlineData("Require(\"com.apple.security.network.client\")")]
    [InlineData("RequireAppSandbox().RequireNetworkClient()")]
    [InlineData("RequireNetworkClient().Require(PhotonEntitlements.NetworkClient)")]
    public void AnAppThatDeclaresItsConnections_AsksAndroidForThem(string call)
    {
        var (app, diagnostics) = Built($"builder.Entitlements.{call};");

        diagnostics.Should().BeEmpty();
        Said(app, "UsesPermissionAttribute").Should().Equal(Internet);
        Said(app, "PhotonEntitlementAttribute").Should().Contain(NetworkClient, "the declaration is one, and a Mac's signature reads it");
    }

    /// <summary>A store shows what an app asks for, so an app is given nothing it did not declare.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("builder.Entitlements.RequireAppSandbox().RequireUserSelectedFiles().RequireJit();")]
    [InlineData("builder.Entitlements.Require(\"com.apple.security.network.server\");")]
    public void AnAppThatDoesNot_AsksForNothing(string body) =>
        Said(Built(body).App, "UsesPermissionAttribute").Should().BeEmpty();

    /// <summary>Beside a capability's permission, each once: the two are written by one hand, in two files.</summary>
    [Fact]
    public void ItStandsBesideWhatACapabilityAsks() =>
        Said(Built("builder.Capabilities.UseNetworkStatus(); builder.Entitlements.RequireNetworkClient();").App, "UsesPermissionAttribute")
            .Should().BeEquivalentTo(Internet, "android.permission.ACCESS_NETWORK_STATE");

    /// <summary>A line .NET's own guard keeps off Android never runs there, so it asks for nothing there.</summary>
    [Theory]
    [InlineData("if (OperatingSystem.IsMacOS()) ASKED", false)]
    [InlineData("if (!OperatingSystem.IsAndroid()) ASKED", false)]
    [InlineData("if (OperatingSystem.IsAndroid()) { } else ASKED", false)]
    [InlineData("if (OperatingSystem.IsAndroid()) ASKED", true)]
    [InlineData("if (OperatingSystem.IsMacOS()) { } else ASKED", true)]
    [InlineData("if (args.Length > 0) ASKED", true)]
    public void DotNetsOwnGuard_SaysWhetherAndroidIsAsked(string body, bool asked)
    {
        var (app, diagnostics) = Built(body.Replace("ASKED", "builder.Entitlements.RequireNetworkClient();"));

        diagnostics.Should().BeEmpty();
        Said(app, "UsesPermissionAttribute").Should().Equal(asked ? [Internet] : []);
    }

    /// <summary>The Mac's signature reads the declaration as it did, guarded or not.</summary>
    [Theory]
    [InlineData("builder.Entitlements.RequireNetworkClient();")]
    [InlineData("if (System.OperatingSystem.IsMacOS()) builder.Entitlements.RequireNetworkClient();")]
    public void AMacIsAsItWas(string body)
    {
        var (app, diagnostics) = Built(body, platform: null);

        diagnostics.Should().BeEmpty();
        Said(app, "PhotonEntitlementAttribute").Should().Equal(NetworkClient);
    }

    private static IEnumerable<string> Said(Compilation app, string attributeName) => app.Assembly.GetAttributes()
        .Where(attribute => attribute.AttributeClass!.Name == attributeName)
        .Select(attribute => (string)attribute.ConstructorArguments.Single().Value!);

    private static (Compilation App, IReadOnlyList<Diagnostic> Diagnostics) Built(string body, string? platform = Android)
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
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(PhotonApplication).Assembly.Location));
        // EQX0001 suppressed, as eQuantic.UI.Sdk.Native suppresses it for an app that chose the native track.
        CSharpGeneratorDriver.Create(new PhotonProgramGenerator()).RunGeneratorsAndUpdateCompilation(
            CSharpCompilation.Create("App", trees, references,
                new CSharpCompilationOptions(OutputKind.ConsoleApplication)
                    .WithSpecificDiagnosticOptions([new("EQX0001", ReportDiagnostic.Suppress)])),
            out var app, out var diagnostics);
        return (app, diagnostics);
    }
}
