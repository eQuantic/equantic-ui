namespace eQuantic.UI.Primitives;

/// <summary>
/// The walk between two states and the fan-out to whoever listens, which every target needs and
/// none does differently. A shell, or the browser's twin, says where the app is now with
/// <see cref="Report"/>, from whatever its platform told it; this decides what the listeners hear.
/// <para>
/// The walk is Flutter's (<c>ServicesBinding</c> generates the same transitions for its observers),
/// with one step taken differently: from <see cref="AppLifecycleState.Detached"/>, the app enters the
/// state it reports and nothing before it. Flutter walks up from detached, so an app started behind
/// another window is told it was resumed a moment before it is told it is hidden, and a component
/// that starts its work on resumed starts it for a screen nobody saw.
/// </para>
/// </summary>
public sealed class AppLifecycleRelay : IAppLifecycle
{
    private readonly Lock _gate = new();
    private readonly List<Subscription> _listeners = [];
    private AppLifecycleState _current = AppLifecycleState.Detached;

    /// <inheritdoc />
    public AppLifecycleState Current
    {
        get { lock (_gate) return _current; }
    }

    /// <inheritdoc />
    public IDisposable Subscribe(Action<AppLifecycleState> onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        var subscription = new Subscription(this, onChanged);
        lock (_gate) _listeners.Add(subscription);
        return subscription;
    }

    /// <summary>
    /// Where the app is now, as the platform just said it. Every listener hears each state between
    /// where it was and this one, in order, and a report of the state it is already in is not heard
    /// at all, since a platform often says the same thing twice (a window activated, then focused).
    /// </summary>
    public void Report(AppLifecycleState state)
    {
        AppLifecycleState[] steps;
        Subscription[] listeners;
        lock (_gate)
        {
            steps = StepsBetween(_current, state);
            if (steps.Length == 0) return;
            listeners = [.. _listeners];
        }

        // OUTSIDE the lock: a component disposes its subscription from inside its own callback as an
        // ordinary part of being torn down, and from then on it hears nothing, the rest of this walk included.
        // Current moves with each step, as Flutter's lifecycleState does, so a listener that reads it hears the
        // state it is being told, and a listener that throws leaves it at the last state told.
        foreach (var step in steps)
        {
            lock (_gate) _current = step;
            foreach (var listener in listeners) listener.Hear(step);
        }
    }

    /// <summary>
    /// The states an app passes through from <paramref name="from"/> to <paramref name="to"/>, ending
    /// with <paramref name="to"/>, and none when they are the same. Toward the background it walks
    /// <see cref="AppLifecycleState.Resumed"/>, <see cref="AppLifecycleState.Inactive"/>,
    /// <see cref="AppLifecycleState.Hidden"/>, <see cref="AppLifecycleState.Paused"/> and back the
    /// same way; <see cref="AppLifecycleState.Detached"/> is reached through
    /// <see cref="AppLifecycleState.Paused"/>, and left straight into the state reported.
    /// </summary>
    public static AppLifecycleState[] StepsBetween(AppLifecycleState from, AppLifecycleState to)
    {
        if (from == to) return [];
        if (from == AppLifecycleState.Detached) return [to];

        var steps = new List<AppLifecycleState>();
        if (to == AppLifecycleState.Detached)
        {
            for (var state = from + 1; state <= AppLifecycleState.Paused; state++) steps.Add(state);
            steps.Add(AppLifecycleState.Detached);
        }
        else if (to > from)
        {
            for (var state = from + 1; state <= to; state++) steps.Add(state);
        }
        else
        {
            for (var state = from - 1; state >= to; state--) steps.Add(state);
        }
        return [.. steps];
    }

    private sealed class Subscription(AppLifecycleRelay relay, Action<AppLifecycleState> listener) : IDisposable
    {
        private volatile bool _disposed;

        internal void Hear(AppLifecycleState state)
        {
            if (!_disposed) listener(state);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            lock (relay._gate) relay._listeners.Remove(this);
        }
    }
}
