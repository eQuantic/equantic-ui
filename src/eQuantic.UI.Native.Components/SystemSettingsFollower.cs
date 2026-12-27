using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a shell hands each fresh read of its system's settings (#499), and where the app's choice of a mode is
/// kept (#2613). It lays over the host's <see cref="PhotonHost.Settings"/> only the members whose value IN THE
/// SYSTEM changed since the read before.
/// <para>
/// The mode has one rule: the app's choice while it has one, and the system's otherwise. The choice starts as the
/// mode the app fixed (<c>PhotonOptions.Mode</c>), <see cref="Choose"/> replaces it or ends it, and nothing the
/// system does touches it. It is .NET MAUI's rule too, answered in one place there as here.
/// </para>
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
    private SystemSettings _system;
    private ThemeMode? _chosen;

    /// <param name="host">The host whose settings follow the system.</param>
    /// <param name="system">The read of the system the host was built from, before the app's mode was
    /// laid over it.</param>
    /// <param name="chosen">The mode the app starts with, or null when it follows the system's.</param>
    public SystemSettingsFollower(PhotonHost host, SystemSettings system, ThemeMode? chosen)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(system);
        _host = host;
        _system = system;
        _chosen = chosen;
    }

    /// <summary>
    /// What the app chose through <see cref="IThemeController"/>: the host draws in <paramref name="mode"/> from the
    /// next frame until the app chooses again, or in the system's mode when it is null.
    /// </summary>
    public void Choose(ThemeMode? mode)
    {
        _chosen = mode;
        _host.Settings = _host.Settings with { Mode = mode ?? _system.Mode };
    }

    /// <summary>
    /// A fresh read of the system: each member that changed since the read before reaches the host, the
    /// mode only while the app chose none, and every other member of the host's settings is kept.
    /// </summary>
    public void Follow(SystemSettings read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var (before, held) = (_system, _host.Settings);
        _system = read;
        _host.Settings = held with
        {
            Mode = _chosen ?? read.Mode,
            Contrast = read.Contrast != before.Contrast ? read.Contrast : held.Contrast,
            ReducedMotion = read.ReducedMotion != before.ReducedMotion ? read.ReducedMotion : held.ReducedMotion,
            TypeScale = read.TypeScale != before.TypeScale ? read.TypeScale : held.TypeScale,
        };
    }
}
