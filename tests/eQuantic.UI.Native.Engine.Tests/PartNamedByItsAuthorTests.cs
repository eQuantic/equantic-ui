using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A PART NAMED BY ITS AUTHOR (#1935): <see cref="Semantics"/>, read on Photon through <see cref="PhotonHost.Semantics"/>
/// and on the web through <see cref="ComponentTester"/>, which reads the markup the server writes. A composite with no
/// words of its own, a glyph and a decoration a builder draws, is one stop, a picture named by the label, and nothing it
/// draws is heard besides; an empty label names nothing.
/// </summary>
public class PartNamedByItsAuthorTests
{
    private const float Width = 800f;
    private const float Height = 600f;
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    [Fact]
    public void AGlyphAndADecoration_AreOnePictureNamedByTheLabel_OnBothTargets()
    {
        VisualNode Build() => Line(
            new Semantics(Line(new Icon(Icons.Mail, IconSize.Sm), Dot())) { Label = "Home" },
            new Text("Shown", TypeRole.BodyM));

        var photon = Photon(Build()).Semantics();
        photon.Select(stop => (stop.Role, stop.Label)).Should().Equal(
            (SemanticRole.Image, "Home"), (SemanticRole.StaticText, "Shown"));
        // The box a reader outlines is the whole part it hears, the glyph and the dot beside it.
        photon[0].Bounds.Width.Should().BeGreaterThan(IconSize.Sm + 4, "the stop has the part's bounds");

        using var web = Web(Build());
        web.Html.Should().MatchRegex("role=\"img\"[^>]*aria-label=\"Home\"",
            "the web names the part on a host whose role takes the name, never on a generic element");
        web.Semantics.Select(stop => (stop.Role, stop.Name)).Should().Equal(
            (SemanticRole.Image, "Home"), (SemanticRole.StaticText, "Shown"));
    }

    [Fact]
    public void WhatThePartDraws_IsNotHeardBesidesItsName()
    {
        VisualNode Build() => new Semantics(Line(
            new Text("★★★★☆", TypeRole.BodyM), new Icon(Icons.Info, IconSize.Sm, label: "More"))) { Label = "Four of five" };

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.Label)).Should().Equal(
            (SemanticRole.Image, "Four of five"));

        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name)).Should().Equal(new[] { (SemanticRole.Image, "Four of five") },
            "an img's children are presentational, so the stars and the labelled icon inside are no stops");
    }

    [Fact]
    public void AnEmptyLabel_NamesNothing_AndThePartReadsAsItsChild()
    {
        VisualNode Build() => new Semantics(Line(new Text("Draft", TypeRole.BodyM)));

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.Label)).Should().Equal(
            (SemanticRole.StaticText, "Draft"));

        using var web = Web(Build());
        web.Html.Should().NotContain("role=\"img\"", "a part with no name bears no role");
        web.Semantics.Select(stop => (stop.Role, stop.Name)).Should().Equal((SemanticRole.StaticText, "Draft"));
    }

    [Fact]
    public void InsideAMerge_ThePartIsOneOfTheWordsTheMergeJoins()
    {
        VisualNode Build() => new MergeSemantics(Line(
            new Semantics(Line(new Icon(Icons.Warning, IconSize.Sm), Dot())) { Label = "Warning" },
            new Text("Disk almost full", TypeRole.BodyM)));

        Photon(Build()).Semantics().Select(stop => (stop.Role, stop.Label)).Should().Equal(
            (SemanticRole.Group, "Warning Disk almost full"));

        using var web = Web(Build());
        web.Semantics.Select(stop => (stop.Role, stop.Name)).Should().Equal(
            (SemanticRole.Group, "Warning Disk almost full"));
    }

    /// <summary>A decoration that says nothing: a small filled box.</summary>
    private static Box Dot() => new(new BoxStyle { Width = 8, Height = 8, Background = Theme.TextPrimary });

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
