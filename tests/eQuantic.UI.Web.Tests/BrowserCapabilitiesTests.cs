using System.Runtime.CompilerServices;
using eQuantic.UI.Code;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The runtime says what a browser can do as a list of names (<c>CAPABILITIES</c>, #2340), and a name is what a page asks by:
/// one that no interface of the SDK carries would answer nobody, and nothing at run time would say so.
/// </summary>
public class BrowserCapabilitiesTests
{
    private static string Src([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "src"));

    private static readonly IReadOnlyList<BrowserCapability> Capabilities = RuntimeTwins.BrowserCapabilities(Src());

    [Fact]
    public void EachIsAnInterfaceOfTheSdk()
    {
        // The vocabulary's, and the code engine's, whose server is a capability of its own (#2937).
        var interfaces = new[] { typeof(ICamera).Assembly, typeof(ICodeServer).Assembly }
            .SelectMany(assembly => assembly.GetExportedTypes()).Where(type => type.IsInterface).Select(type => type.Name).ToHashSet();

        Capabilities.Should().NotBeEmpty();
        Capabilities.Select(capability => capability.Interface).Should().OnlyHaveUniqueItems().And.BeSubsetOf(interfaces);
    }

    /// <summary>The interfaces of the devices' folder that no browser answers, each with why. A capability added to the SDK is
    /// answered here or named here, so a page never meets an absence nobody decided.</summary>
    [Fact]
    public void AnInterfaceNoBrowserAnswers_SaysWhy()
    {
        var unanswered = new Dictionary<string, string>
        {
            ["ICameraSession"] = "what ICamera hands back, never asked for by itself",
            ["IDeepLinks"] = "a link opens the page it names, through the router",
            ["IFileDialogs"] = "a desktop's own open and save panels: a browser picks through IFilePicker and saves through IFileSaver",
            ["ISecretStore"] = "a browser has no vault, and any script of the origin reads what it does have",
            ["IUrlLauncher"] = "a link in a page is an anchor the browser already opens",
            ["IWorkspace"] = "a file handed to the system: a page has no path to hand",
        };
        var devices = Directory.GetFiles(Path.Combine(Src(), "eQuantic.UI.Primitives", "Devices"), "I*.cs")
            .Select(Path.GetFileNameWithoutExtension).Append("ICameraSession")
            .Where(name => typeof(ICamera).Assembly.GetType($"eQuantic.UI.Primitives.{name}") is { IsInterface: true });

        devices.Except(Capabilities.Select(capability => capability.Interface)).Should().BeEquivalentTo(unanswered.Keys);
    }
}
