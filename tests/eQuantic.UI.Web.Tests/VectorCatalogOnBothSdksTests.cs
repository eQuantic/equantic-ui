using System.Xml.Linq;
using FluentAssertions;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The vector catalog has one definition, written twice (#1946): each SDK is a package of its own and
/// ships its own <c>Sdk.targets</c>, so the native SDK carries a copy of the web SDK's two targets and the
/// properties they read. A copy drifts the day one side changes and the other is forgotten, and an app
/// then draws an SVG on one target and fails on the other, the defect that left Photon with no catalog.
/// So the copy is compared here, element for element, comments aside, and the only difference allowed is
/// the moment: the native SDK runs no transpiler, so its catalog is written before the compile alone.
/// </summary>
public class VectorCatalogOnBothSdksTests
{
    private static readonly string[] Targets = ["_EqVectorInputs", "EqVectors"];

    [Fact]
    public void TheVectorCatalog_IsWrittenByTheSameTargetsOnBothSdks()
    {
        var web = Shipped("eQuantic.UI.Sdk");
        var native = Shipped("eQuantic.UI.Sdk.Native");

        foreach (var name in Targets)
        {
            var (ours, theirs) = (Comparable(Target(web, name)), Comparable(Target(native, name)));
            var (webMoment, nativeMoment) = ((string?)ours.Attribute("BeforeTargets"), (string?)theirs.Attribute("BeforeTargets"));
            if (webMoment is null)
            {
                nativeMoment.Should().BeNull($"{name} runs where the web SDK's runs, as another target's dependency");
            }
            else
            {
                webMoment.Split(';').Should().Contain("BeforeCompile");
                nativeMoment.Should().Be("BeforeCompile",
                    "the native SDK writes the catalog before the compile, and has no transpiler to write it before");
                ours.SetAttributeValue("BeforeTargets", null);
                theirs.SetAttributeValue("BeforeTargets", null);
            }
            XNode.DeepEquals(ours, theirs).Should().BeTrue(
                $"{name} is the web SDK's own target in the native SDK, or the two targets write different catalogs:\nweb:\n{ours}\nnative:\n{theirs}");
        }

        var (webProperties, nativeProperties) = (Properties(web), Properties(native));
        webProperties.Should().NotBeEmpty("the web SDK defines where the catalog is written and under which namespace");
        nativeProperties.Select(property => property.ToString()).Should().Equal(webProperties.Select(property => property.ToString()),
            "both SDKs write the catalog to the same file, under the same namespace, which a developer may set in either");
    }

    /// <summary>The definitions of the catalog's two properties, in the order the file writes them.</summary>
    private static List<XElement> Properties(XDocument shipped) =>
        shipped.Root!.Elements("PropertyGroup").Elements()
            .Where(property => property.Name.LocalName is "EqVectorsFile" or "_EqCatalogNamespace" or "EqVectorsNamespace")
            .Select(Comparable)
            .ToList();

    /// <summary>A copy of <paramref name="element"/> with no comment in it, since only the web SDK explains each choice.</summary>
    private static XElement Comparable(XElement element)
    {
        var copy = new XElement(element);
        copy.DescendantNodes().OfType<XComment>().ToList().ForEach(comment => comment.Remove());
        return XElement.Parse(copy.ToString(SaveOptions.DisableFormatting), LoadOptions.None);
    }
}
