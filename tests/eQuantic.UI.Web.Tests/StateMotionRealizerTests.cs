using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An entry per channel (#2728) and a state's motion (#3012) as the web writes them. The TypeScript twin's spec
/// (<c>state-motion.spec.ts</c>) asserts the same strings.
/// </summary>
public class StateMotionRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private const string Standard = "cubic-bezier(0.2, 0, 0, 1)";
    private const string Linear = "cubic-bezier(0, 0, 1, 1)";

    private static readonly Curve Line = new(0, 0, 1, 1);

    private static string Ms(int ms) => $"calc({ms}ms * var(--eq-motion, 1))";

    private static TransitionSpec Over(StyleChannels channels, int ms) => new(channels, ms) { Easing = Line };

    private static BoxStyle HalfWay(int hoverMs = 400) => new()
    {
        Opacity = 0.2f,
        Transition = Over(StyleChannels.Opacity, 100),
        Hover = new StyleDiff { Opacity = 1, Transition = Over(StyleChannels.Opacity, hoverMs) },
    };

    private static string? TransitionOf(BoxStyle style) => WebRealizer.Lower(new Primitives.Box(style), Theme).Style!.Transition;

    private static string CssOf(VisualNode node)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(node, Theme, TypeScale.None, sink);
        return sink.Css.ToString();
    }

    private static string CssOf(BoxStyle style) => CssOf(new Primitives.Box(style));

    /// <summary>What one spec of one entry wrote before the entries existed, for every such spec the components and the
    /// samples write.</summary>
    [Fact]
    public void OneEntry_WritesTheDeclarationItWrote()
    {
        static string List(string timing, params string[] properties) =>
            string.Join(", ", properties.Select(property => $"{property} {timing}"));
        string[] colors = ["background-color", "background-image", "border-color", "color", "fill", "stroke"];
        string[] size = ["width", "height", "max-width", "max-height", "border-radius"];
        var written = new (TransitionSpec Spec, string Expected)[]
        {
            (TransitionSpec.Colors(), List($"{Ms(100)} {Standard}", colors)),
            (TransitionSpec.Of(StyleChannels.Colors, Motion.Press), List($"{Ms((int)Motion.Press.DurationMs)} {TokenCss.Bezier(Motion.Press.Curve)}", colors)),
            (TransitionSpec.Of(StyleChannels.Colors, Motion.State), List($"{Ms((int)Motion.State.DurationMs)} {TokenCss.Bezier(Motion.State.Curve)}", colors)),
            (TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Shadow, Motion.Press), List($"{Ms((int)Motion.Press.DurationMs)} {TokenCss.Bezier(Motion.Press.Curve)}", [.. colors, "box-shadow"])),
            (TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Size, Motion.State), List($"{Ms((int)Motion.State.DurationMs)} {TokenCss.Bezier(Motion.State.Curve)}", [.. colors, .. size])),
            (new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, Motion.FastMs), List($"{Ms(100)} {Standard}", [.. colors, .. size])),
            (new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, Motion.BaseMs), List($"{Ms(200)} {Standard}", [.. colors, .. size])),
            (new TransitionSpec(StyleChannels.Shadow, 200), List($"{Ms(200)} {Standard}", "box-shadow")),
            (new TransitionSpec(StyleChannels.Opacity | StyleChannels.Transform, Motion.BaseMs), List($"{Ms(200)} {Standard}", "opacity", "transform")),
        };

        foreach (var (spec, expected) in written)
            TransitionOf(new BoxStyle { Transition = spec }).Should().Be(expected);
    }

    [Fact]
    public void TwoMotions_AreOneListWithEachPropertyOnce()
    {
        var list = TransitionOf(new BoxStyle
        {
            Transition = Over(StyleChannels.Colors, 100).And(Over(StyleChannels.Corners, 400)),
        })!;

        list.Should().Be(string.Join(", ",
            new[] { "background-color", "background-image", "border-color", "color", "fill", "stroke" }.Select(p => $"{p} {Ms(100)} {Linear}"))
            + $", border-radius {Ms(400)} {Linear}");
    }

    [Fact]
    public void TheLaterEntry_Wins_AndSnapLeavesItsPropertiesOut()
    {
        TransitionOf(new BoxStyle { Transition = Over(StyleChannels.Colors, 100).And(Over(StyleChannels.All, 400)) })
            .Should().Contain($"background-color {Ms(400)}").And.NotContain(Ms(100));
        TransitionOf(new BoxStyle { Transition = TransitionSpec.All().And(TransitionSpec.Snap(StyleChannels.Colors)) })
            .Should().StartWith("opacity ").And.NotContain("background-color").And.NotContain(" color ");
        TransitionOf(new BoxStyle { Transition = TransitionSpec.All().And(TransitionSpec.Snap()) }).Should().Be("none");
    }

    /// <summary>Several entries that all snap say <c>none</c>: a list left out would leave a press surface the theme
    /// sheet's own fade, where Photon changes at once.</summary>
    [Fact]
    public void SeveralEntriesThatAllSnap_SayNone_OnEveryList()
    {
        var snaps = TransitionSpec.All().And(TransitionSpec.Snap());
        var sized = new BoxStyle
        {
            Width = 10,
            Height = 10,
            Border = new Border(1, Theme.Border) { Align = BorderAlign.Outside },
            Transition = snaps,
            Pressed = new StyleDiff { Width = 20, Height = 20, Type = TypeStyle.OfSize(20, FontWeight.Bold, 0f, TypeScaling.Platform) },
        };

        var slot = WebRealizer.Lower(new Primitives.Box(sized), Theme);
        slot.Style!.Transition.Should().Be("none", "the slot glides nothing");
        ((RealizedElement)slot.Children.Single()).Style!.Transition.Should().Be("none", "the outline and the type are on this list");

        TransitionOf(new BoxStyle { Transition = snaps, Collapsed = new StyleDiff { Opacity = 0 } }).Should().Be("none");
        WebRealizer.Lower(new Pinned(new Primitives.Box(default)) { Transition = snaps }, Theme).Style!.Transition.Should().Be("none");
        TokenCss.Transition(snaps).Should().Be("none");

        TransitionOf(new BoxStyle { Transition = TransitionSpec.Snap() }).Should().Contain("background-color calc(0ms",
            "one entry writes what it says, as it did");
        TransitionOf(new BoxStyle()).Should().BeNull("a look with no motion says none of it");
    }

    /// <summary>A panel's and a layer's open and close motion writes its delay, on the panel and on the scrim.</summary>
    [Fact]
    public void AnOpenAndCloseMotion_WaitsItsDelay()
    {
        var delayed = new TransitionSpec(StyleChannels.Opacity | StyleChannels.Transform, 100, 40) { Easing = Line };
        var waiting = $"{Ms(100)} {Linear} {Ms(40)}";

        CssOf(new Anchored(new Primitives.Box(default), new Primitives.Box(default), motion: delayed))
            .Should().Contain($"{{transition:opacity {waiting}, transform {waiting}, visibility {waiting}}}");
        CssOf(new Overlay(new Primitives.Box(default), open: false, motion: delayed))
            .Should().Contain($"{{transition:opacity {waiting}, visibility {waiting}}}");
        CssOf(new Overlay(new Primitives.Box(default), motion: delayed))
            .Should().Contain($"{{transition:opacity {waiting}}}", "an open layer is visible from its first frame");
    }

    [Fact]
    public void AStatesMotion_IsACustomPropertyPerChannel_DeclaredAtRestAndInTheStatesRule()
    {
        var css = CssOf(HalfWay());

        css.Should().Contain($"{{--eq-glide-opacity:{Ms(100)} {Linear}}}")
            .And.Contain("{transition:opacity var(--eq-glide-opacity)}");
        css.Should().MatchRegex(@":hover\{--eq-glide-opacity:calc\(400ms \* var\(--eq-motion, 1\)\) cubic-bezier\(0, 0, 1, 1\)\}");
        css.Should().NotContain("--eq-glide-colors");
    }

    [Fact]
    public void AChannelOnlyAStateGlides_IsNoTimeAtRest_AndListed()
    {
        var css = CssOf(new BoxStyle
        {
            Background = Theme.Surface,
            Focus = new StyleDiff { Foreground = Theme.TextPrimary, Transition = TransitionSpec.Colors(45) },
        });

        css.Should().Contain("{--eq-glide-colors:0s}").And.Contain("color var(--eq-glide-colors)");
        css.Should().Contain($"{{--eq-glide-colors:{Ms(45)} {Standard}}}");
    }

    [Fact]
    public void AnEntryOverSize_DeclaresTheSizeAndTheCorners_AndOneOverTheCornersOnlyThose()
    {
        var size = CssOf(new BoxStyle
        {
            Width = 10,
            Height = 10,
            Pressed = new StyleDiff { Width = 20, Height = 20, Transition = Over(StyleChannels.Size, 100) },
        });
        size.Should().Contain("{--eq-glide-size:0s}").And.Contain("{--eq-glide-corners:0s}")
            .And.Contain($"--eq-glide-size:{Ms(100)}").And.Contain($"--eq-glide-corners:{Ms(100)}")
            .And.Contain("width var(--eq-glide-size)").And.Contain("border-radius var(--eq-glide-corners)");
        var corners = CssOf(new BoxStyle
        {
            Pressed = new StyleDiff { CornerRadius = new(4), Transition = Over(StyleChannels.Corners, 100) },
        });
        corners.Should().Contain("--eq-glide-corners").And.NotContain("--eq-glide-size");
    }

    [Fact]
    public void TheSlotTheOutlineAndTheType_TakeTheirChannelsProperty()
    {
        var style = new BoxStyle
        {
            Width = 10,
            Height = 10,
            Border = new Border(1, Theme.Border) { Align = BorderAlign.Outside },
            Transition = Over(StyleChannels.Colors | StyleChannels.Size, 100),
            Pressed = new StyleDiff
            {
                Width = 20, Height = 20, Type = TypeStyle.OfSize(20, FontWeight.Bold, 0f, TypeScaling.Platform),
                Transition = Over(StyleChannels.Colors | StyleChannels.Size, 400),
            },
        };

        // The slot takes the size's motion from the same state's rule as the box in it.
        ((RealizedElement)WebRealizer.Lower(new Primitives.Box(style), Theme)).PseudoDeclarations
            .Should().Contain(declared => declared.Prop == "--eq-glide-size" && declared.Value == $"{Ms(400)} {Linear}");

        var css = CssOf(style);
        css.Should().Contain("outline-color var(--eq-glide-colors)")
            .And.Contain("font-size var(--eq-glide-size)")
            .And.Contain("{transition:width var(--eq-glide-size), height var(--eq-glide-size), max-width var(--eq-glide-size), max-height var(--eq-glide-size)}");
    }

    [Fact]
    public void ABoxWhoseStatesStateNoMotion_WritesNoCustomProperty()
    {
        var css = CssOf(new BoxStyle
        {
            Transition = TransitionSpec.Colors(),
            Hover = new StyleDiff { Background = Theme.Surface },
        });

        css.Should().NotContain("--eq-glide");
    }

    [Fact]
    public void ASimulatedState_GlidesOnTheStatesMotion()
    {
        var css = CssOf(new Simulated(SimulatedState.Hovered, new Primitives.Box(HalfWay())));

        css.Should().Contain($"{{--eq-glide-opacity:{Ms(400)} {Linear}}}").And.NotContain($"{{--eq-glide-opacity:{Ms(100)}");
    }

    /// <summary>A pictured press is laid over the rule of a populated or a header-scrolled look, which outweighs the resting
    /// declarations, and its motion with it, channel by channel.</summary>
    [Theory]
    [InlineData(true, ".eq-populated")]
    [InlineData(false, "[data-eq-scrolled]")]
    public void APicturedStateOverALookThatOutweighsIt_GlidesOnBoth_ByChannel(bool populated, string selector)
    {
        var look = new StyleDiff { Opacity = 0.5f, Transition = Over(StyleChannels.Opacity | StyleChannels.Transform, 250) };
        var box = new Primitives.Box(new BoxStyle
        {
            Transition = Over(StyleChannels.Opacity, 100),
            Populated = populated ? look : null,
            Scrolled = populated ? null : look,
            Pressed = new StyleDiff { Opacity = 1, Transition = Over(StyleChannels.Opacity, 40) },
        });

        var css = CssOf(new Simulated(SimulatedState.Pressed, new Control(box, populated: true)));

        var glides = css.Split('}').Where(rule => rule.Contains(selector) && rule.Contains("{--eq-glide-"))
            .Select(rule => rule[(rule.LastIndexOf('{') + 1)..]);
        glides.Should().BeEquivalentTo($"--eq-glide-opacity:{Ms(40)} {Linear}", $"--eq-glide-transform:{Ms(250)} {Linear}");
    }

    [Fact]
    public void APinnedHeadersScrolledStyle_StatesItsMotion()
    {
        var css = CssOf(new Pinned(new Primitives.Box(default))
        {
            Transition = Over(StyleChannels.Colors, 100),
            ScrolledStyle = new StyleDiff { Background = Theme.Surface, Transition = Over(StyleChannels.Colors, 400) },
        });

        css.Should().Contain($"{{--eq-glide-colors:{Ms(100)} {Linear}}}").And.Contain("background-color var(--eq-glide-colors)")
            .And.Contain($"--eq-glide-colors:{Ms(400)}");
    }

    [Fact]
    public void AnAnchoredPanel_FadesOnOneMotionAndMovesOnAnother()
    {
        var css = CssOf(new Anchored(new Primitives.Box(default), new Primitives.Box(default),
            motion: Over(StyleChannels.Opacity, 100).And(Over(StyleChannels.Transform, 300))));

        css.Should().Contain($"{{transition:opacity {Ms(100)} {Linear}, transform {Ms(300)} {Linear}, visibility {Ms(100)} {Linear}}}");
    }

    /// <summary>Every property a transition list can write belongs to one family of channels, so an entry over
    /// <see cref="StyleChannels.All"/> covers it (#2728).</summary>
    [Fact]
    public void EveryPropertyAListCanWrite_BelongsToOneFamily()
    {
        var families = new[] { StyleChannels.Colors, StyleChannels.Opacity, StyleChannels.Transform, StyleChannels.Shadow, StyleChannels.Filters, StyleChannels.Size, StyleChannels.Corners };
        var written = TokenCss.Glided.Concat(TokenCss.GlidedType).Append(TokenCss.GlidedOutline).ToList();

        written.Select(entry => entry.Property).Should().OnlyHaveUniqueItems();
        written.Should().OnlyContain(entry => families.Contains(entry.Channel));
        var all = System.Text.RegularExpressions.Regex.Matches(TokenCss.Transition(TransitionSpec.All()), "(?:^|, )([a-z-]+) calc")
            .Select(match => match.Groups[1].Value);
        all.Should().Equal(TokenCss.Glided.Select(entry => entry.Property));
    }
}
