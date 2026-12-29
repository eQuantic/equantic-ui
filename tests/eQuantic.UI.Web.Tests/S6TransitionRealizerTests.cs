using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Spec S6 style transitions (parity pair of the TS lowering's transitionValue): the channel →
/// property mapping and the emitted string are the LITERAL contract — SSR writes these declarations
/// and hydration re-derives them, so the two sides must agree byte-for-byte.
/// </summary>
public class S6TransitionRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static string? TransitionOf(BoxStyle style) =>
        WebRealizer.Lower(new Primitives.Box(style), Theme).Style!.Transition;

    [Fact]
    public void NoTransition_EmitsNothing_TheChangeSnaps()
    {
        TransitionOf(new BoxStyle { Background = Theme.Surface }).Should().BeNull();
    }

    [Fact]
    public void Colors_CoversEveryColorProperty_IncludingTheGradientLayer()
    {
        TransitionOf(new BoxStyle { Transition = TransitionSpec.Colors(150) })
            .Should().Be(
                "background-color calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), "
                + "background-image calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), "
                + "border-color calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), "
                + "color calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), "
                + "fill calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), "
                + "stroke calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)");
    }

    [Fact]
    public void Channels_CombineInTheDeclaredOrder()
    {
        TransitionOf(new BoxStyle
        {
            Transition = new TransitionSpec(StyleChannels.Opacity | StyleChannels.Transform, 200),
        }).Should().Be(
            "opacity calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), transform calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)");
    }

    [Fact]
    public void Filters_CoverBothTheElementAndBackdropBlur()
    {
        TransitionOf(new BoxStyle { Transition = new TransitionSpec(StyleChannels.Filters, 300) })
            .Should().Be(
                "filter calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), backdrop-filter calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)");
    }

    [Fact]
    public void Delay_RidesTheThirdSlot_OnlyWhenSet()
    {
        TransitionOf(new BoxStyle
        {
            Transition = new TransitionSpec(StyleChannels.Opacity, 100, 40) { Easing = Curve.Decelerate },
        }).Should().Be("opacity calc(100ms * var(--eq-motion, 1)) cubic-bezier(0, 0, 0, 1) calc(40ms * var(--eq-motion, 1))");
    }

    /// <summary>A curve a component makes, its points written in four places, as the TS lowering
    /// writes the browser's record of it (s6-transition.spec.ts pins the same literal, #518).</summary>
    [Fact]
    public void ACurveMadeInCode_WritesItsOwnControlPoints()
    {
        TransitionOf(new BoxStyle
        {
            Transition = new TransitionSpec(StyleChannels.Opacity, 150) { Easing = new Curve(0.2f, 0.9f, 0.3f, 1.25f) },
        }).Should().Be("opacity calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0.9, 0.3, 1.25)");
    }

    [Fact]
    public void Size_IsTheMorphChannel()
    {
        TransitionOf(new BoxStyle { Transition = new TransitionSpec(StyleChannels.Size, 320) })
            .Should().StartWith("width calc(320ms * var(--eq-motion, 1))").And.Contain("max-width calc(320ms * var(--eq-motion, 1))");
    }

    [Fact]
    public void Transition_RidesTheAtomicPipeline()
    {
        var sink = new StyleSink();
        WebRealizer.Lower(
            new Primitives.Box(new BoxStyle { Transition = new TransitionSpec(StyleChannels.Opacity, 200) }),
            Theme, TypeScale.None, sink);

        sink.Css.Should().Contain("{transition:opacity calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)}");
    }

    [Fact]
    public void AGradientsMiddleStop_LandsAtItsOffset()
    {
        var element = WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Background = Brush.Linear(GradientDirection.ToBottomRight,
                Theme.Surface, new GradientStop(Theme.SurfaceSubtle, 0.4f), Theme.Background),
        }), Theme);

        element.Style!.BackgroundImage.Should().Contain("40%",
            "the midpoint carries its own position, like the design system's from/via/to triples");
        element.Style.BackgroundImage.Should().StartWith("linear-gradient(to bottom right,");
    }

    /// <summary>A change to or from a fill that is not one colour applies at once (#2528). CSS takes the transition from
    /// the style arrived at, so the box leaves <c>background-color</c> out whether the other fill is at rest or in a state,
    /// which covers entering and leaving it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFillThatIsNotOneColour_LeavesTheColourOutOfTheTransition(bool atRest)
    {
        Brush gradient = Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.Background);
        var box = new BoxStyle
        {
            Background = atRest ? gradient : Theme.Surface,
            Hover = new StyleDiff { Background = atRest ? Theme.Surface : gradient },
            Transition = TransitionSpec.Colors(150),
        };

        TransitionOf(box).Should().StartWith("background-image calc(150ms * var(--eq-motion, 1))")
            .And.NotContain("background-color");
    }

    /// <summary>A box with no transition of its own says so where a state swaps its fill: the theme's sheet glides
    /// <c>background-color</c> on the first child of a pressable.</summary>
    [Fact]
    public void AStateThatSwapsTheFillOfABoxWithNoTransition_SaysTheColourDoesNotGlide()
    {
        TransitionOf(new BoxStyle
        {
            Background = Theme.Surface,
            Pressed = new StyleDiff { Background = Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.Background) },
        }).Should().Be("background-color 0s");
        TransitionOf(new BoxStyle { Background = Theme.Surface, Pressed = new StyleDiff { Background = Theme.Background } })
            .Should().BeNull("a colour to a colour takes the theme's glide");
    }

    [Fact]
    public void MaxLines_TwoOrMore_ClampsInsteadOfEllipsingOneLine()
    {
        // A grid of cards stays on one baseline only if the copy it does not control is clamped —
        // a registry description, a user's bio. (One line keeps the nowrap+ellipsis form.)
        var css = WebRealizer.Lower(new Primitives.Text("long", TypeRole.BodyM) { MaxLines = 2 }, Theme)
            .Style!.ToCssString();

        css.Should().Contain("display: -webkit-box")
            .And.Contain("-webkit-box-orient: vertical")
            .And.Contain("-webkit-line-clamp: 2")
            .And.Contain("overflow: hidden");
        css.Should().NotContain("white-space: nowrap");
    }

    [Fact]
    public void AGradientWithNoOffsets_WritesNone()
    {
        var element = WebRealizer.Lower(new Primitives.Box(new BoxStyle
        {
            Background = Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.Background),
        }), Theme);

        element.Style!.BackgroundImage.Should().NotContain("%");
    }
}
