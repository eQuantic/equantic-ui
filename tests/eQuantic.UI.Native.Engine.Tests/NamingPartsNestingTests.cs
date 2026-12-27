using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A part inside a part is read once, as words of the outer one, on every target (#1916): the web's lowering here,
/// Photon's semantics here, and the browser's lowering in <c>naming-parts.spec.ts</c>. Each part waiting on its own
/// read the inner words twice, "Rename Rename file", on both targets alike, so a parity case could not see it.
/// </summary>
public class NamingPartsNestingTests
{
    private static VisualNode FieldNamedByAPartInsideAPart()
    {
        var title = new Row(gap: 8);
        title.Add(new LabelPart(new Text("Rename", TypeRole.Label)));
        title.Add(new Text("file", TypeRole.Label));
        var column = new Column(gap: 8);
        column.Add(new LabelPart(title));
        column.Add(new TextEntry("", _ => { }));
        return column;
    }

    [Fact]
    public void TheWeb_ReadsAPartInsideAPartOnce()
    {
        using var tester = new ComponentTester(PhotonTheme.Instance);
        tester.Pump(FieldNamedByAPartInsideAPart());
        tester.Semantics.Where(stop => stop.Role == SemanticRole.TextField).Select(stop => stop.Name)
            .Should().Equal("Rename file");
    }

    [Fact]
    public void Photon_ReadsAPartInsideAPartOnce()
    {
        var host = new PhotonHost(FieldNamedByAPartInsideAPart(), PhotonTheme.Instance, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Where(stop => stop.Role == SemanticRole.TextField).Select(stop => stop.Label)
            .Should().Equal("Rename file");
    }
}
