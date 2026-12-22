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
        app.Assembly.GetAttributes()
            .Where(attribute => attribute.AttributeClass!.Name == "UsesPermissionAttribute")
            .Select(attribute => attribute.ConstructorArguments.Single().Value)
            .Should().BeEquivalentTo(permissions.Select(permission => "android.permission." + permission));
    }

    [Theory]
    [InlineData("UseCamera(\"\")")]
    [InlineData("Use(DeviceCapability.Camera, \"\")")]
    [InlineData("UseCamera(System.Environment.MachineName)")]
    [InlineData("Use(DeviceCapability.NetworkStatus, System.Environment.MachineName)")]
    public void AReasonThatIsNotThere_IsRefused(string call) =>
        Built($"builder.Capabilities.{call};").Diagnostics.Should().ContainSingle().Which.Id.Should().Be("EQ3003");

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
