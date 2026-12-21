using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A component on the Photon host that stops its clock while the app is out of view (#1566), as the dashboard's
/// clock screen does in the browser: it subscribes in <c>OnMount</c>, lets the clock go at <c>Hidden</c> and takes
/// it again when the app is back in view, and the frame after each change shows it. What the shells report into the
/// relay is WindowLifecycleTests' and the Android run's; this is the half between the relay and the screen.
/// </summary>
public class AppLifecycleOnThePhotonHostTests
{
    /// <summary>A clock a test ticks by hand, counting who listens to it.</summary>
    private sealed class HandClock : IClock
    {
        private readonly List<Action> _ticks = [];

        internal int Listening => _ticks.Count;

        public IDisposable Every(TimeSpan interval, Action onTick)
        {
            _ticks.Add(onTick);
            return new Handle(() => _ticks.Remove(onTick));
        }

        internal void Tick()
        {
            foreach (var tick in _ticks.ToArray()) tick();
        }

        private sealed class Handle(Action stop) : IDisposable
        {
            public void Dispose() => stop();
        }
    }

    /// <summary>The clock screen's rule, in miniature: count while in view, stop at hidden, start again in view.</summary>
    private sealed class CountsWhileInView(IClock clock, IAppLifecycle lifecycle) : StatefulComponent
    {
        private IDisposable? _tick;
        private IDisposable? _watch;
        private int _seconds;
        private int _stops;

        protected override void OnMount()
        {
            _watch = lifecycle.Subscribe(Follow);
            if (InView(lifecycle.Current)) Start();
        }

        protected override void OnUnmount()
        {
            _watch?.Dispose();
            _tick?.Dispose();
        }

        private static bool InView(AppLifecycleState state) =>
            state is AppLifecycleState.Resumed or AppLifecycleState.Inactive;

        private void Follow(AppLifecycleState state)
        {
            if (state == AppLifecycleState.Hidden && _tick is not null)
            {
                _tick.Dispose();
                _tick = null;
                SetState(() => _stops++);
            }
            else if (InView(state) && _tick is null) Start();
        }

        private void Start() => _tick = clock.Every(TimeSpan.FromSeconds(1), () => SetState(() => _seconds++));

        public override VisualNode Build(ComponentContext context) =>
            new Text($"{_seconds}s in view, stopped {_stops}", TypeRole.BodyM, context.Theme.TextPrimary);
    }

    private static string Said(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        return string.Join("\n", host.Semantics().Select(node => node.Label));
    }

    [Fact]
    public void TheClockStops_WhileTheAppIsHidden_AndGoesOnWhenItIsBackInView()
    {
        var clock = new HandClock();
        var lifecycle = new AppLifecycleRelay();
        lifecycle.Report(AppLifecycleState.Resumed);
        var host = new PhotonHost(new CountsWhileInView(clock, lifecycle), PhotonTheme.Instance, TestSettings.Light, 400, 100);
        host.RenderFrame(new DisplayListBuilder());
        clock.Listening.Should().Be(1, "the app is in view, so the component runs its clock");

        clock.Tick();
        Said(host).Should().Contain("1s in view, stopped 0");

        lifecycle.Report(AppLifecycleState.Hidden);
        clock.Listening.Should().Be(0, "the component let its clock go when the app left view");
        host.NeedsRender.Should().BeTrue("the stop's SetState asks for the frame that shows it");
        clock.Tick();
        Said(host).Should().Contain("1s in view, stopped 1", "nothing counted while hidden");

        lifecycle.Report(AppLifecycleState.Resumed);
        clock.Listening.Should().Be(1, "back in view, the component runs its clock again");
        clock.Tick();
        Said(host).Should().Contain("2s in view, stopped 1");
    }

    [Fact]
    public void MountedWhileTheAppIsHidden_ItStartsNoClock_UntilTheAppIsInView()
    {
        var clock = new HandClock();
        var lifecycle = new AppLifecycleRelay();
        lifecycle.Report(AppLifecycleState.Hidden);
        var host = new PhotonHost(new CountsWhileInView(clock, lifecycle), PhotonTheme.Instance, TestSettings.Light, 400, 100);
        host.RenderFrame(new DisplayListBuilder());

        clock.Listening.Should().Be(0, "nobody sees the component");

        lifecycle.Report(AppLifecycleState.Inactive);
        clock.Listening.Should().Be(1, "in view, even without the focus, the clock runs");
    }

    [Fact]
    public void Unmounted_TheComponentHearsNothingMore()
    {
        var clock = new HandClock();
        var lifecycle = new AppLifecycleRelay();
        lifecycle.Report(AppLifecycleState.Resumed);
        var host = new PhotonHost(new CountsWhileInView(clock, lifecycle), PhotonTheme.Instance, TestSettings.Light, 400, 100);
        host.RenderFrame(new DisplayListBuilder());

        host.Unmount();
        lifecycle.Report(AppLifecycleState.Hidden);
        lifecycle.Report(AppLifecycleState.Resumed);

        clock.Listening.Should().Be(0, "OnUnmount let the clock and the lifecycle go together");
    }
}
