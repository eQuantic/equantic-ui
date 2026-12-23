using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// The native realization of <see cref="IThemeController"/>. Registered by the builder (TryAdd, so
/// an app's own controller wins), ATTACHED by the shell once the window's host exists — services
/// are constructed before any window is, so the sink arrives late by design. What the app applied before
/// that is handed over with it, so the window's first frame is already drawn in it.
/// <para>
/// It keeps no mode for anybody to read: a component reads the frame's (<see cref="ComponentContext.AppMode"/>). One
/// kept here answered light to every component built before the window (#2613).
/// </para>
/// </summary>
public sealed class PhotonThemeController : IThemeController
{
    private Action<ThemeMode?>? _sink;
    private bool _applied;
    private ThemeMode? _mode;

    /// <inheritdoc />
    public void Apply(ThemeMode? mode)
    {
        _applied = true;
        _mode = mode;
        _sink?.Invoke(mode);
    }

    /// <summary>Called by the shell once its host exists: the hand that chooses the host's mode, which a shell takes
    /// from the follower of its system's settings. It is called at once with what the app applied already, if it
    /// applied anything.</summary>
    public void Attach(Action<ThemeMode?> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        _sink = sink;
        if (_applied) sink(_mode);
    }
}
