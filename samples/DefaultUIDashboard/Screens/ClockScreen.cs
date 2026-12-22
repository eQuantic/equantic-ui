using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The screen that changes with NOBODY touching it. Every other page here reacts to a tap, a key or
/// a route; this one reacts to time, which until <see cref="IClock"/> the framework could not say.
/// <para>
/// It is also the proof that the lifecycle survives the crossing: the subscription starts in
/// <c>OnMount</c> — which runs after the server-rendered markup HYDRATES — and ends in
/// <c>OnUnmount</c>, so navigating away leaves nothing ticking behind. The first paint is what the
/// server sent (step 0, and the dot on the left), because a server renders one frame and there is
/// no later for a timer to arrive in.
/// </para>
/// <para>
/// And it stops its clock while nobody can see it (#1566): <see cref="IAppLifecycle"/> says when the
/// page leaves view (a background tab, a minimized window) and when it is back, so the seconds below
/// count only the time the page was in view.
/// </para>
/// <para>
/// And it rests while the person asked their system for less motion (#499): its build reads
/// <see cref="ComponentContext.ReducedMotion"/>, draws the resting step, and a tick does nothing while the
/// last build read it. The setting is the system's, followed by the browser and by every Photon shell, so the
/// screen advances again the moment the person turns it off.
/// </para>
/// </summary>
[Page("/clock", Title = "Time — eQuantic Console")]
public sealed class ClockScreen : StatefulComponent
{
    private static readonly string[] Steps = ["one", "two", "three", "four"];

    private readonly IClock _clock;
    private readonly IAppLifecycle _lifecycle;
    private IDisposable? _tick;
    private IDisposable? _watch;
    private int _step;
    private int _seconds;
    private int _stops;
    // What the last build read of the person's request for less motion: a tick asks for nothing while it holds.
    private bool _resting;

    public ClockScreen(IClock clock, IAppLifecycle lifecycle)
    {
        _clock = clock;
        _lifecycle = lifecycle;
    }

    protected override void OnMount()
    {
        _watch = _lifecycle.Subscribe(state => Follow(state));
        if (InView(_lifecycle.Current)) Start();
    }

    protected override void OnUnmount()
    {
        _watch?.Dispose();
        Stop();
    }

    private static bool InView(AppLifecycleState state) =>
        state is AppLifecycleState.Resumed or AppLifecycleState.Inactive;

    // Stopped where the page leaves view and started where it comes back: a page that loses the focus
    // is still seen, so the clock goes on through Inactive.
    private void Follow(AppLifecycleState state)
    {
        if (state == AppLifecycleState.Hidden && _tick is not null)
        {
            Stop();
            SetState(() => _stops++);
        }
        else if (InView(state) && _tick is null)
        {
            Start();
        }
    }

    // Two subscriptions on purpose: this one slow enough to watch, the Pulse's to prove a second timer
    // is not the first one in disguise.
    private void Start() =>
        _tick = _clock.Every(TimeSpan.FromSeconds(1), () =>
        {
            if (_resting) return;
            SetState(() =>
            {
                _seconds++;
                if (_seconds % 2 == 0) _step = (_step + 1) % Steps.Length;
            });
        });

    private void Stop()
    {
        _tick?.Dispose();
        _tick = null;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var primary = theme.Colors(Variant.Primary);
        _resting = context.ReducedMotion;
        // Under less motion the dot rests on the first step, whatever the clock had reached.
        var step = _resting ? 0 : _step;

        // The dot walks the row: the same state, drawn as position instead of as text, so the page
        // is legible from across the room and in a screenshot taken two seconds apart.
        var track = Row(gap: Space.S3, children: [.. Steps.Select((label, index) =>
            Column(gap: Space.S2, cross: CrossAlign.Center, children: [
                Box(new BoxStyle
                {
                    Width = 44,
                    Height = 44,
                    Background = index == step ? primary.Subtle : theme.SurfaceSubtle,
                    CornerRadius = new CornerRadii(Radius.Full),
                }),
                Text(label, TypeRole.Caption,
                    index == step ? primary.OnSubtle : theme.TextMuted),
            ]))]);

        // The screen's content only, like every screen's: the frame around it is the app's layout.
        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("A screen that advances itself", TypeRole.Heading, theme.TextPrimary),
            Text("No tap, no key, no route change. A component subscribes to time in OnMount "
                + "and lets go in OnUnmount, and the same C# does it on a phone.",
                TypeRole.BodyM, theme.TextSecondary),
            track,
            Text($"{_seconds}s in view since this page hydrated", TypeRole.BodyM, theme.TextMuted),
            Text(_stops == 0
                    ? "The clock stops while the page is out of view."
                    : $"The clock stopped {_stops} {(_stops == 1 ? "time" : "times")} while the page was out of view.",
                TypeRole.Caption, theme.TextMuted),
            Text(_resting
                    ? "Resting: your system asks for less motion."
                    : "It rests while your system asks for less motion.",
                TypeRole.Caption, theme.TextMuted),
            Gap(Space.S2),
            new Pulse(),
        ]));
    }
}

/// <summary>
/// The same reaction to time, from a component NOBODY hands anything to. The page above takes its
/// clock in a constructor because the router fills it; this one is composed as <c>new Pulse()</c> in
/// the middle of a tree, so it asks for the capability itself — in <c>OnMount</c>, which has no
/// context, which is exactly why <c>UiComponent.GetService</c> exists.
/// <para>
/// If it ever stops blinking while the row above keeps walking, the capability stopped being
/// reachable from the hook, and no unit test would have to be believed over the page.
/// </para>
/// </summary>
public sealed class Pulse : StatefulComponent
{
    private IDisposable? _tick;
    private bool _lit;
    // A blink is motion too: it rests, unlit, while the last build read less motion (#499).
    private bool _resting;

    protected override void OnMount() =>
        _tick = GetService<IClock>()?.Every(TimeSpan.FromMilliseconds(600), () =>
        {
            if (!_resting) SetState(() => _lit = !_lit);
        });

    protected override void OnUnmount() => _tick?.Dispose();

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var primary = theme.Colors(Variant.Primary);
        _resting = context.ReducedMotion;

        return Row(gap: Space.S2, cross: CrossAlign.Center, children: [
            Box(new BoxStyle
            {
                Width = 12,
                Height = 12,
                Background = _lit && !_resting ? primary.Base : theme.SurfaceSubtle,
                CornerRadius = new CornerRadii(Radius.Full),
            }),
            Text("a nested section, on the clock it asked for itself",
                TypeRole.Caption, theme.TextMuted),
        ]);
    }
}
