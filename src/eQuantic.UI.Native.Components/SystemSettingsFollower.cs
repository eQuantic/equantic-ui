using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a shell hands each fresh read of its system's settings (#499). It keeps the read before, and
/// lays over the host's <see cref="PhotonHost.Settings"/> only the members whose value IN THE SYSTEM
/// changed since then, so what the app chose survives a change it did not make: a mode the app
/// switched to through <see cref="IThemeController"/> stays when the person changes their text size,
/// and a mode the app fixed (<c>PhotonOptions.Mode</c>) is never replaced by the system's.
/// <para>
/// Assigning the read whole would undo the app's mode on the next notification of any setting.
/// The rule is platform-neutral, so it is proved on every machine, and a shell's own code is two
/// things: read the four settings, and hand them here from each notification its platform raises.
/// A read in which nothing changed leaves the host as it is, and asks for no frame.
/// </para>
/// <para>
/// Called on the thread that draws, as every other assignment of the host's settings is.
/// </para>
/// </summary>
public sealed class SystemSettingsFollower
{
    private readonly PhotonHost _host;
    private readonly bool _followsMode;
    private SystemSettings _system;

    /// <param name="host">The host whose settings follow the system.</param>
    /// <param name="system">The read of the system the host was built from, before the app's mode was
    /// laid over it.</param>
    /// <param name="followsMode">Whether the host's mode follows the system's: false when the app fixed
    /// one.</param>
    public SystemSettingsFollower(PhotonHost host, SystemSettings system, bool followsMode)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(system);
        _host = host;
        _system = system;
        _followsMode = followsMode;
    }

    /// <summary>
    /// A fresh read of the system: each member that changed since the read before reaches the host, the
    /// mode only when the host follows it, and every other member of the host's settings is kept.
    /// </summary>
    public void Follow(SystemSettings read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var (before, held) = (_system, _host.Settings);
        _system = read;
        _host.Settings = held with
        {
            Mode = _followsMode && read.Mode != before.Mode ? read.Mode : held.Mode,
            Contrast = read.Contrast != before.Contrast ? read.Contrast : held.Contrast,
            ReducedMotion = read.ReducedMotion != before.ReducedMotion ? read.ReducedMotion : held.ReducedMotion,
            TypeScale = read.TypeScale != before.TypeScale ? read.TypeScale : held.TypeScale,
        };
    }
}
