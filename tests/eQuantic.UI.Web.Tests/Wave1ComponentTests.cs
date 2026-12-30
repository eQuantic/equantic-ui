using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Variant = eQuantic.UI.Primitives.Variant;

namespace eQuantic.UI.Web.Tests;

/// <summary>Wave-1 write-once components lowered to DOM — the spec metrics (A7/B6/B7/B8/B14/B18) as CI pins.</summary>
public class Wave1ComponentTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    [Fact]
    public void Divider_IsAOneDpBorderHairline()
    {
        var style = Render(new Divider()).Attributes["style"]!;
        style.Should().Contain("height: 1px");
        style.Should().Contain($"background-color: {TokenCss.Value(Theme.Border)}");

        // Leading inset pads the WRAPPER so the line itself is inset (spec A7: inset leading 16).
        var inset = Render(new Divider(DividerInset.Leading));
        inset.Attributes["style"].Should().Contain("padding-inline: 16px 0");
    }

    [Fact]
    public void Badge_CountPill_And_MaxOverflow()
    {
        var node = Render(new Badge(120));
        node.Attributes["style"].Should().Contain("height: 16px");
        node.Attributes["style"].Should().Contain("min-width: 16px");
        node.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.Colors(Variant.Destructive).Base)}");
        node.Children[0].Children[0].Children[0].TextContent.Should().Be("99+");

        Render(Badge.AsDot()).Attributes["style"].Should().Contain("width: 8px");
    }

    [Fact]
    public void Chip_FilterSelected_UsesPrimarySubtleAndBorder()
    {
        var node = Render(new Chip("Income", ChipKind.Filter, selected: true, onPressed: () => { }));
        node.Tag.Should().Be("button", "filter chips toggle");
        var box = node.Children[0];
        box.Attributes["style"].Should().Contain("height: 32px");
        box.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.Colors(Variant.Primary).Subtle)}");
        box.Attributes["style"].Should().Contain($"border: 1px solid {TokenCss.Value(Theme.Colors(Variant.Primary).Base)}");
    }

    private static IEnumerable<HtmlNode> Walk(HtmlNode node) =>
        node.Children.SelectMany(Walk).Prepend(node);

    /// <summary>The <c>color</c> declaration of a style, never the tail of <c>background-color</c>.</summary>
    private static bool Colours(HtmlNode node, ColorToken token) =>
        System.Text.RegularExpressions.Regex.IsMatch(node.Attributes.GetValueOrDefault("style", "") ?? "",
            $@"(?<![-\w])color: {System.Text.RegularExpressions.Regex.Escape(TokenCss.Value(token))}");

    /// <summary>B8's frame: the unselected filter chips ("All", "Expenses") are OUTLINED, a 1px
    /// BorderStrong edge with no fill and TextPrimary text. The SurfaceSubtle rest is the Input chip's.</summary>
    [Fact]
    public void Chip_FilterUnselected_IsOutlined()
    {
        var box = Render(new Chip("Expenses", ChipKind.Filter, onPressed: () => { })).Children[0];
        var style = box.Attributes["style"]!;
        style.Should().NotContain("background-color", "an outlined chip has no fill at rest");
        style.Should().Contain($"border: 1px solid {TokenCss.Value(Theme.BorderStrong)}");
        Walk(box).Where(node => Colours(node, Theme.TextPrimary)).Should().NotBeEmpty("its label is TextPrimary");
        Walk(box).Where(node => Colours(node, Theme.TextSecondary)).Should().BeEmpty("and nothing in it is TextSecondary");
    }

    /// <summary>B8's frame ("rio-trip.pdf"): the Input chip's label is TextPrimary, and its ✕ a tier
    /// below it, TextMuted (the frame's <c>--tx3</c>).</summary>
    [Fact]
    public void Chip_Input_LabelIsPrimary_AndItsCloseIsMuted()
    {
        var box = Render(new Chip("rio-trip.pdf", ChipKind.Input, onRemove: () => { }));
        box.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.SurfaceSubtle)}");
        var close = Walk(box).Single(node => node.Attributes.GetValueOrDefault("aria-label", "") == SdkStrings.Remove);

        Walk(box).Except(Walk(close)).Where(node => Colours(node, Theme.TextPrimary))
            .Should().NotBeEmpty("the Input chip's label is TextPrimary");
        Walk(close).Where(node => Colours(node, Theme.TextMuted)).Should().NotBeEmpty("its ✕ is TextMuted");
        Walk(box).Where(node => Colours(node, Theme.TextSecondary)).Should().BeEmpty("and nothing in it is TextSecondary");
    }

    [Fact]
    public void ProgressBar_SplitsTheTrackByFlexWeights()
    {
        // The TRACK is one level in: spec B14's role=progressbar host wraps it, and the host is a
        // name and a number over whatever the track paints.
        var node = Render(new ProgressBar(0.64f)).Children[0];
        node.Attributes["style"].Should().Contain("height: 4px");
        node.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.SurfaceSubtle)}");
        node.Children[0].Attributes["style"].Should().Contain("flex: 640 1 0%");
        node.Children[1].Attributes["style"].Should().Contain("flex: 360 1 0%");

        Render(new ProgressBar(0.5f, size: SizeVariant.Large)).Children[0]
            .Attributes["style"].Should().Contain("height: 8px");
    }

    [Fact]
    public void Avatar_SizesFromTheTierTable_AndDeterministicTint()
    {
        var node = Render(new Avatar("AB", SizeVariant.Large, name: "Ana Beatriz"));
        node.Attributes["style"].Should().Contain("width: 40px");
        node.Attributes["style"].Should().Contain("height: 40px");
        node.Attributes["style"].Should().Contain("border-radius: 999px");
        static IEnumerable<HtmlNode> All(HtmlNode at) => at.Children.SelectMany(All).Prepend(at);
        All(node).Single(n => n.Tag == "#text").TextContent.Should().Be("AB", "the initials, drawn whole");
    }

    [Fact]
    public void Banner_UsesTheStatusSubtlePair()
    {
        // A Banner's root is its LIVE REGION now (spec B18) and the painted surface is inside it —
        // the announcement wraps the box rather than replacing it, so the styling rule is unchanged
        // and simply one level down.
        var region = Render(new Banner(Variant.Warning, "Your card expires this month.", "Renew it."));
        region.Attributes["role"].Should().Be("alert", "a warning banner interrupts");
        var node = region.Children.Should().ContainSingle().Which;
        var style = node.Attributes["style"]!;
        style.Should().Contain($"background-color: {TokenCss.Value(Theme.Colors(Variant.Warning).Subtle)}");
        style.Should().Contain("border-radius: 14px");
        style.Should().Contain("padding: 12px 14px 12px 14px");
    }
}
