using System.Xml.Linq;
using FluentAssertions;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An app's own components have factories on every target (#2744). The generator that writes them was in the assembly
/// the web SDK hands an app and in no other, so a file a web app and a Photon one both compile read
/// <c>Card(…)</c> in one and had to say <c>new Card(…)</c> in the other. The generators are files of
/// <c>src/Shared</c> now, linked into both assemblies, and each SDK carries its own copy of the targets that hand them
/// what they read. A copy drifts the day one side changes, so it is compared here, element for element, comments aside.
/// </summary>
public class TheAppsOwnSurfaceOnBothSdksTests
{
    private static readonly string[] Sdks = ["eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native"];

    /// <summary>The two that take out a generated file its generator stopped writing (#253), and the one that names the
    /// referenced projects (#818, #1803).</summary>
    [Theory]
    [InlineData("_EqMarkCompileStart")]
    [InlineData("_EqPruneStaleGeneratedFiles")]
    [InlineData("_EqFactoryReferences")]
    public void WhatHandsTheGeneratorItsInput_IsTheSameTargetInBoth(string name)
    {
        var (web, native) = (Comparable(Target(Shipped(Sdks[0]), name)), Comparable(Target(Shipped(Sdks[1]), name)));

        XNode.DeepEquals(web, native).Should().BeTrue(
            $"{name} is the web SDK's own target in the native SDK:\nweb:\n{web}\nnative:\n{native}");
    }

    /// <summary>
    /// The switch leaves out the factories and nothing else: the generator reads it, since the assembly it is in writes
    /// more for an app, on the web the values a page hydrates and on Photon the app's own entry point. And what the
    /// compiler generates is on disk whatever the switch says, for eqc and for the visual editor.
    /// </summary>
    [Theory]
    [InlineData("eQuantic.UI.Sdk")]
    [InlineData("eQuantic.UI.Sdk.Native")]
    public void TheSwitch_ReachesTheGenerator_AndLeavesNoAnalyzerOut(string sdk)
    {
        var props = XDocument.Load(Path.Combine(RepoRoot(), "src", sdk, "Sdk", "Sdk.props"));

        props.Descendants("CompilerVisibleProperty").Select(property => (string?)property.Attribute("Include"))
            .Should().Contain("EqGenerateFactorySurface");
        props.Descendants().Attributes("Condition").Select(condition => condition.Value)
            .Should().NotContain(condition => condition.Contains("EqGenerateFactorySurface"));
        props.Descendants("EmitCompilerGeneratedFiles").Should().ContainSingle()
            .Which.AncestorsAndSelf().Attributes("Condition").Should().BeEmpty();
    }

    /// <summary>A copy of <paramref name="element"/> with no comment in it, since only the web SDK explains each step.</summary>
    private static XElement Comparable(XElement element)
    {
        var copy = new XElement(element);
        copy.DescendantNodes().OfType<XComment>().ToList().ForEach(comment => comment.Remove());
        return XElement.Parse(copy.ToString(SaveOptions.DisableFormatting), LoadOptions.None);
    }
}
