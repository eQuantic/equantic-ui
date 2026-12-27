using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Wave 3 anchored overlay lowering (parity pair of anchored.spec.ts): the class strings are the
/// LITERAL contract the TS lowering mirrors — hydration adopts by class identity.
/// </summary>
public class AnchoredRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlElement Lower(Anchored anchored) =>
        WebRealizer.Lower(anchored, Theme);

    [Fact]
    public void Closed_LowersHostAndAnchorOnly()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label)));

        element.ClassName.Should().Be("eq-anchorhost");
        element.Children.Should().HaveCount(1, "the panel and scrim exist only while Open");
    }

    [Fact]
    public void Open_AddsPlacementPanel_AndGapMargin()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            placement: AnchorPlacement.BottomEnd));

        element.Children.Should().HaveCount(2, "no OnDismiss → no scrim");
        var panel = (HtmlElement)element.Children[^1];
        panel.ClassName.Should().StartWith("eq-anchor-panel eq-anchor-b-end");
        panel.Style!.MarginTop.Should().Be("4px", "the default gap rides the placement axis");
    }

    [Fact]
    public void TopPlacement_PutsGapOnMarginBottom()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            placement: AnchorPlacement.TopStart,
            gap: 8));

        var panel = (HtmlElement)element.Children[^1];
        panel.ClassName.Should().StartWith("eq-anchor-panel eq-anchor-t-start");
        panel.Style!.MarginBottom.Should().Be("8px");
        panel.Style.MarginTop.Should().BeNull();
    }

    [Fact]
    public void Dismissible_GetsScrimPressable_BeforeThePanel()
    {
        var dismissed = false;
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            onDismiss: () => dismissed = true));

        element.Children.Should().HaveCount(3);
        var scrim = (HtmlElement)element.Children[1];
        scrim.Render().Tag.Should().Be("button", "the scrim is a REAL pressable — ordinary event pipeline");
        scrim.ClassName.Should().EndWith("eq-anchor-scrim");
        scrim.ClassName.Should().StartWith("eq-pressable");
        scrim.OnClick.Should().NotBeNull();
        scrim.OnClick!();
        dismissed.Should().BeTrue();
    }

    [Fact]
    public void MatchAnchorWidth_AddsTheMatchClass()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            matchAnchorWidth: true));

        var panel = (HtmlElement)element.Children[^1];
        panel.ClassName.Should().Be("eq-anchor-panel eq-anchor-b-start eq-anchor-match");
    }

    /// <summary>
    /// The runtime places a tooltip as the styles show it, and hears of it by the animation each rule that reveals one
    /// starts (`REVEALS`, dom/anchor-panels.ts): the fade takes no time under Reduce Motion, and then it says nothing (#2681).
    /// </summary>
    [Fact]
    public void EveryRuleThatRevealsAPanel_StartsTheAnimationTheRuntimeListensFor()
    {
        var css = ThemeStylesheet.Generate(Theme);
        var reveals = css.Split('\n').Where(rule => rule.StartsWith(".eq-hoverreveal") && rule.Contains("visibility: visible")).ToList();

        reveals.Should().HaveCount(2, "the pointer and the keyboard each reveal one");
        reveals.Should().OnlyContain(rule => rule.Contains("animation: eq-revealed 1ms;"));
        css.Should().Contain("@keyframes eq-revealed ");
        css.Split('\n').Single(rule => rule.StartsWith(".eq-hoverreveal.eq-reveal-suppressed"))
            .Should().Contain("animation: none !important", "one shown again after Escape is one that shows");
    }

    /// <summary>
    /// A hidden panel counts in what a scroller around it scrolls to, and a hint is raised out of there as it shows: the
    /// scroller lost its end, and the control left the pointer that was on it (#2806). At rest it takes no room.
    /// </summary>
    [Fact]
    public void AHintAtRest_TakesNoRoom_UntilItsFadeStartsAndOnceItIsOver()
    {
        var rules = ThemeStylesheet.Generate(Theme).Split('\n').Where(rule => rule.StartsWith(".eq-hoverreveal")).ToList();

        rules.Single(rule => rule.StartsWith(".eq-hoverreveal > "))
            .Should().Contain(" scale: 0;").And.Contain($", scale {TokenCss.MotionTime(120)} step-end;", "it goes as the fade ends");
        rules.Where(rule => rule.Contains("visibility: visible"))
            .Should().OnlyContain(rule => rule.Contains(" scale: none; transition-timing-function: ease-out, ease-out, step-start;"),
                "and it is back as the fade starts");
        rules.Single(rule => rule.StartsWith(".eq-hoverreveal.eq-reveal-suppressed"))
            .Should().Contain(" scale: 0 !important;").And.Contain(" transition-timing-function: ease-out, ease-out, step-end !important;");
    }

    [Fact]
    public void OpenOnHover_LowersRevealHost_PanelAlwaysPresent_NoScrim()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            openOnHover: true,
            placement: AnchorPlacement.TopCenter));

        element.ClassName.Should().Be("eq-anchorhost eq-hoverreveal");
        element.Children.Should().HaveCount(2, "anchor + panel; CSS owns visibility — no scrim ever");
        var panel = (HtmlElement)element.Children[^1];
        panel.ClassName.Should().StartWith("eq-anchor-panel eq-anchor-t-center");
        // HOVER BRIDGE: hover-open panels carry the gap as PADDING (part of the hoverable area) —
        // a margin gap drops the host's :hover for a few pixels and the panel vanishes en route.
        panel.Style!.PaddingBottom.Should().Be("4px", "TopCenter rides the bottom of the placement axis");
        panel.Style.MarginBottom.Should().BeNull();
    }

    [Fact]
    public void Motion_KeepsPanelMountedWhileClosed_HiddenAndLifted()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            motion: new TransitionSpec(StyleChannels.Opacity | StyleChannels.Transform, 300)));

        element.Children.Should().HaveCount(2, "motion keeps the panel MOUNTED across open/close");
        var panel = (RealizedElement)element.Children[^1];
        panel.Style!.Opacity.Should().Be("0");
        panel.Style.Visibility.Should().Be("hidden", "a closed panel leaves hit-testing and the Tab order");
        panel.Style.PointerEvents.Should().Be("none");
        panel.RawAttributes.Should().ContainKey("inert", "a panel still fading out is visible, and takes no Tab all the same");
        panel.Style.Transform.Should().Be("translateY(-8px)", "bottom placements lift TOWARD the anchor");
        panel.Style.Transition.Should()
            .Be("opacity calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), transform calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), "
                + "visibility calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)");
    }

    [Fact]
    public void Motion_Open_ClearsTheClosedState_AndKeepsTheTransition()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            motion: new TransitionSpec(StyleChannels.Opacity, 200)));

        var panel = (RealizedElement)element.Children[^1];
        panel.Style!.Opacity.Should().BeNull();
        panel.Style.Visibility.Should().BeNull();
        (panel.RawAttributes ?? []).Should().NotContainKey("inert");
        panel.Style.Transform.Should().BeNull();
        panel.Style.Transition.Should()
            .Be("opacity calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), transform calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)",
                "an opening panel glides, and is visible at once, or the browser refuses the focus of what is in it (#2913)");
    }

    /// <summary>
    /// A panel's id is its place in the page, the tree it stands in included: the bridges of an escape-hatch page hold
    /// the same places, and a reference to the second one's panel would reach the first's (#2913). The two literals are
    /// what the browser writes (anchored.spec.ts, "a panel's id").
    /// </summary>
    [Fact]
    public void APanelsId_IsToldFromTheSamePlaceOfAnotherBridgeOfThePage()
    {
        static string? PanelId()
        {
            var node = new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
                panelRole: AnchorPanelRole.Dialog, motion: new TransitionSpec(StyleChannels.Opacity, 200));
            return new VisualNodeComponent(node).Render().Children[^1].Attributes["id"];
        }

        using (RenderChannels.BridgeWith(new RenderChannels(Theme)))
            new[] { PanelId(), PanelId() }.Should().Equal("eq-panel-ztntfp", "eq-panel-3f53u4");
    }

    /// <summary>
    /// An overlay with a motion fades both ways and is hidden only once it has faded out: opening, it is visible in the
    /// frame it opens in, so the focus goes into it (#2913).
    /// </summary>
    [Theory]
    [InlineData(true, "")]
    [InlineData(false, ", visibility calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)")]
    public void AnOverlaysVisibility_TransitionsOnTheWayOutAlone(bool open, string visibility)
    {
        var layer = WebRealizer.Lower(new Overlay(new Text("p", TypeRole.Label), open: open,
            motion: new TransitionSpec(StyleChannels.Opacity, 200)), Theme);

        layer.Style!.Transition.Should().Be("opacity calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)" + visibility);
    }

    [Fact]
    public void Motion_CrossFadesTheScrim_AndKeepsTheAnchorLiftedWhileClosed()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            onDismiss: () => { },
            scrimStyle: new BoxStyle { Background = Theme.Scrim },
            motion: new TransitionSpec(StyleChannels.Opacity, 300)));

        element.Children.Should().HaveCount(3, "anchor + scrim + panel stay mounted");
        var anchor = (HtmlElement)element.Children[0];
        anchor.ClassName.Should().Contain("eq-anchor-above",
            "the scrim is still fading out after close — the anchor must not dip behind it");
        var scrim = (HtmlElement)element.Children[1];
        scrim.Style!.Opacity.Should().Be("0");
        scrim.Style.Visibility.Should().Be("hidden");
        scrim.Style.Transition.Should()
            .Be("opacity calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), visibility calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)");
    }

    /// <summary>
    /// The Tooltip contract (DescribesAnchor): the panel is a REAL role="tooltip" with a
    /// deterministic id, and the anchor's root points at it with aria-describedby — a screen
    /// reader hears the hint after the control's name whether or not anything is revealed. The id
    /// hashes the panel's TEXT (the `.eq-desc` rule), so SSR and hydration agree byte for byte.
    /// </summary>
    [Fact]
    public void DescribesAnchor_WiresTooltipSemantics_WithADeterministicId()
    {
        var tooltip = new Anchored(
            new Pressable(new Text("Save", TypeRole.Label), () => { }, label: "Save"),
            new Text("Saves the draft", TypeRole.Caption),
            openOnHover: true,
            describesAnchor: true);

        var element = Lower(tooltip);

        var anchor = (HtmlElement)element.Children[0];
        var panel = (HtmlElement)element.Children[^1];
        panel.Role.Should().Be("tooltip");
        panel.Id.Should().NotBeNullOrEmpty().And.StartWith("eq-tip-");
        anchor.AriaDescribedBy.Should().Be(panel.Id, "the anchor names the panel that describes it");

        // Same text, same id — the determinism hydration depends on.
        var again = (HtmlElement)Lower(tooltip).Children[^1];
        again.Id.Should().Be(panel.Id);
    }

    /// <summary>Without the switch nothing changes: a Menu's panel is not a description of its
    /// trigger, and a hover panel alone earns no tooltip role.</summary>
    [Fact]
    public void AHoverPanelAlone_IsNotATooltip()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            openOnHover: true));

        var panel = (HtmlElement)element.Children[^1];
        panel.Role.Should().BeNull();
        ((HtmlElement)element.Children[0]).AriaDescribedBy.Should().BeNull();
    }

    [Fact]
    public void AnOpenPanel_TakesThePointer_WhateverTheRowItHangsInSays_AndOneShownByAHoverTakesNone()
    {
        // A row paints nothing and says `pointer-events: none`, which inherits: a panel that holds words and no box let a
        // press through to the page under it (#2747), where Photon's panel takes it over its whole box (#2321).
        var css = ThemeStylesheet.Generate(Theme);

        css.Should().MatchRegex(@"\n\.eq-anchor-panel \{[^}]*pointer-events: auto; \}");
        css.Should().MatchRegex(@"\n\.eq-hoverreveal > \.eq-anchor-panel \{[^}]*pointer-events: none;");
    }

    /// <summary>The web's panel is an element standing over the page and over its scrim: a press on what is in it, or on
    /// its padding, is the panel's, whether or not an <see cref="Anchored.OnDismiss"/> put a scrim behind it. Photon
    /// answers the same from the regions of its frame (<c>AnchoredPanelPressTests</c>) (#989).</summary>
    [Fact]
    public void ThePanel_StandsOverItsScrim_OnTheWeb()
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            onDismiss: () => { }));
        element.Children.Should().HaveCount(3, "anchor, scrim and panel");
        ((HtmlElement)element.Children[1]).ClassName.Should().EndWith("eq-anchor-scrim");
        ((HtmlElement)element.Children[2]).ClassName.Should().Contain("eq-anchor-panel");

        var css = ThemeStylesheet.Generate(Theme);
        int Layer(string selector) => int.Parse(System.Text.RegularExpressions.Regex
            .Match(css, @"\n\" + selector + @" \{[^}]*z-index: (\d+)").Groups[1].Value);
        Layer(".eq-anchor-panel").Should().BeGreaterThan(Layer(".eq-anchor-scrim"),
            "the scrim takes a press outside the panel and none inside it");
    }

    /// <summary>The panel takes a press that no control of it takes: the browser would move the keyboard on the press's
    /// <c>mousedown</c> and end the editing of a field behind the panel, a formula bar's among them, which Photon's panel
    /// does not (#989). The server dispatches no event, so the panel DECLARES it, as a pressable that keeps the keyboard
    /// does, and the client twin installs the handler (<c>anchored.spec.ts</c> presses it).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePanel_DeclaresThePressItTakes(bool dismissable)
    {
        var element = Lower(new Anchored(new Text("t", TypeRole.Label), new Text("p", TypeRole.Label),
            open: true,
            onDismiss: dismissable ? () => { } : null));

        var panel = (HtmlElement)element.Children[^1];
        panel.ClassName.Should().Contain("eq-anchor-panel");
        panel.OnMouseDown.Should().NotBeNull("a press on the panel's padding or on a hint's text is the panel's");
        ((HtmlElement)element.Children[0]).OnMouseDown.Should().BeNull("the anchor keeps the press it always took");
    }
}
