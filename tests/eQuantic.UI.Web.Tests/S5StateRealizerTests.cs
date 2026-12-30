using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Spec S5 on the web realizer: Hover/Focus StyleDiffs become PSEUDO-VARIANT atomic rules
/// (`.eq-x:hover{…}`) — zero JavaScript, and the rules ride theme variables like every other color.
/// Pseudo-states REQUIRE the atomic pipeline: without a sink they are (documentedly) not realizable
/// inline and are skipped.
/// </summary>
public class S5StateRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    [Fact]
    public void HoverDiff_BecomesAPseudoVariantRule_OnTheSameElement()
    {
        var sink = new StyleSink();
        var element = WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Background = Theme.Surface,
            Hover = new StyleDiff { Background = Theme.SurfaceSubtle, Elevation = 2 },
            Width = 10, Height = 10,
        }), Theme, TypeScale.None, sink);

        var subtle = TokenCss.Value(Theme.SurfaceSubtle);
        sink.Css.Should().Contain($":hover{{background-color:var(--eq-color-surface-subtle, {subtle})}}");
        sink.Css.Should().Contain($":hover{{box-shadow:{TokenCss.RingSlot}, 0 2px 8px 0");
        element.ClassName.Should().NotBeNullOrEmpty();
        // The pseudo classes ride the SAME element, after the base atomic set (TS parity order).
        var classes = element.ClassName!.Split(' ');
        classes.Should().OnlyHaveUniqueItems();

        // §10: hover never fires on touch — a tap's sticky emulated :hover must find no rule, so
        // EVERY hover rule lives behind the capability gate (focus-visible stays ungated:
        // keyboard focus exists everywhere).
        var hoverRules = System.Text.RegularExpressions.Regex.Count(sink.Css, ":hover\\{");
        var gatedRules = System.Text.RegularExpressions.Regex.Count(
            sink.Css, "@media \\(hover: hover\\)\\{\\.eq-[0-9a-z]+:hover\\{");
        hoverRules.Should().BeGreaterThan(0);
        gatedRules.Should().Be(hoverRules, "every hover rule rides its own gate");
    }

    /// <summary>
    /// A focus is the CONTROL's: a box is never focusable, so a rule on the box's own
    /// <c>:focus-visible</c> could not match, and the diff applied nowhere. It applies to every box
    /// inside the focused control (#508).
    /// </summary>
    [Fact]
    public void FocusDiff_AppliesUnderTheFocusedControl()
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Focus = new StyleDiff { Border = new Border(2, Theme.FocusRing), },
            // Padding holds the ring's two pixels, so the state takes them from it and draws a CSS border (#712).
            Width = 10, Height = 10, Padding = EdgeInsets.All(2),
        }), Theme, TypeScale.None, sink);

        sink.Css.Should().MatchRegex(
            $@"\.eq-pressable:focus-visible \.eq-[0-9a-z]+[^{{}}]*\{{border:2px solid var\(--eq-color-focus, {System.Text.RegularExpressions.Regex.Escape(TokenCss.Value(Theme.FocusRing))}\)\}}");
        sink.Css.Should().NotContain("}:focus-visible{", "no rule on the box's own focus, which it never has");
    }

    /// <summary>A press is the CONTROL's: every box inside the pressed control shows its diff (#508).</summary>
    [Fact]
    public void PressedDiff_AppliesUnderThePressedControl()
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Pressed = new StyleDiff { Transform = Transform2D.Scale(0.985f) },
            Width = 10, Height = 10,
        }), Theme, TypeScale.None, sink);

        sink.Css.Should().MatchRegex(@"\.eq-pressable\.eq-pressable:active:not\(:where\(:has\(:is\(\.eq-pressable,[^()]*\):active\)\)\) \.eq-[0-9a-z]+[^{}]*\{transform:scale\(0\.985\)\}");
    }

    /// <summary>
    /// The handoff's §10 order, held by SPECIFICITY: the server writes its rules sorted by class and
    /// the browser inserts them in the order it lowers, so a tie between two states would be decided
    /// by whichever class sorted or lowered later. Hover under focus under pressed, on every page.
    /// </summary>
    [Fact]
    public void TheStates_RankBySpecificity_PressedOverFocusOverHover()
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Hover = new StyleDiff { Opacity = 0.8f },
            Focus = new StyleDiff { Opacity = 0.6f },
            Pressed = new StyleDiff { Opacity = 0.4f },
            Width = 10, Height = 10,
        }), Theme, TypeScale.None, sink);

        int SpecificityOf(string declaration)
        {
            var rule = System.Text.RegularExpressions.Regex.Match(sink.Css, $@"([^{{}}]+)\{{{declaration}\}}");
            rule.Success.Should().BeTrue($"a rule writes {declaration}");
            var selector = rule.Groups[1].Value;
            // Classes and pseudo-classes: every selector here is made of those and combinators.
            return selector.Count(c => c == '.') + System.Text.RegularExpressions.Regex.Count(selector, @"(?<!:):(?!:)");
        }

        var hover = SpecificityOf("opacity:0\\.8");
        var focus = SpecificityOf("opacity:0\\.6");
        var pressed = SpecificityOf("opacity:0\\.4");
        hover.Should().BeLessThan(focus, "focus beats hover");
        focus.Should().BeLessThan(pressed, "pressed beats focus");
    }

    /// <summary>
    /// The ring is a slot in the surface's own shadow list, never a rule of its own: a box-shadow rule
    /// on the focused control's child outranked the box's list, and keyboard focus took a raised or
    /// glowing control's elevation and glow away (#508). The handoff has it "coexist with any fill".
    /// </summary>
    [Fact]
    public void TheFocusRing_IsASlotInTheSurfacesShadowList()
    {
        var css = ThemeStylesheet.Generate(Theme);

        css.Should().Contain("@property --eq-ring { syntax: \"*\"; inherits: false; }",
            "a shadowed box inside the control draws no ring of its own");
        css.Should().Contain(".eq-pressable:not([data-eq-ring]):focus-visible > :first-child, .eq-focused > :first-child "
            + "{ --eq-ring: 0 0 0 2px var(--eq-color-surface), 0 0 0 4px var(--eq-color-focus); }");
        css.Should().Contain(":where(.eq-pressable:focus-visible > :first-child, .eq-focused > :first-child) "
            + "{ box-shadow: var(--eq-ring); }", "a surface with no list of its own still draws the ring");
        css.Should().NotMatchRegex(@"(?<!:where\()\.eq-pressable:focus-visible > :first-child \{ box-shadow",
            "no rule may replace the surface's own list");
    }

    /// <summary>
    /// A control that fills a box that clips has no room for the ring outside it, and the runtime marks it when the focus
    /// arrives (#2807): the ring is drawn inside, in a layer of the control's own over what it holds, with the focus colour
    /// on the edge. A link's own outline is cut the same way, and goes. No rule of position outranks the control's own.
    /// </summary>
    [Fact]
    public void AControlWithNoRoomAroundIt_IsRungInside_OverWhatItHolds()
    {
        var css = ThemeStylesheet.Generate(Theme);

        css.Should().Contain(":where([data-eq-ring]:focus-visible) { position: relative; }",
            "a control placed by its own styles stays where they put it");
        css.Should().Contain("[data-eq-ring]:focus-visible { outline: none; }");
        css.Should().Contain("[data-eq-ring]:not([data-eq-ring=edge], :has(.eq-anchor-panel, .eq-overlay)):focus-visible { isolation: isolate; }",
            "what opens over the page from the control has to leave it");
        css.Should().Contain(":is([data-eq-ring=over], [data-eq-ring=around]):focus-visible::after { content: \"\"; position: absolute; z-index: 99; "
            + "inset: var(--eq-ring-inset, 0); border-radius: var(--eq-ring-radius, 0); pointer-events: none; "
            + "box-shadow: 0 0 0 2px var(--eq-color-surface), 0 0 0 4px var(--eq-color-focus); }",
            "a pinned header, whose layer is 100, covers the ring of a row that is no layer of its own");
        css.Should().Contain("[data-eq-ring=over]:focus-visible::after { border: 2px solid var(--eq-color-focus); "
            + "box-shadow: inset 0 0 0 2px var(--eq-color-surface); }");
        css.Should().Contain("[data-eq-ring=edge]:focus-visible { outline: 2px solid var(--eq-color-focus); outline-offset: -2px; "
            + "border-radius: var(--eq-ring-radius, 0); }", "a list would scroll a layer of its own away with what it holds");
    }

    // ---- #504: a state writes every member of its diff, and the lists it shares with the base ---

    // Colours outside the theme, so the atomizer leaves them as written and the CSS can be read
    // back with the same TokenCss calls that wrote it.
    private static readonly ColorToken Glow = new(Color.FromRgb(0x44, 0x88, 0xFF));
    private static readonly ColorToken Halo = new(Color.FromRgb(0x10, 0x20, 0x30));
    private static readonly ColorToken Highlight = new(Color.FromRgb(0xFF, 0xFF, 0xFF));

    private static string Css(BoxStyle style)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Primitives.Box(style with { Width = 10, Height = 10 }), Theme, TypeScale.None, sink);
        return sink.Css;
    }

    private static ShadowSpec Gloss => new(0, 1, 0, 0, Highlight) { Inner = true };

    private static string Inset => TokenCss.Shadow(Gloss);

    /// <summary>CSS replaces box-shadow whole: a hover that only raised the elevation used to write
    /// the elevation's shadow alone, and the glow and the inset highlight went out under the pointer.</summary>
    [Fact]
    public void AHoverThatRaisesTheElevation_KeepsTheGlowAndTheInset()
    {
        var css = Css(new BoxStyle
        {
            Elevation = 1,
            Shadows = [new ShadowSpec(0, 0, 24, 0, Glow), Gloss],
            Hover = new StyleDiff { Elevation = 3 },
        });

        css.Should().Contain(
            $":hover{{box-shadow:{TokenCss.WideRingSlot}, {TokenCss.Shadow(new ShadowSpec(0, 0, 24, 0, Glow))}, {TokenCss.Shadows(Theme.Elevation(3))}, {Inset}}}");
    }

    [Fact]
    public void AHoversShadows_ReplaceTheBasesOwnWhole()
    {
        var css = Css(new BoxStyle
        {
            Elevation = 1,
            Shadows = [new ShadowSpec(0, 0, 24, 0, Glow), new ShadowSpec(0, 2, 4, 0, Halo), Gloss],
            Hover = new StyleDiff { Shadows = [new ShadowSpec(0, 4, 32, 2, Glow)] },
        });

        css.Should().Contain(
            $":hover{{box-shadow:{TokenCss.WideRingSlot}, {TokenCss.Shadow(new ShadowSpec(0, 4, 32, 2, Glow))}, {TokenCss.Shadows(Theme.Elevation(1))}, 0 0 0 0 transparent}}",
            "the hover's list is as long outside as the base's longest, so CSS glides it layer by layer");
    }

    [Fact]
    public void AStateThatLeavesNothingToDraw_WritesTheRingsSlotAlone()
    {
        var css = Css(new BoxStyle { Elevation = 2, Hover = new StyleDiff { Elevation = 0 } });

        css.Should().Contain($":hover{{box-shadow:{TokenCss.RingSlot}}}",
            "a hover that drops the shadow has to say so, leaving the property out keeps the base's, "
            + "and the slot alone draws nothing until the control is focused (#508)");
    }

    [Fact]
    public void AStateTransform_ReplacesTheBasesTransform()
    {
        var css = Css(new BoxStyle
        {
            Transform = Transform2D.Rotate(2),
            Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) },
            Focus = new StyleDiff { Transform = Transform2D.Scale(1) },
        });

        css.Should().Contain(":hover{transform:translate(0, -2px)}");
        css.Should().MatchRegex(@"\.eq-pressable:focus-visible \.eq-[0-9a-z]+[^{}]*\{transform:none\}",
            "an identity transform undoes the base's");
    }

    /// <summary>A gradient is the first of the background's layers: a hover that lays one over the pattern writes
    /// every layer's image and size, so none of the gradient's lands on the pattern.</summary>
    [Fact]
    public void AHoverGradientOverThePattern_WritesEveryLayer()
    {
        var pattern = new GridPattern(16, Halo);
        var gradient = Brush.Linear(GradientDirection.ToRight, Glow, Halo);
        var css = Css(new BoxStyle
        {
            Background = pattern, Hover = new StyleDiff { Background = Brush.Layered(pattern, gradient) },
        });

        var line = TokenCss.Value(Halo);
        css.Should().Contain($":hover{{background-image:linear-gradient(to right, {TokenCss.Value(Glow)}, {line}), "
            + $"linear-gradient(to right, {line} 1px, transparent 1px), linear-gradient(to bottom, {line} 1px, transparent 1px)}}");
        css.Should().Contain(":hover{background-size:auto, 16px 16px, 16px 16px}");
    }

    private static Brush Sheen => Brush.Linear(GradientDirection.ToRight, Glow, Halo);

    private const string Focused = @"\.eq-pressable:focus-visible \.eq-[0-9a-z]+[^{}]*\{background-image:none\}";

    private const string Pressing = @"\.eq-pressable:active[^{}]*\{background-image:none\}";

    /// <summary>A state clears an image only where the box has one to clear (#2528): solids alone write no
    /// <c>background-image</c>, so a button pays nothing for it.</summary>
    [Fact]
    public void ABoxOfSolidsAlone_WritesNoBackgroundImage()
    {
        var css = Css(new BoxStyle
        {
            Background = Glow,
            Hover = new StyleDiff { Background = Halo },
            Focus = new StyleDiff { Background = Highlight },
            Pressed = new StyleDiff { Background = Halo },
            Scrolled = new StyleDiff { Background = Highlight },
        });

        css.Should().Contain(":hover{background-color:").And.NotContain("background-image").And.NotContain("background-clip");
    }

    [Fact]
    public void AHoverColourOverAGradientAtRest_ClearsTheImage() =>
        Css(new BoxStyle { Background = Sheen, Hover = new StyleDiff { Background = Halo } })
            .Should().Contain(":hover{background-image:none}");

    /// <summary>The image may be another state's: the press applies beside the hover.</summary>
    [Fact]
    public void APressColourBesideAHoverGradient_ClearsTheImage() =>
        Css(new BoxStyle
        {
            Background = Glow,
            Hover = new StyleDiff { Background = Sheen },
            Pressed = new StyleDiff { Background = Halo },
        }).Should().MatchRegex(Pressing);

    [Fact]
    public void AFocusColourBesideAHoverImage_ClearsTheImage() =>
        Css(new BoxStyle
        {
            Background = Glow,
            Hover = new StyleDiff { Background = new GridPattern(16, Halo) },
            Focus = new StyleDiff { Background = Halo },
        }).Should().MatchRegex(Focused);

    /// <summary>A clip is replaced like an image: one a hover states does not stay under the press.</summary>
    [Fact]
    public void APressColourBesideAClippedHoverColour_ClipsToTheBorderAgain()
    {
        var css = Css(new BoxStyle
        {
            Background = Glow,
            Hover = new StyleDiff { Background = new SolidBrush(Halo) { ClipTo = BoxArea.Padding } },
            Pressed = new StyleDiff { Background = Highlight },
        });

        css.Should().MatchRegex(@"\.eq-pressable:active[^{}]*\{background-clip:border-box\}").And.NotContain("background-image");
    }

    [Fact]
    public void AHoverBackdropBlur_IsWritten_AsOneClass()
    {
        var sink = new StyleSink();
        var element = WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Width = 10, Height = 10,
            Hover = new StyleDiff { BackdropBlur = 8 },
        }), Theme, TypeScale.None, sink);

        sink.Css.Should().Contain(":hover{-webkit-backdrop-filter:blur(8px);backdrop-filter:blur(8px)}");
        element.ClassName!.Split(' ').Should().OnlyHaveUniqueItems(
            "both spellings are one declaration and one class, which goes on the element once");
    }

    /// <summary>A shadow with no geometry draws nothing. Written, it was a <c>none</c> inside the
    /// list, and CSS drops a list with a <c>none</c> in it whole, the shadows that did draw too.</summary>
    [Fact]
    public void ACustomShadowWithNoGeometry_IsLeftOutOfTheList()
    {
        var css = Css(new BoxStyle
        {
            Shadows = [new ShadowSpec(0, 0, 0, 0, Glow), new ShadowSpec(0, 2, 4, 0, Halo)],
        });

        css.Should().Contain($"{{box-shadow:{TokenCss.RingSlot}, {TokenCss.Shadow(new ShadowSpec(0, 2, 4, 0, Halo))}}}")
            .And.NotContain("none, ").And.NotContain(", none");
    }

    [Fact]
    public void PseudoAndBaseVariants_OfTheSameDeclaration_AreDistinctClasses()
    {
        var sink = new StyleSink();
        var baseClass = sink.ClassFor("opacity", "0.5");
        var hoverClass = sink.ClassFor("opacity", "0.5", ":hover");
        baseClass.Should().NotBe(hoverClass, "the pseudo is part of the hash");
        sink.Css.Should().Contain($".{hoverClass}:hover{{opacity:0.5}}");
    }
}
