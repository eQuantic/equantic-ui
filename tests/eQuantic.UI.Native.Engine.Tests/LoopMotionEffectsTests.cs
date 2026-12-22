using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A loop scales and fades as well as slides, runs in turn and back and forth, on the simulation a value that animates
/// moves on (#713). Every test pins an exact time, and each one fails with the most plausible wrong change: a scale about
/// the corner, a phase in milliseconds, <c>Reverse</c> ignored, a fade on each child instead of the group, Reduce
/// Motion ignored.
/// </summary>
public class LoopMotionEffectsTests
{
    private static Box Dot(float size = 20) => new(new BoxStyle
    {
        Width = size,
        Height = size,
        Background = PhotonTheme.Instance.Colors(Variant.Primary).Base,
        CornerRadius = new CornerRadii(Radius.Full),
    });

    private static (DisplayList List, bool Active) RenderAt(VisualNode root, float timeMs, bool reducedMotion = false)
    {
        var builder = new DisplayListBuilder();
        var frame = PhotonRealizer.Realize(root, 200, 40, PhotonTheme.Instance,
            TestSettings.Light with { ReducedMotion = reducedMotion }, builder, timeMs: timeMs);
        return (builder.Build(), frame.HasActiveMotion);
    }

    private static DrawCommand[] Fills(DisplayList list) =>
        list.Commands.ToArray().Where(c => c.Kind == DrawCommandKind.FillRRect).ToArray();

    private static float[] LayerAlphas(DisplayList list) =>
        list.Commands.ToArray().Where(c => c.Kind == DrawCommandKind.BeginLayer).Select(c => c.StrokeWidth).ToArray();

