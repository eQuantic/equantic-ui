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
    [InlineData("")]
    [InlineData("  ")]
    public void AHeadingWithNothingToSay_IsNoHeading_OnEitherTarget(string title)
    {
        VisualNode Build() => new AppBar(title, leading: new IconButton(new Icon(Icons.ChevronLeft), "Back"));

        var stops = Photon(Build()).Semantics();
        stops.Select(stop => (stop.Role, stop.Label, stop.HeadingLevel)).Should().Equal((SemanticRole.Button, "Back", 0));

        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name, stop.HeadingLevel)).Should().Equal((SemanticRole.Button, "Back", 0));
        web.Html.Should().NotContain("<h1", "an empty h1 is a heading a reader lands on and hears nothing from (#2060)")
            .And.NotContain("role=\"heading\"");
    }

    [Fact]
    public void AHeadingOfControlsAlone_IsNoHeading_AndTheControlKeepsItsName()
    {
        var presses = 0;
        VisualNode Build() => new MergeSemantics(
            Line(new Button("Choose an account", Variant.Ghost, onPressed: () => presses++)), headingLevel: 1);

        var stop = Photon(Build()).Semantics().Should().ContainSingle().Subject;
        (stop.Role, stop.Label, stop.HeadingLevel).Should().Be((SemanticRole.Button, "Choose an account", 0));

        using var web = Web(Build());
        var heard = web.Semantics.Should().ContainSingle().Subject;
        (heard.Role, heard.Name, heard.HeadingLevel).Should().Be((SemanticRole.Button, "Choose an account", 0));
        web.Html.Should().NotContain("role=\"heading\"",
            "a heading nothing names takes the button's words for its name, which Photon leaves out").And.NotContain("aria-level");
        web.Tap(SemanticRole.Button, "Choose an account");
        presses.Should().Be(1);
    }

    [Fact]
    public void ATitleThatIsALink_IsAHeadingNamedByItsWords_AndTheLinkIsAStopAfterIt()
    {
        VisualNode Build() => new AppBar(new Text("", spans: [new TextRun("Acme") { Destination = "/home" }]));

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.Label, stop.HeadingLevel)).Should()
            .Equal((SemanticRole.StaticText, "Acme", 1), (SemanticRole.Link, "Acme", 0));

        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name, stop.HeadingLevel)).Should()
            .Equal((SemanticRole.StaticText, "Acme", 1), (SemanticRole.Link, "Acme", 0));
        web.Html.Should().Contain("<h1", "a text with a link in it is phrasing content")
            .And.NotContain("aria-hidden=\"true\"", "a hidden text would hide its link from a reader a keyboard still takes to it");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATitleItsAuthorNamedOverAControl_IsAHeadingByThatName_OnBothTargets(bool grouped)
    {
        VisualNode Logo() => new Link("/", new Image("logo.png", 96, 24));
        VisualNode Build() => new AppBar(grouped ? new Group(Logo()) { Label = "Acme" } : new Semantics(Logo()) { Label = "Acme" });

        var heading = Photon(Build()).Semantics()[0];
        (heading.Role, heading.Label, heading.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme", 1));

        using var web = Web(Build());
        var heard = web.Semantics[0];
        (heard.Role, heard.Name, heard.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme", 1));
        web.Semantics.Should().ContainSingle(stop => stop.HeadingLevel > 0);
        web.Html.Should().NotContain("aria-hidden=\"true\"", "a hidden part would hide the link a keyboard still reaches");
    }

    [Fact]
    public void AGroupItsAuthorNamed_IsAHeadingByThatName_WithNoControlInIt()
    {
        VisualNode Build() => new AppBar(new Group(new Image("logo.png", 96, 24)) { Label = "Acme" });

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.Label, stop.HeadingLevel)).Should()
            .Equal((SemanticRole.StaticText, "Acme", 1));
        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name, stop.HeadingLevel)).Should()
            .Equal(new[] { (SemanticRole.StaticText, "Acme", 1) }, "the group is the heading's name and no stop beside it");
    }

    [Fact]
    public void ALinkItsAuthorNamed_IsAHeadingByThatName_AroundAMergeThatHoldsIt()
    {
        VisualNode Build() => new MergeSemantics(new MergeSemantics(
            new Semantics(new Link("/", new Image("logo.png", 96, 24))) { Label = "Acme" }), headingLevel: 1);

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.Label, stop.HeadingLevel)).Should()
            .Equal((SemanticRole.StaticText, "Acme", 1));
        using var web = Web(Build());
        var heard = web.Semantics[0];
        (heard.Role, heard.Name, heard.HeadingLevel).Should().Be((SemanticRole.StaticText, "Acme", 1));
    }

    [Fact]
    public void APictureNamedWithSpaces_IsNoHeading_OnEitherTarget()
    {
        VisualNode Build() => new AppBar(new Image("logo.png", 96, 24, label: "  "), leading: new IconButton(new Icon(Icons.ChevronLeft), "Back"));

        Photon(Build()).Semantics().Should().OnlyContain(stop => stop.HeadingLevel == 0);
        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name, stop.HeadingLevel)).Should()
            .Equal(new[] { (SemanticRole.Button, "Back", 0) }, "a picture with no name to give is no stop to land on either");
        web.Html.Should().NotContain("<h1").And.NotContain("role=\"heading\"");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatAnInnerMergeMadeAControlOf_NamesNoHeadingAroundIt(bool grouped)
    {
        // A named group over a button, and a text that is a link after one: neither bears a mark of the inner merge.
        VisualNode Inner() => grouped
            ? new Group(new Button("Choose")) { Label = "Acme" }
            : Line(new Button("Choose"), new Text("", spans: [new TextRun("Acme") { Destination = "/home" }]));
        VisualNode Build() => new MergeSemantics(new MergeSemantics(Inner()), headingLevel: 1);

        Photon(Build()).Semantics().Should().OnlyContain(stop => stop.HeadingLevel == 0);
        using var web = Web(Build());
        web.Semantics.Should().NotBeEmpty().And.OnlyContain(stop => stop.HeadingLevel == 0);
        web.Html.Should().NotContain("role=\"heading\"");
    }

    [Fact]
    public void ALinkedTextAnInnerMergeTook_NamesNoHeadingAroundIt()
    {
        VisualNode Build() => new MergeSemantics(new MergeSemantics(new Text("",
            spans: [new TextRun("Welcome to "), new TextRun("Acme") { Destination = "/home" }])), headingLevel: 1);

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.HeadingLevel)).Should().Equal((SemanticRole.Link, 0));

        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name, stop.HeadingLevel)).Should()
            .Equal((SemanticRole.Link, "Welcome to Acme", 0));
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
