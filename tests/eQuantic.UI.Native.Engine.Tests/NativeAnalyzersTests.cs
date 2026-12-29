using System.Reflection;
using eQuantic.UI.Native.Generators;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The native SDK's generator hands a Photon app the analyzers the web SDK's hands a web app, for the
/// pitfalls a Photon app meets the same way (#1776): a component refuses a value its
/// parameter does not allow when it is built (EQ3106), a static keeps the language it was first read in (EQ3107), and a theme's record that cannot
/// cross to a browser is refused although Photon never sends it, so a record written for one target works on the other
/// (EQ3108), and an image from a constant address refuses where it is built when a side is left out (EQ3109). The files are linked
/// into both generators; this reads what the native one ships, so an unlinked file fails here.
/// </summary>
public class NativeAnalyzersTests
{
    [Fact]
    public void TheNativeGenerator_ShipsTheAnalyzersAPhotonAppNeeds()
    {
        var shipped = typeof(PhotonProgramGenerator).Assembly.GetTypes()
            .Where(type => type.GetCustomAttribute<DiagnosticAnalyzerAttribute>() is not null)
            .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!)
            .SelectMany(analyzer => analyzer.SupportedDiagnostics)
            .Select(descriptor => descriptor.Id);

        shipped.Should().Contain(["EQ3106", "EQ3107", "EQ3108", "EQ3109"]);
    }
}
