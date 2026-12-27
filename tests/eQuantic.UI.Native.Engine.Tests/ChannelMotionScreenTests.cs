using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The cross-pin with the browser (#2728, #3012): the boxes of the motion row on the sample's <c>/control-states</c>
/// screen, drawn by Photon, with the numbers <c>control-states.spec.ts</c> reads off the page at the same times.
/// </summary>
public class ChannelMotionScreenTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static VariantColors Primary => Theme.Colors(Variant.Primary);

    /// <summary>One node of the screen, pressable as it is there, in the states a test says.</summary>
    private sealed class Stage(Func<VisualNode> node) : StatefulComponent
    {
        public SimulatedState State;

        public void Change(Action mutate) => SetState(mutate);

        public override VisualNode Build(ComponentContext context) =>
            new Simulated(State, new Pressable(node(), () => { }) { Label = "Stage" });
    }

    private sealed class Run
    {
        private readonly Stage _stage;
        private readonly PhotonHost _host;

        public Run(Func<VisualNode> node)
        {
            _stage = new Stage(node);
            _host = new PhotonHost(_stage, Theme, TestSettings.Light, 200, 100);
            At(0);
        }

        public DrawCommand[] At(float timeMs)
        {
            var builder = new DisplayListBuilder();
            _host.RenderFrame(builder, timeMs);
            return builder.Build().Commands.ToArray();
        }

        public void Turn(SimulatedState state, float timeMs)
        {
            _stage.Change(() => _stage.State = state);
            At(timeMs);
        }

        public void Change(Action mutate, float timeMs)
        {
            _stage.Change(mutate);
            At(timeMs);
        }
    }

    private static DrawCommand Fill(DrawCommand[] commands) => commands.First(c => c.Kind == DrawCommandKind.FillRRect);

    private static float Alpha(DrawCommand[] commands) =>
        commands.FirstOrDefault(c => c.Kind == DrawCommandKind.BeginLayer) is { Kind: DrawCommandKind.BeginLayer } layer
            ? layer.StrokeWidth
            : 1f;

    private static Run InAndBack() => new(() => ControlStatesScreen.InAndBack(Theme, Primary));

    [Fact]
    public void TheColoursAndTheCorners_EachTakeTheirOwnTime()
    {
        var moved = false;
        var run = new Run(() => ControlStatesScreen.TwoMotions(Theme, Primary, moved));
        run.Change(() => moved = true, 1000);

        var colourDone = Fill(run.At(1100));
        colourDone.Paint.Color.Should().Be(Primary.Base.Light, "the colours take 100 ms");
        colourDone.Shape.Radii.TopLeft.Should().BeLessThan(20, "and the corners 400");
        Fill(run.At(1400)).Shape.Radii.TopLeft.Should().BeApproximately(20, 0.01f);
    }

    [Fact]
    public void IntoAStateOnTheStatesMotion_AndOutOfItOnTheBoxs()
    {
        var run = InAndBack();
        run.Turn(SimulatedState.Hovered, 1000);
        Alpha(run.At(1200)).Should().BeApproximately(0.7f, 0.001f, "half way in, of 400 ms");
        run.At(1400);

        run.Turn(SimulatedState.Hovered | SimulatedState.Pressed, 2000);
        var half = Fill(run.At(2100)).Paint.Color;
        var (rest, pressed) = (Primary.Base.Light, Theme.TextPrimary.Light);
        half.R.Should().BeCloseTo((byte)((rest.R + pressed.R) / 2), 1, "half way into the press, of 200 ms");
        half.B.Should().BeCloseTo((byte)((rest.B + pressed.B) / 2), 1);
        run.At(2200);

        run.Turn(SimulatedState.Hovered, 3000);
        Fill(run.At(3100)).Paint.Color.Should().Be(rest, "the press leaves on the box's 100 ms");

        run.Turn(SimulatedState.None, 4000);
        Alpha(run.At(4050)).Should().BeApproximately(0.7f, 0.001f, "half way out, of 100 ms");
    }

    [Fact]
    public void AGlideTurnedRound_ReadsAsTheBrowserSeeksIt()
    {
        var run = InAndBack();
        run.Turn(SimulatedState.Hovered, 1000);
        Alpha(run.At(1100)).Should().BeApproximately(0.55f, 0.001f);
        run.Turn(SimulatedState.None, 1100);
        Alpha(run.At(1100)).Should().BeApproximately(0.55f, 0.001f);
        Alpha(run.At(1112.5f)).Should().BeApproximately(0.475f, 0.001f);
        run.Turn(SimulatedState.Hovered, 1112.5f);
        Alpha(run.At(1112.5f + 175)).Should().BeApproximately(0.7375f, 0.001f, "half of 350 ms back in");
    }

    [Fact]
    public void ASurfaceWhoseChannelsAllSnap_ShowsAStateAtOnce()
    {
        var run = new Run(() => ControlStatesScreen.AtOnce(Theme, Primary));
        run.Turn(SimulatedState.Hovered, 1000);
        Fill(run.At(1000)).Paint.Color.Should().Be(Theme.TextPrimary.Light);
    }
}
