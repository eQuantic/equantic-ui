using eQuantic.UI.Build;
using eQuantic.UI.Native.Generators;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A capability declared on the builder is a permission in Android's manifest, whichever way the call is written (#2689).
/// <para>
/// <c>UseNetworkStatus()</c> takes no reason, since nobody is ever shown one. The generator knew a declaration by its
/// count of arguments, so it wrote nothing for that call, and the builder refused the empty reason the method hands on:
/// an app that declared it stopped as it started, and one that did not was refused the network's state by Android.
/// </para>
/// </summary>
public sealed class CapabilityPermissionTests : IDisposable
{
    /// <summary>The part of .NET for Android the generator asks for, so an Android app's output is read on any machine.</summary>
    private const string Android = """
        namespace Android.App
        {
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class UsesPermissionAttribute(string name) : System.Attribute { public string Name { get; } = name; }
        }
        """;

    private readonly string _dir = Directory.CreateTempSubdirectory("eq-capability-permission-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Theory]
    [InlineData("UseNetworkStatus()", "ACCESS_NETWORK_STATE")]
    [InlineData("Use(DeviceCapability.NetworkStatus, \"\")", "ACCESS_NETWORK_STATE")]
    [InlineData("Use(DeviceCapability.NetworkStatus, \"Says when you are offline.\")", "ACCESS_NETWORK_STATE")]
    [InlineData("UseCamera(\"Reads the code on your card.\")", "CAMERA")]
    [InlineData("Use(DeviceCapability.Camera, \"Reads the code on your card.\")", "CAMERA")]
    [InlineData("Use(reason: \"Reads the code on your card.\", capability: DeviceCapability.Camera)", "CAMERA")]
    [InlineData("UseBiometrics(\"Confirms a transfer.\").UseNetworkStatus()", "USE_BIOMETRIC", "ACCESS_NETWORK_STATE")]
    public void WhatTheAppDeclares_IsAskedOfAndroid(string call, params string[] permissions)
    {
        var (app, diagnostics) = Built($"builder.Capabilities.{call};");

        diagnostics.Should().BeEmpty();
        Permissions(app).Should().BeEquivalentTo(permissions.Select(permission => "android.permission." + permission));
    }

    /// <summary>
    /// A constant of the app's names the capability as its member does (#2708). The generator knew the member's spelling
    /// alone, so the declaration was dropped without a word.
    /// </summary>
    [Fact]
    public void ACapabilityHeldInAConstant_IsAskedOfAndroid()
    {
        var (app, diagnostics) = Built("""
            const DeviceCapability reader = DeviceCapability.Biometrics;
            const string why = "Confirms a transfer.";
            builder.Capabilities.Use(reader, why);
            """);

        diagnostics.Should().BeEmpty();
        Permissions(app).Should().Equal("android.permission.USE_BIOMETRIC");
    }

    [Theory]
    [InlineData("UseCamera(\"\")", "The reason for Camera is blank")]
    [InlineData("UseCamera(\" \")", "The reason for Camera is blank")]
    [InlineData("Use(DeviceCapability.Camera, \"\")", "The reason for Camera is blank")]
    [InlineData("UseCamera(System.Environment.MachineName)", "The reason for Camera is built at run time")]
    [InlineData("Use(DeviceCapability.NetworkStatus, System.Environment.MachineName)", "The reason for NetworkStatus is built at run time")]
    [InlineData("Use((DeviceCapability)args.Length, \"Reads the code on your card.\")", "The capability asked for here is chosen at run time")]
    public void WhatTheManifestCannotSay_IsRefused(string call, string why)
    {
        var refused = Built($"builder.Capabilities.{call};").Diagnostics.Should().ContainSingle().Which;

        refused.Id.Should().Be("EQ3003");
        refused.GetMessage().Should().StartWith(why);
    }

    /// <summary>What the build lets through starts: the builder asks for a reason as the generator does.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void TheBuilder_RefusesTheReasonsTheBuildRefuses(string reason) =>
        new PhotonCapabilitiesBuilder().Invoking(capabilities => capabilities.UseCamera(reason)).Should().Throw<ArgumentException>();

    [Fact]
    public void TheNetworksState_IsNoKeyOfApples()
    {
        var (app, _) = Built("builder.Capabilities.UseNetworkStatus();");
        var assembly = Path.Combine(_dir, "App.dll");
        app.Emit(assembly).Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        CapabilityManifest.Read(assembly).Should().Equal(("NetworkStatus", ""));
        CapabilityManifest.Write(assembly, Path.Combine(_dir, "Capabilities.plist")).Should().BeFalse();
    }

    [Fact]
    public void AnAppThatDeclaresTheNetworksState_Starts()
    {
        var capabilities = new PhotonCapabilitiesBuilder().UseNetworkStatus();

        capabilities.Declared.Should().ContainKey(DeviceCapability.NetworkStatus);
    }

    private static IEnumerable<string> Permissions(Compilation app) => app.Assembly.GetAttributes()
        .Where(attribute => attribute.AttributeClass!.Name == "UsesPermissionAttribute")
        .Select(attribute => (string)attribute.ConstructorArguments.Single().Value!);

    private static (Compilation App, IReadOnlyList<Diagnostic> Diagnostics) Built(string body)
    {
        var program = $$"""
            using eQuantic.UI.Native.Hosting;
            using eQuantic.UI.Primitives;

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
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(PhotonApplication).Assembly.Location));
        // EQX0001 suppressed, as eQuantic.UI.Sdk.Native suppresses it for an app that chose the native track.
        CSharpGeneratorDriver.Create(new PhotonProgramGenerator()).RunGeneratorsAndUpdateCompilation(
            CSharpCompilation.Create("App", [CSharpSyntaxTree.ParseText(program, path: "Program.cs"),
                CSharpSyntaxTree.ParseText(Android, path: "Android.cs")], references,
                new CSharpCompilationOptions(OutputKind.ConsoleApplication)
                    .WithSpecificDiagnosticOptions([new("EQX0001", ReportDiagnostic.Suppress)])),
            out var app, out var diagnostics);
        return (app, diagnostics);
    }
}
