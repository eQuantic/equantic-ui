using eQuantic.Console;
using eQuantic.UI.Primitives;
using Xunit;

namespace eQuantic.UI.Native.Testing.Tests;

/// <summary>
/// The dashboard's clock screen on Photon, at the person's request for less motion (#499): it shows its resting step
/// and a second of the clock changes nothing, and without the request it advances. Each case is asserted beside its
/// picture, the frame's own pixels: the step shown is the one whose dot is painted in the primary's subtle fill.
/// </summary>
public class ClockScreenAtRestTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly string[] Steps = ["one", "two", "three", "four"];

    /// <summary>A clock a test turns by hand: each second calls every tick it was asked for.</summary>
    private sealed class HandClock : IClock
    {
        private readonly List<Action> _ticks = [];

        public IDisposable Every(TimeSpan interval, Action onTick)
        {
            _ticks.Add(onTick);
            return new Stop(() => _ticks.Remove(onTick));
        }

        public void Second()
        {
            foreach (var tick in _ticks.ToArray()) tick();
        }

        private sealed class Stop(Action stop) : IDisposable
        {
            public void Dispose() => stop();
        }
    }

    /// <summary>A page that stays in view.</summary>
    private sealed class InView : IAppLifecycle
    {
        public AppLifecycleState Current => AppLifecycleState.Resumed;

        public IDisposable Subscribe(Action<AppLifecycleState> onChanged) => new Nothing();

        private sealed class Nothing : IDisposable
        {
            public void Dispose() { }
        }
    }

    /// <summary>The step whose dot the last frame painted in the primary's subtle fill, read from its pixels: the dot
    /// stands above its label, centred on it.</summary>
    private static string StepShown(PhotonTester tester)
    {
        var pixels = tester.ReadPixelsSrgb();
        var width = (int)MathF.Ceiling(tester.Width);
        var shown = Theme.Colors(Variant.Primary).Subtle.Light;
        var lit = Steps.Where(step =>
        {
            var label = tester.Find(step).Bounds;
            var x = (int)(label.X + label.Width / 2);
            // Half a dot (44 dp) and the column's gap above the label.
            var y = (int)(label.Y - 8 - 22);
            var at = (y * width + x) * 4;
            return Color.FromRgb(pixels[at], pixels[at + 1], pixels[at + 2]) == shown;
        }).ToList();
        return Assert.Single(lit);
    }

    [Fact]
    public void UnderLessMotion_ItShowsItsRestingStep_AndASecondChangesNothing()
    {
        var clock = new HandClock();
        using var tester = new PhotonTester(width: 900, height: 700, reducedMotion: true);
        tester.Pump(new ClockScreen(clock, new InView()));

        Assert.Equal("one", StepShown(tester));
        tester.Find("Resting: your system asks for less motion.");
        tester.Find("0s in view since this page hydrated");

        clock.Second();
        clock.Second();
        Assert.False(tester.HasScheduledFrame, "a tick under less motion asks for no frame");
        tester.Pump();

        Assert.Equal("one", StepShown(tester));
        tester.Find("0s in view since this page hydrated");
    }

    [Fact]
    public void WithoutTheSetting_ItAdvances()
    {
        var clock = new HandClock();
        using var tester = new PhotonTester(width: 900, height: 700);
        tester.Pump(new ClockScreen(clock, new InView()));
        Assert.Equal("one", StepShown(tester));
        tester.Find("It rests while your system asks for less motion.");

        clock.Second();
        clock.Second();
        Assert.True(tester.HasScheduledFrame);
        tester.Pump();

        Assert.Equal("two", StepShown(tester));
        tester.Find("2s in view since this page hydrated");
    }
}
