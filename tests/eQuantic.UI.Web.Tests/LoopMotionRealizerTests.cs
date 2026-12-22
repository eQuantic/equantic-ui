using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The animation system's web half (spec §06, slice 1): LoopMotion lowers to a layout-transparent
/// div driving the GENERATED <c>eq-slide-x</c> keyframes — endpoints ride custom properties at the
/// style tail (fractions of the element's own width, the same base as the native realizer's offset
/// math), duration rides the animation shorthand, and <c>prefers-reduced-motion</c> statically
/// disables it in the generated stylesheet. Every string here is cross-pinned byte-for-byte with the
/// TypeScript lowering (loop-motion.spec.ts).
/// </summary>
public class LoopMotionRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    [Fact]
    public void LoopMotion_LowersToTheGeneratedKeyframeAnimation()
    {
        var node = Render(new LoopMotion(
            new Box(new BoxStyle { Width = 60, Height = 4 }),
            LoopEffect.SlideX, -0.35f, 1.05f, 1200));

        node.Tag.Should().Be("div");
        node.Attributes["class"].Should().Be("eq-loop");
        node.Attributes["style"].Should().Be(
            "width: fit-content; animation: eq-slide-x 1200ms linear infinite; --eq-loop-from: -35%; --eq-loop-to: 105%",
            "endpoints ride custom properties at the style TAIL (the TS cross-pin)");
        node.Children.Should().HaveCount(1);
    }

    [Fact]
    public void ADotThatPulses_AnimatesTheScaleKeyframes_InItsOwnUnit()
    {
        var node = Render(new LoopMotion(new Box(new BoxStyle { Width = 20, Height = 20 }), LoopEffect.Scale, 1, 2, 1000));

        node.Attributes["style"].Should().Be("width: fit-content; animation: eq-scale 1000ms linear infinite; --eq-loop-from: 1; --eq-loop-to: 2",
            "a scale's endpoints are factors, not a percentage of the width");
    }

    [Fact]
    public void ThreeDotsFadeInTurn_ByANegativeDelay_BackAndForth()
    {
        var row = new Row(gap: Space.S1);
        foreach (var phase in new[] { 0f, 1f / 3, 2f / 3 })
            row.Add(new LoopMotion(new Box(new BoxStyle { Width = 8, Height = 8 }), LoopEffect.Fade, 0.3f, 1, 900,
                repeat: AnimationRepeat.Reverse, phase: phase));

        var dots = Render(row).Children.Select(dot => dot.Attributes["style"]).ToList();

        dots.Should().Equal(
            "width: fit-content; animation: eq-fade 900ms linear infinite alternate; --eq-loop-from: 0.3; --eq-loop-to: 1",
            "width: fit-content; animation: eq-fade 900ms linear -300ms infinite alternate; --eq-loop-from: 0.3; --eq-loop-to: 1",
            "width: fit-content; animation: eq-fade 900ms linear -600ms infinite alternate; --eq-loop-from: 0.3; --eq-loop-to: 1");
    }

    [Fact]
    public void ALoopOnACurve_WritesItsControlPoints()
    {
        var node = Render(new LoopMotion(new Box(new BoxStyle { Width = 8, Height = 8 }), LoopEffect.Fade, 0, 1, 400,
            Curve.Standard, AnimationRepeat.Reverse, phase: 0.25f, hideAtRest: true));

        node.Attributes["class"].Should().Be("eq-loop eq-loop-rest-hidden");
        node.Attributes["style"].Should().Be(
            "width: fit-content; animation: eq-fade 400ms cubic-bezier(0.2, 0, 0, 1) -100ms infinite alternate; --eq-loop-from: 0; --eq-loop-to: 1");
    }

    /// <summary>The wrapper's box is the child's, since a slide moves by a percentage of it and a scale grows from its
    /// centre: a block would take the column's width, and a dot in a column would pulse about the column's centre.</summary>
    [Fact]
    public void ALoopTakesItsChildsBounds()
    {
        string StyleOf(BoxStyle child) =>
            Render(new LoopMotion(new Box(child), LoopEffect.Scale, 1, 2, 1000)).Attributes["style"]!;

        StyleOf(new BoxStyle { Width = 20, Height = 20 }).Should().StartWith("width: fit-content; animation:");
        StyleOf(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 200, Height = SizeValue.Fill })
            .Should().StartWith("width: 100%; height: 100%; max-width: 200px; animation:");
    }

    /// <summary>A child that takes the width it is given takes it through a loop and a mask: with <c>fit-content</c> a
    /// centred text inside a fade moved to the column's start. One with a width of its own keeps it, stated or by what it
    /// is, and a component is read by what it built.</summary>
    [Fact]
    public void AChildThatTakesTheWidthItIsGiven_IsGivenItThroughALoopAndAMask()
    {
        string LoopStyle(VisualNode child) =>
            Render(new LoopMotion(child, LoopEffect.Fade, 0.3f, 1, 900)).Attributes["style"]!;
        string MaskStyle(VisualNode child) =>
            Render(new OpacityMask(new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), child)).Attributes["style"]!;
        var row = new Row(gap: 0);
        row.Add(new Text("Live"));

        foreach (var given in new VisualNode[]
        {
            new Text("Live") { Align = TextAlignment.Center }, row, new Box(new BoxStyle(), new Text("Live")),
            new Hoverable(new Text("Live"), _ => { }), new Built(new Text("Live")),
        })
        {
            LoopStyle(given).Should().StartWith("animation:", given.NodeKind);
            MaskStyle(given).Should().StartWith("mask-image:", given.NodeKind);
        }

        VisualNode Dot() => new Box(new BoxStyle { Width = 8, Height = 8 });
        foreach (var own in new[] { Dot(), new Hoverable(Dot(), _ => { }), new Built(Dot()), new Pressable(Dot()) })
        {
            LoopStyle(own).Should().StartWith("width: fit-content;", own.NodeKind);
            MaskStyle(own).Should().StartWith("width: fit-content;", own.NodeKind);
        }

        LoopStyle(new Built(new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 200 })))
            .Should().StartWith("width: 100%; max-width: 200px;", "a component fills when what it built fills");
        var panel = new Built(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }));
        LoopStyle(panel).Should().StartWith("width: 100%; height: 100%;", "and on both axes: an empty one was 0 px tall");
        MaskStyle(panel).Should().StartWith("width: 100%; height: 100%;", "through a mask as well");
    }

    private sealed class Built(VisualNode child) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => child;
    }

    [Fact]
    public void ClippingBox_LowersToOverflowHidden()
    {
        var node = Render(new Box(new BoxStyle
        {
            Width = 200,
            Height = 4,
            Background = Theme.SurfaceSubtle,
            CornerRadius = new CornerRadii(Radius.Full),
            Clip = true,
        }));

        // The two properties, not the two ADJACENT — a box declares its hit-target state between
        // them now, so spanning the boundary asserted the ORDER as much as the values.
        node.Attributes["style"].Should().Contain("border-radius: 999px",
            "clip follows border-radius in the HtmlStyle property order");
        node.Attributes["style"].Should().Contain("overflow: hidden");
    }

    [Fact]
    public void GeneratedStylesheet_CarriesTheKeyframes_AndTheReduceMotionFence()
    {
        var css = ThemeStylesheet.Generate(Theme);

        css.Should().Contain(
            "@keyframes eq-slide-x { 0% { transform: translateX(var(--eq-loop-from)); } 100% { transform: translateX(var(--eq-loop-to)); } }");
        css.Should().Contain(
            "@keyframes eq-scale { 0% { transform: scale(var(--eq-loop-from)); } 100% { transform: scale(var(--eq-loop-to)); } }");
        css.Should().Contain(
            "@keyframes eq-fade { 0% { opacity: var(--eq-loop-from); } 100% { opacity: var(--eq-loop-to); } }");
        css.Should().Contain(
            "@media (prefers-reduced-motion: reduce) { .eq-loop { animation: none !important; } .eq-loop-rest-hidden { visibility: hidden; } }",
            "Reduce Motion statically replaces movement — the browser twin of PhotonHost.Settings.ReducedMotion — and "
            + "the animation it takes away is an atomic class of the same weight, in a sheet that comes after this one");
    }

    [Fact]
    public void IndeterminateProgressBar_SweepsAFlexSegmentInsideTheClippedTrack()
    {
        // One level in: the progressbar host wraps the track (spec B14).
        var track = Render(new ProgressBar()).Children[0];

        // Track: SurfaceSubtle, Radius.Full, clipping.
        track.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.SurfaceSubtle)}");
        track.Attributes["style"].Should().Contain("overflow: hidden");

        // Layer: the animated full-width wrapper.
        var layer = track.Children[0];
        layer.Attributes["class"].Should().Be("eq-loop");
        layer.Attributes["style"].Should().Contain("animation: eq-slide-x 1200ms linear infinite");
        layer.Attributes["style"].Should().EndWith("--eq-loop-from: -35%; --eq-loop-to: 105%");
        layer.Attributes["style"].Should().StartWith("width: 100%;", "the sweep is a fraction of the whole track");

        // Segment: 30% by flex weight against the 70% spacer.
        var row = layer.Children[0];
        row.Children[0].Attributes["style"].Should().Contain("flex: 300 1 0%");
        row.Children[1].Attributes["style"].Should().Contain("flex: 700 1 0%");
    }

    [Fact]
    public void DeterminateProgressBar_KeepsTheFlexWeightSplit()
    {
        var node = Render(new ProgressBar(0.64f)).Children[0];
        node.Children[0].Attributes["style"].Should().Contain("flex: 640 1 0%");
        node.Children[1].Attributes["style"].Should().Contain("flex: 360 1 0%");
        node.Attributes["style"].Should().NotContain("overflow", "a determinate track never clips");
    }
}
