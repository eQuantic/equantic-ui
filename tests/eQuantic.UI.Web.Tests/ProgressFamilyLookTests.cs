using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The progress family drawn from its slot on the web (#2999): the loops take the theme's duration and curve and keep the
/// classes Reduce Motion stills, and Material's track is over what remains. The Photon half, which measures the boxes, is
/// <c>ProgressFamilyLookTests</c> of the engine's tests.
/// </summary>
public class ProgressFamilyLookTests
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;
    private static readonly MaterialTheme Material = MaterialTheme.Instance;

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static string Style(HtmlNode element) => element.Attributes.TryGetValue("style", out var style) ? style! : "";

    private static HtmlNode Loop(VisualNode node, IAppTheme theme) =>
        Walk(WebRealizer.Lower(node, theme).Render())
            .Single(element => element.Attributes.TryGetValue("class", out var classes) && classes!.StartsWith("eq-loop", StringComparison.Ordinal));

    [Fact]
    public void TheSweepAndTheShimmerTakeTheThemesMotion_AndStayStilledByReduceMotion()
    {
        var slower = Photon.With(progress: new ProgressTheme
        {
            Sweep = new MotionSpec(2000, Curve.Standard),
            Shimmer = new MotionSpec(900, Curve.Decelerate),
        });
        var skeleton = new Skeleton(SkeletonShape.Block, 200, 40);

        Loop(new ProgressBar(), Photon).Attributes["style"].Should().Contain("eq-slide-x 1200ms linear infinite");
        Loop(new ProgressBar(), Material).Attributes["style"].Should()
            .Contain("eq-slide-x 1750ms cubic-bezier(0.3, 0, 0.8, 0.15) infinite");
        Loop(new ProgressBar(), slower).Attributes["style"].Should()
            .Contain("eq-slide-x 2000ms cubic-bezier(0.2, 0, 0, 1) infinite");
        Loop(new ProgressBar(), slower).Attributes["class"].Should().Be("eq-loop", "Reduce Motion rests it where it starts");

        Loop(skeleton, Photon).Attributes["style"].Should().Contain("eq-slide-x 1400ms linear infinite");
        var shimmer = Loop(skeleton, slower);
        shimmer.Attributes["style"].Should().Contain("eq-slide-x 900ms cubic-bezier(");
        shimmer.Attributes["class"].Should().Be("eq-loop eq-loop-rest-hidden", "Reduce Motion hides the glint");
        Style(WebRealizer.Lower(skeleton, slower).Render()).Should().Contain($"background-color: {TokenCss.Value(Photon.SurfaceSubtle)}",
            "and the placeholder under it is whole");
    }

    [Fact]
    public void MaterialsTrackIsOverWhatRemains_AndPhotonsUnderTheWholeBar()
    {
        var track = $"background-color: {TokenCss.Value(Material.Colors(Variant.Secondary).Subtle)}";

        var material = Walk(WebRealizer.Lower(new ProgressBar(0.4f), Material).Render()).ToList();
        var row = material.Single(element => Style(element).Contains("gap: 4px", StringComparison.Ordinal));
        Style(row).Should().NotContain("background-color");
        var remaining = material.Single(element => Style(element).Contains("flex: 600 1 0%", StringComparison.Ordinal));
        Style(remaining.Children.Single()).Should().Contain(track);

        var photon = WebRealizer.Lower(new ProgressBar(0.4f), Photon).Render().Children[0];
        photon.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Photon.SurfaceSubtle)}");
        photon.Children.Should().HaveCount(2, "the indicator and the spacer, and no stop");
        photon.Children[1].Attributes["style"].Should().NotContain("background-color");
    }

    [Fact]
    public void TheBridgeWritesAMotionAsItsRoleDoes()
    {
        ThemeBridge.SlotJson(new ProgressTheme { Sweep = new MotionSpec(1750, new Curve(0.3f, 0f, 0.8f, 0.15f)) })
            .Should().Be("{\"sweep\":[1750,0.3,0,0.8,0.15]}");
    }
}