    private static Point Centre(Rect rect) => new(rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2));

    [Fact]
    public void ADotThatPulses_IsScaledAboutItsCentre()
    {
        var (list, active) = RenderAt(new LoopMotion(Dot(), LoopEffect.Scale, 1, 2, 1000), timeMs: 250);

        var fill = Fills(list).Single();
        active.Should().BeTrue("a loop on screen keeps the frame active");
        fill.Transform.M11.Should().BeApproximately(1.25f, 1e-5f, "a quarter of a linear period from 1 to 2");
        fill.Transform.M22.Should().BeApproximately(1.25f, 1e-5f);
        var centre = Centre(fill.Shape.Rect);
        var drawn = fill.Transform.Transform(centre);
        drawn.X.Should().BeApproximately(centre.X, 1e-3f, "the scale is about the node's centre, as CSS's transform-origin");
        drawn.Y.Should().BeApproximately(centre.Y, 1e-3f);
    }

    /// <summary>
    /// Every frame of a pulse draws a round dot about one point, at the size the curve gives, and so does the clip of a
    /// round box that clips. The dot lands on whole device pixels where it rests (#1344), and the scale moves it from
    /// there: snapped again at every size, it grew in jumps of a pixel, was oval by one and left its centre by half.
    /// </summary>
    [Theory]
    [InlineData(10f, 20f)]
    [InlineData(10.5f, 21f)]
    public void ADotThatPulses_StaysRoundAndCentred_InEveryFrame(float inset, float centre)
    {
        var clipped = new Box(new BoxStyle
        {
            Width = 20,
            Height = 20,
            CornerRadius = new CornerRadii(Radius.Full),
            Clip = true,
        }, Dot());
        // Ten from the corner, so the dot is whole on the 40 tall page at every size. Half a pixel further it rests on
        // the next whole one, as Chrome rests a circle, and pulses about the centre it has there.
        var page = new Box(new BoxStyle { Padding = EdgeInsets.All(inset) }, new LoopMotion(clipped, LoopEffect.Scale, 1, 1.5f, 1000));
        foreach (var timeMs in Enumerable.Range(1, 59).Select(frame => frame * 1000f / 60))
        {
            var scale = 1 + (timeMs / 2000);
            var (list, _) = RenderAt(page, timeMs);

            var fill = Fills(list).Single();
            var drawn = fill.Transform.TransformBounds(fill.Shape.Rect);
            foreach (var (what, rect) in new[] { ("the dot", drawn), ("its clip", fill.Clip!.Value.Rect) })
            {
                rect.Width.Should().BeApproximately(20 * scale, 1e-2f, $"{what} is as wide as the curve says at {timeMs} ms");
                rect.Height.Should().BeApproximately(20 * scale, 1e-2f, $"{what} is as tall as it is wide at {timeMs} ms");
                Centre(rect).X.Should().BeApproximately(centre, 1e-2f, $"{what} keeps its centre at {timeMs} ms");
                Centre(rect).Y.Should().BeApproximately(centre, 1e-2f, $"{what} keeps its centre at {timeMs} ms");
            }
        }
    }

    [Fact]
    public void ADotInAColumn_PulsesAboutItsOwnCentre_NotTheColumns()
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(new LoopMotion(Dot(), LoopEffect.Scale, 1, 2, 1000));

        var (list, _) = RenderAt(column, timeMs: 500);

        var fill = Fills(list).Single();
        var drawn = fill.Transform.Transform(Centre(fill.Shape.Rect));
        drawn.X.Should().BeApproximately(10, 1e-3f, "the dot is 20 wide in a column of 200");
        drawn.Y.Should().BeApproximately(10, 1e-3f);
    }

    /// <summary>A loop and a mask change what is drawn and not where: a child that takes the width it is given takes it
    /// through them, from a box (block stretch) and from a column (flex stretch), as it does alone.</summary>
    [Fact]
    public void AChildThatTakesTheWidthItIsGiven_TakesItThroughALoopAndAMask()
    {
        var context = new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance);
        Text Centred() => new("Live", TypeRole.Label) { Align = TextAlignment.Center };
        VisualNode[] wrappers =
        [
            Centred(),
            new LoopMotion(Centred(), LoopEffect.Fade, 0.3f, 1, 900),
            new OpacityMask(new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), Centred()),
        ];

        foreach (var wrapper in wrappers)
        {
            var column = new Column(gap: 0) { Width = SizeValue.Fixed(600) };
            column.Add(wrapper);
            LayoutEngine.Layout(column, 800, 400, context).Children[0].Bounds.Width.Should().Be(600, wrapper.NodeKind);
            LayoutEngine.Layout(new Box(new BoxStyle { Width = 600 }, wrapper), 800, 400, context)
                .Children[0].Bounds.Width.Should().Be(600, wrapper.NodeKind);
        }
    }

    [Fact]
    public void ARingThatGrowsAndFades_IsTwoLoopsOneInsideTheOther()
    {
        var ring = new LoopMotion(new LoopMotion(Dot(), LoopEffect.Scale, 1, 2, 1000), LoopEffect.Fade, 0.6f, 0, 1000);

        var (list, _) = RenderAt(ring, timeMs: 500);

        LayerAlphas(list).Should().ContainSingle().Which.Should().BeApproximately(0.3f, 1e-5f);
        Fills(list).Single().Transform.M11.Should().BeApproximately(1.5f, 1e-5f);
    }

    [Fact]
    public void AReversingLoop_ComesBackOnItsWayBack()
    {
        var (list, _) = RenderAt(
            new LoopMotion(Dot(), LoopEffect.Scale, 1, 2, 1000, repeat: AnimationRepeat.Reverse), timeMs: 1250);

        Fills(list).Single().Transform.M11.Should().BeApproximately(1.75f, 1e-5f,
            "a quarter into the second period of a reversing loop is three quarters of the way, coming back");
    }

    [Fact]
    public void ThreeDotsFadeInTurn_ByTheirPhase()
    {
        var row = new Row(gap: Space.S1);
        foreach (var phase in new[] { 0f, 1f / 3, 2f / 3 })
            row.Add(new LoopMotion(Dot(8), LoopEffect.Fade, 0.3f, 1, 900, repeat: AnimationRepeat.Reverse, phase: phase));

        var (list, _) = RenderAt(row, timeMs: 0);

        var alphas = LayerAlphas(list);
        alphas.Should().HaveCount(3);
        alphas[0].Should().BeApproximately(0.3f, 1e-5f);
        alphas[1].Should().BeApproximately(0.3f + (0.7f / 3), 1e-4f, "a third of the period ahead");
        alphas[2].Should().BeApproximately(0.3f + (0.7f * 2 / 3), 1e-4f, "two thirds of the period ahead");
    }

    [Fact]
    public void TheLoopAndTheSimulation_Agree()
    {
        var loop = new LoopMotion(Dot(), LoopEffect.Fade, 0, 1, 400, Curve.Standard, AnimationRepeat.Reverse, phase: 0.25f);

        var (list, _) = RenderAt(loop, timeMs: 650);

        var expected = new CurveSimulation(0, 1, 400, Curve.Standard, AnimationRepeat.Reverse).X(0.75);
        expected.Should().BeInRange(0.01, 0.99, "the time is one the curve, the direction and the phase all change");
        LayerAlphas(list).Should().ContainSingle().Which.Should().BeApproximately((float)expected, 1e-5f);
    }

    [Fact]
    public void AFade_CompositesTheSubtreeAsOneGroup()
    {
        var pair = new Stack();
        pair.Add(Dot());
        pair.Add(Dot(10));

        var (list, _) = RenderAt(new LoopMotion(pair, LoopEffect.Fade, 0.5f, 1, 1000), timeMs: 0);

        var commands = list.Commands.ToArray();
        LayerAlphas(list).Should().ContainSingle("one layer over both children, so where they overlap they never blend twice");
        var begin = Array.FindIndex(commands, c => c.Kind == DrawCommandKind.BeginLayer);
        var end = Array.FindIndex(commands, c => c.Kind == DrawCommandKind.EndLayer);
        commands.Select((c, i) => (c, i)).Where(x => x.c.Kind == DrawCommandKind.FillRRect)
            .Should().OnlyContain(x => x.i > begin && x.i < end, "both children paint inside the group");
    }

    [Fact]
    public void AScaleOfNothing_DrawsNothing()
    {
        var (list, active) = RenderAt(new LoopMotion(Dot(), LoopEffect.Scale, 0, 1, 1000), timeMs: 0);

        Fills(list).Should().BeEmpty();
        active.Should().BeTrue("the loop still moves, and grows from nothing in the frames that follow");
    }

    [Fact]
    public void APulseUnderReduceMotion_ShowsTheDotAlone_AndAsksForNoFrame()
    {
        var row = new Row(gap: Space.S1);
        row.Add(Dot());
        row.Add(new LoopMotion(new LoopMotion(Dot(), LoopEffect.Scale, 1, 2, 1000, hideAtRest: true),
            LoopEffect.Fade, 0.6f, 0, 1000, hideAtRest: true));

        var (list, active) = RenderAt(row, timeMs: 500, reducedMotion: true);

        Fills(list).Should().ContainSingle("the dot is drawn and the ring is not");
        LayerAlphas(list).Should().BeEmpty();
        active.Should().BeFalse("a still frame asks for no other");
    }

    [Theory]
    [InlineData(LoopEffect.SlideX)]
    [InlineData(LoopEffect.Scale)]
    [InlineData(LoopEffect.Fade)]
    public void ALoopUnderReduceMotion_DrawsItsChildAsItIs(LoopEffect effect)
    {
        var (list, active) = RenderAt(new LoopMotion(Dot(), effect, 0.5f, 0.8f, 1000), timeMs: 300, reducedMotion: true);

        Fills(list).Single().Transform.Should().Be(Matrix2D.Identity, "unmoved and unscaled");
        LayerAlphas(list).Should().BeEmpty("opaque");
        active.Should().BeFalse();
    }

    [Fact]
    public void AHostSteppedInTime_FollowsTheLoop_AndStillsItTheFrameReduceMotionTurnsOn()
    {
        var host = new PhotonHost(new LoopMotion(Dot(), LoopEffect.Fade, 0.2f, 1, 800), PhotonTheme.Instance,
            TestSettings.Light, 200, 40);

        float? AlphaAt(float timeMs)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, timeMs);
            var alphas = LayerAlphas(builder.Build());
            return alphas.Length == 0 ? null : alphas.Single();
        }

        AlphaAt(0).Should().BeApproximately(0.2f, 1e-5f);
        AlphaAt(200).Should().BeApproximately(0.4f, 1e-5f);
        AlphaAt(600).Should().BeApproximately(0.8f, 1e-5f);
        host.NeedsRender.Should().BeTrue();

        host.Settings = TestSettings.Light with { ReducedMotion = true };
        AlphaAt(616).Should().BeNull("the frame on which the setting changes draws the child opaque");
        host.NeedsRender.Should().BeFalse();

        host.Settings = TestSettings.Light;
        AlphaAt(1000).Should().BeApproximately(0.4f, 1e-5f, "the loop runs on the host's clock again");
    }

    [Fact]
    public void ALoopThatDoesNotRepeat_IsRefused()
    {
        var made = () => new LoopMotion(Dot(), LoopEffect.Fade, 0, 1, 900, repeat: AnimationRepeat.None);

        made.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("repeat");
    }

    [Theory]
    [InlineData(-0.01f)]
    [InlineData(1f)]
    [InlineData(float.NaN)]
    public void APhaseOutsideItsPeriod_IsRefused(float phase)
    {
        var made = () => new LoopMotion(Dot(), LoopEffect.Fade, 0, 1, 900, phase: phase);

        made.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("phase");
    }
}
