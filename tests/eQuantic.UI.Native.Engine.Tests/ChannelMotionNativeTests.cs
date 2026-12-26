using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Each channel of a box on its own motion (#2728), and into each look on that look's motion (#3012), on Photon: frames at
/// fixed times. Every curve here is linear, so a fraction of the time is the same fraction of the way.
/// </summary>
public class ChannelMotionNativeTests
{
    private static readonly Curve Linear = new(0, 0, 1, 1);
    private static readonly ColorToken Red = new(new Color(200, 0, 0, 255));
    private static readonly ColorToken Blue = new(new Color(0, 0, 200, 255));

    private static TransitionSpec Over(StyleChannels channels, float ms) => new(channels, ms) { Easing = Linear };

    /// <summary>One box a test changes between frames, in the states it says.</summary>
    private sealed class Stage : StatefulComponent
    {
        public BoxStyle Style = new() { Width = 100, Height = 40, Background = Red };
        public SimulatedState State;

        public void Change(Action mutate) => SetState(mutate);

        public override VisualNode Build(ComponentContext context) =>
            new Simulated(State, new Pressable(new Box(Style), () => { }) { Label = "Stage" });
    }

    private sealed class Run
    {
        private readonly PhotonHost _host;

        public Run(BoxStyle style, SimulatedState state = SimulatedState.None)
        {
            Stage = new Stage { Style = style, State = state };
            _host = new PhotonHost(Stage, PhotonTheme.Instance, TestSettings.Light, 200, 100);
            At(0);
        }

        public Stage Stage { get; }

        public DrawCommand[] At(float timeMs)
        {
            var builder = new DisplayListBuilder();
            _host.RenderFrame(builder, timeMs);
            return builder.Build().Commands.ToArray();
        }

        public void Turn(SimulatedState state, float timeMs)
        {
            Stage.Change(() => Stage.State = state);
            At(timeMs);
        }
    }

    private static DrawCommand Fill(DrawCommand[] commands) => commands.Last(c => c.Kind == DrawCommandKind.FillRRect);

    private static float Alpha(DrawCommand[] commands) =>
        commands.FirstOrDefault(c => c.Kind == DrawCommandKind.BeginLayer) is { Kind: DrawCommandKind.BeginLayer } layer
            ? layer.StrokeWidth
            : 1f;

    private static BoxStyle Plain(TransitionSpec? transition = null) =>
        new() { Width = 100, Height = 40, Background = Red, Transition = transition };

    [Fact]
    public void TheColoursAndTheCorners_EachTakeTheirOwnTime()
    {
        var run = new Run(Plain(Over(StyleChannels.Colors, 100).And(Over(StyleChannels.Corners, 400))));
        run.Stage.Change(() => run.Stage.Style = run.Stage.Style with { Background = Blue, CornerRadius = new CornerRadii(16) });
        run.At(1000);

        var half = Fill(run.At(1050));
        half.Paint.Color.Should().Be(new Color(100, 0, 100, 255));
        half.Shape.Radii.TopLeft.Should().BeApproximately(2, 0.01f);

        var settled = Fill(run.At(1100));
        settled.Paint.Color.Should().Be(Blue.Light);
        settled.Shape.Radii.TopLeft.Should().BeApproximately(4, 0.01f);
        Fill(run.At(1400)).Shape.Radii.TopLeft.Should().Be(16);
    }

    [Fact]
    public void TheCornersAlone_GlideWhileTheRestSnaps()
    {
        var run = new Run(Plain(Over(StyleChannels.Corners, 100)));
        run.Stage.Change(() => run.Stage.Style = run.Stage.Style with
        {
            Background = Blue, Width = 180, CornerRadius = new CornerRadii(16),
        });

        var first = Fill(run.At(1000));
        first.Paint.Color.Should().Be(Blue.Light, "no entry names the colours");
        first.Shape.Rect.Width.Should().Be(180, "corners are a part of the size, and cover nothing else of it");
        Fill(run.At(1050)).Shape.Radii.TopLeft.Should().BeApproximately(8, 0.01f);
    }

    [Fact]
    public void OneMotionForEverything_AndAnotherForTheColours()
    {
        var run = new Run(Plain(Over(StyleChannels.All, 400).And(Over(StyleChannels.Colors, 100))));
        run.Stage.Change(() => run.Stage.Style = run.Stage.Style with { Background = Blue, Width = 180 });
        run.At(1000);

        var half = Fill(run.At(1050));
        half.Paint.Color.Should().Be(new Color(100, 0, 100, 255));
        half.Shape.Rect.Width.Should().BeApproximately(110, 0.01f);
    }

    private static BoxStyle Hovering(StyleDiff hover, TransitionSpec? rest = null) =>
        new() { Width = 100, Height = 40, Background = Red, Opacity = 0.2f, Transition = rest, Hover = hover };

    [Fact]
    public void TheWayInTakesTheStatesMotion_AndTheWayOutTheBoxs()
    {
        var run = new Run(Hovering(
            new StyleDiff { Opacity = 1, Transition = Over(StyleChannels.Opacity, 400) }, Over(StyleChannels.Opacity, 100)));
        run.Turn(SimulatedState.Hovered, 1000);
        Alpha(run.At(1200)).Should().BeApproximately(0.6f, 0.001f, "half of 400 ms");
        Alpha(run.At(1400)).Should().Be(1);

        run.Turn(SimulatedState.None, 2000);
        Alpha(run.At(2050)).Should().BeApproximately(0.6f, 0.001f, "half of 100 ms");
    }

    [Fact]
    public void ABoxThatStatesNoMotionAtRest_GlidesIntoTheStateAndSnapsBack()
    {
        var run = new Run(Hovering(new StyleDiff
        {
            Opacity = 1, Background = Blue, Transition = Over(StyleChannels.Colors | StyleChannels.Opacity, 400),
        }));
        run.Turn(SimulatedState.Hovered, 1000);
        var half = run.At(1200);
        Alpha(half).Should().BeApproximately(0.6f, 0.001f);
        Fill(half).Paint.Color.Should().Be(new Color(100, 0, 100, 255));

        run.At(1400);
        run.Turn(SimulatedState.None, 2000);
        var back = run.At(2001);
        Alpha(back).Should().Be(0.2f);
        Fill(back).Paint.Color.Should().Be(Red.Light);
    }

    [Fact]
    public void APressUnderAHover_TakesThePresssMotion_AndTheWayBackTheHovers()
    {
        var run = new Run(Hovering(new StyleDiff { Opacity = 0.6f, Transition = Over(StyleChannels.Opacity, 400) }) with
        {
            Pressed = new StyleDiff { Opacity = 1, Transition = Over(StyleChannels.Opacity, 100) },
        });
        run.Turn(SimulatedState.Hovered, 1000);
        run.At(1400);
        run.Turn(SimulatedState.Hovered | SimulatedState.Pressed, 2000);
        Alpha(run.At(2050)).Should().BeApproximately(0.8f, 0.001f, "half of the press's 100 ms");
        run.At(2100);

        run.Turn(SimulatedState.Hovered, 3000);
        Alpha(run.At(3200)).Should().BeApproximately(0.8f, 0.001f, "half of the hover's 400 ms");
    }

    [Fact]
    public void AStatesMotionKeepsTheChannelsItDoesNotName()
    {
        var run = new Run(Hovering(
            new StyleDiff { Opacity = 1, Background = Blue, Transition = Over(StyleChannels.Opacity, 400) },
            Over(StyleChannels.Colors, 100)));
        run.Turn(SimulatedState.Hovered, 1000);
        var frame = run.At(1050);
        Fill(frame).Paint.Color.Should().Be(new Color(100, 0, 100, 255), "the colours keep the box's 100 ms");
        Alpha(frame).Should().BeApproximately(0.3f, 0.001f, "the opacity takes the state's 400 ms");
    }

    [Fact]
    public void AStatesSize_TransformAndShadow_TakeTheStatesMotion()
    {
        var run = new Run(Plain() with
        {
            Hover = new StyleDiff
            {
                Width = 180,
                Transform = Transform2D.Translate(40),
                Elevation = 3,
                Transition = Over(StyleChannels.All, 400),
            },
        });
        var at = run.At(10);
        var left = Fill(at).Transform.Transform(new Point(Fill(at).Shape.Rect.X, 0)).X;

        run.Turn(SimulatedState.Hovered, 1000);
        var half = Fill(run.At(1200));
        half.Shape.Rect.Width.Should().BeApproximately(140, 0.01f);
        // The box stands in a slot of its resting size, centred, so the wider rectangle starts earlier by half of what it grew.
        half.Transform.Transform(new Point(half.Shape.Rect.X, 0)).X.Should().BeApproximately(left + 20 - 20, 0.01f);
        run.At(1200).Should().Contain(c => c.Kind == DrawCommandKind.ShadowRRect);
    }

    [Fact]
    public void ASnapInAState_ChangesAtOnce()
    {
        var run = new Run(Hovering(
            new StyleDiff { Opacity = 1, Transition = TransitionSpec.Snap() }, Over(StyleChannels.Opacity, 100)));
        run.Turn(SimulatedState.Hovered, 1000);
        Alpha(run.At(1001)).Should().Be(1);
        run.Turn(SimulatedState.None, 2000);
        Alpha(run.At(2050)).Should().BeApproximately(0.6f, 0.001f, "the way out takes the box's motion");
    }

    /// <summary>A button of Material's, in the states it says.</summary>
    private sealed class Ask : StatefulComponent
    {
        public SimulatedState State;

        public void Change(Action mutate) => SetState(mutate);

        public override VisualNode Build(ComponentContext context) => new Simulated(State, new eQuantic.UI.Components.Button("Save"));
    }

    [Fact]
    public void AMaterialButton_FocusesAndHovers_AsComposeDoes()
    {
        var theme = MaterialTheme.Instance;
        var primary = theme.Colors(Variant.Primary);
        var ask = new Ask();
        var host = new PhotonHost(ask, theme, TestSettings.Light, 200, 100);
        DrawCommand[] At(float timeMs)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, timeMs);
            return builder.Build().Commands.ToArray();
        }
        void Turn(SimulatedState state, float timeMs)
        {
            ask.Change(() => ask.State = state);
            At(timeMs);
        }
        static Color Container(DrawCommand[] commands) =>
            commands.First(c => c.Kind == DrawCommandKind.FillRRect).Paint.Color;
        static Color Between(Color from, Color to, float t) => new(
            (byte)MathF.Round(from.R + (to.R - from.R) * t), (byte)MathF.Round(from.G + (to.G - from.G) * t),
            (byte)MathF.Round(from.B + (to.B - from.B) * t), (byte)MathF.Round(from.A + (to.A - from.A) * t));

        var rest = Container(At(0));
        var focused = primary.OnBase.WithOpacity(0.1f).Over(primary.Base).Light;
        Turn(SimulatedState.Focused, 1000);
        Container(At(1022.5f)).Should().Be(Between(rest, focused, 0.5f), "half of 45 ms into a focus");
        At(1045);

        Turn(SimulatedState.None, 2000);
        Container(At(2007.5f)).Should().Be(Between(focused, rest, 0.5f), "half of 15 ms out of it");
        At(2015);

        Turn(SimulatedState.Hovered, 3000);
        var half = At(3060).First(c => c.Kind == DrawCommandKind.ShadowRRect);
        At(3120);
        var full = At(3121).First(c => c.Kind == DrawCommandKind.ShadowRRect);
        var eased = new Curve(0.4f, 0, 0.2f, 1).Ease(0.5f);
        half.Paint.GradientEnd.X.Should().BeApproximately(full.Paint.GradientEnd.X * eased, 0.01f,
            "the elevation is half way through 120 ms on (0.4, 0, 0.2, 1)");
    }

    /// <summary>A glide turned round takes the part of its time it has gone (CSS's reversing shortening factor).</summary>
    [Fact]
    public void AGlideTurnedRound_TakesThePartOfItsTimeItHasGone()
    {
        var run = new Run(Hovering(
            new StyleDiff { Opacity = 1, Transition = Over(StyleChannels.Opacity, 400) }, Over(StyleChannels.Opacity, 100)));
        run.Turn(SimulatedState.Hovered, 1000);
        Alpha(run.At(1100)).Should().BeApproximately(0.4f, 0.001f);
        run.Turn(SimulatedState.None, 1100);
        Alpha(run.At(1100)).Should().BeApproximately(0.4f, 0.001f);
        Alpha(run.At(1112.5f)).Should().BeApproximately(0.3f, 0.001f, "a quarter of 100 ms");
        Alpha(run.At(1125)).Should().BeApproximately(0.2f, 0.001f);
    }

    [Fact]
    public void EveryGlideChannel_BelongsToOneFamily()
    {
        var all = new BoxMotion(new BoxStyle { Transition = TransitionSpec.All() });
        foreach (var channel in Enum.GetValues<GlideChannel>())
            all.Of(channel).Should().NotBeNull($"{channel} glides under All");

        // One family at a time, every channel takes exactly one, the corners the geometry's besides their own.
        StyleChannels[] families =
        [
            StyleChannels.Colors, StyleChannels.Opacity, StyleChannels.Transform, StyleChannels.Shadow,
            StyleChannels.Filters, StyleChannels.Size,
        ];
        foreach (var channel in Enum.GetValues<GlideChannel>())
        {
            families.Count(family => new BoxMotion(new BoxStyle { Transition = new TransitionSpec(family) }).Of(channel) is not null)
                .Should().Be(1, $"{channel} belongs to one family");
        }

        var corners = new BoxMotion(new BoxStyle { Transition = new TransitionSpec(StyleChannels.Corners) });
        Enum.GetValues<GlideChannel>().Where(channel => corners.Of(channel) is not null)
            .Should().Equal(GlideChannel.Corner);
    }
}
