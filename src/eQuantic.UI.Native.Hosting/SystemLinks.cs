namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// The one thing a shell knows about links: how its system is handed one, and how it is asked whether
/// something claims one. Every door that ends in the system goes through it, the app's links
/// (<see cref="UrlLauncher"/>, under the app's policy) and the links the shell composes itself
/// (<see cref="MapLauncher"/>), so each shell writes its system's two calls once.
/// </summary>
public abstract class SystemLinks
{
    /// <summary>
    /// Hands the system a URL and answers whether the system took it. The URL is absolute. Pass
    /// <see cref="Uri.AbsoluteUri"/> on, never <see cref="Uri.ToString"/>: the second gives back what
    /// was typed, and a space or an accent that was never percent-encoded is a URL no system parses.
    /// </summary>
    protected internal abstract ValueTask<bool> Hand(Uri url);

    /// <summary>
    /// Whether something on this machine claims the URL's scheme, asked in the system's QUERY form: no
    /// window, no dialog, nothing a person sees. The URL is absolute.
    /// </summary>
    protected internal abstract bool Claimed(Uri url);
}
