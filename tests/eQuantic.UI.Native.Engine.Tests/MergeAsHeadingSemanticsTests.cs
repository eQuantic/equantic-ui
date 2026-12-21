using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A MERGED SUBTREE CAN BE ONE HEADING (#1611): <see cref="MergeSemantics"/> with a <c>headingLevel</c>, read on
/// Photon through <see cref="PhotonHost.Semantics"/> and on the web through <see cref="ComponentTester"/>. The
/// heading is a node around the content, never a property of a <see cref="Text"/> inside it, so what it holds can
/// be one text, two, a picture or a row with a button: one heading named by what it says, and a control inside
/// stays a control after it. On the web the host is an <c>h{level}</c> when everything inside is phrasing content
/// and a <c>div</c> with <c>role="heading"</c> otherwise: the same heading and the same name.
/// </summary>
public class MergeAsHeadingSemanticsTests
{
    private const float Width = 800f;
    private const float Height = 600f;
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    [Fact]
    public void TwoTexts_AreOneHeading_AnAriaHeadingOnTheWebBecauseARowIsNoPhrasing()
    {
        VisualNode Build() => new MergeSemantics(Line(new Text("Acme", TypeRole.Title), new Text("beta", TypeRole.Caption)), headingLevel: 1);

        var photon = Photon(Build()).Semantics().Should().ContainSingle().Subject;
        (photon.Role, photon.Label, photon.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme beta", 1));

        using var web = Web(Build());
        var heard = web.Semantics.Should().ContainSingle().Subject;
        (heard.Role, heard.Name, heard.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme beta", 1));
        web.Html.Should().Contain("role=\"heading\"").And.Contain("aria-level=\"1\"").And.NotContain("<h1",
            "a row lowers to a div, which a heading element cannot hold");
    }

    [Fact]
    public void AText_IsAnH1_AroundItsSpan()
    {
        VisualNode Build() => new MergeSemantics(new Text("Inbox", TypeRole.Title), headingLevel: 1);

        var photon = Photon(Build()).Semantics().Should().ContainSingle().Subject;
        (photon.Role, photon.Label, photon.HeadingLevel).Should().Be((SemanticRole.StaticText, "Inbox", 1));

        using var web = Web(Build());
        var heard = web.Semantics.Should().ContainSingle().Subject;
        (heard.Role, heard.Name, heard.HeadingLevel).Should().Be((SemanticRole.StaticText, "Inbox", 1));
        web.Html.Should().Contain("<h1").And.NotContain("role=\"heading\"", "a text is phrasing content: the host is the h1 itself");
    }

    [Fact]
    public void AnImageAlone_IsAHeadingNamedByItsLabel()
    {
        VisualNode Build() => new MergeSemantics(new Image("logo.png", 24, 24, label: "Acme"), headingLevel: 1);

        var photon = Photon(Build()).Semantics().Should().ContainSingle().Subject;
        (photon.Role, photon.Label, photon.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme", 1));

        using var web = Web(Build());
        var heard = web.Semantics.Should().ContainSingle().Subject;
        (heard.Role, heard.Name, heard.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme", 1));
        web.Html.Should().Contain("<h1", "an img is phrasing content");
    }

    [Fact]
    public void AControlInsideAHeading_StaysAControl_AfterTheHeading_AndPressingItPressesIt()
    {
        var presses = 0;
        VisualNode Build() => new MergeSemantics(
            Line(new Text("Inbox", TypeRole.Title), new IconButton(new Icon(Icons.Close), "Close", onPressed: () => presses++)), headingLevel: 2);

        var host = Photon(Build());
        host.Semantics().Select(stop => (stop.Role, stop.Label, stop.HeadingLevel)).Should().Equal(
            (SemanticRole.StaticText, "Inbox", 2), (SemanticRole.Button, "Close", 0));
        host.Activate(host.Semantics().Single(stop => stop.Role == SemanticRole.Button).Id).Should().BeTrue();
        presses.Should().Be(1);

        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name, stop.HeadingLevel)).Should().Equal(
            (SemanticRole.StaticText, "Inbox", 2), (SemanticRole.Button, "Close", 0));
        web.Tap(SemanticRole.Button, "Close");
        presses.Should().Be(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void ALevelOutsideTheSix_IsRefused(int level)
    {
        var refused = () => new MergeSemantics(new Text("x"), headingLevel: level);

        refused.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*1 to 6*");
    }

    [Fact]
    public void AMergeWithNoLevel_IsNoHeading()
    {
        new MergeSemantics(new Text("x")).HeadingLevel.Should().BeNull();
        new MergeSemantics(new Text("x"), 3).HeadingLevel.Should().Be(3);
    }

    private static PhotonHost Photon(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, Width, Height);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static ComponentTester Web(VisualNode root)
    {
        var tester = new ComponentTester(Theme, width: Width);
        tester.Pump(root);
        return tester;
    }

    private static Row Line(params VisualNode[] children)
    {
        var row = new Row(gap: 8);
        foreach (var child in children) row.Add(child);
        return row;
    }
}
