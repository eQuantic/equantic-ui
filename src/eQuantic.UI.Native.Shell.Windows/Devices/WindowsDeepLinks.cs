using System.Reflection;
using System.Runtime.InteropServices;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using Microsoft.Win32;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The URLs a Windows app is opened WITH. Windows has no event for it: a protocol activation is a
/// NEW PROCESS started with the URL as its one command-line argument, from a registration under
/// <c>HKCU\Software\Classes\&lt;scheme&gt;</c>. So the three halves live here:
/// <list type="bullet">
/// <item>REGISTRATION — <c>builder.Bundle.UrlScheme("acme")</c> became an assembly attribute; at
/// launch the shell writes the per-user class for it, pointing at this executable. Per user needs
/// no elevation and is what an installer would write anyway; written only when it differs, so a
/// launch is not a registry churn.</item>
/// <item>THE LAUNCH URL — read off the arguments, offered to the same <see cref="DeepLinkRelay"/>
/// every platform feeds, which decides what a launch URL is and who hears the later ones.</item>
/// <item>FORWARDING — an app already running has a window of a known class; the new process hands
/// the URL to it with <c>WM_COPYDATA</c>, marked <see cref="LinkData"/>, and exits, so a link never
/// opens a second window over the one the person is looking at. A window that does not answer is
/// waited for <see cref="HandOverLimit"/> and no longer.</item>
/// </list>
/// </summary>
public static class WindowsDeepLinks
{
    /// <summary>
    /// How long a starting process waits for the running window to take its link: the five seconds after which Windows
    /// itself calls a window that takes no messages hung. A window that is only busy is waited for as long as Windows
    /// waits for it, and a person who opened a link never waits longer than that for a window (#2734).
    /// </summary>
    internal static readonly TimeSpan HandOverLimit = TimeSpan.FromSeconds(5);

    /// <summary>
    /// What marks a <c>WM_COPYDATA</c> as a link the shell hands over ("EQLK", in the message's <c>dwData</c>): the
    /// starting process writes it and the window reads it. Any program may send that message, and one that is not marked
    /// is refused before the window comes forward.
    /// </summary>
    internal const nuint LinkData = 0x4551_4C4B;

    private static readonly object Gate = new();
    private static DeepLinkRelay? _relay;

    /// <summary>The relay, created once. Idempotent — the container hands out this same instance.</summary>
    public static DeepLinkRelay Install(PhotonApplication? app = null)
    {
        lock (Gate)
        {
            _relay ??= new DeepLinkRelay();
        }
        if (app is not null)
        {
            foreach (var scheme in DeclaredSchemes(app)) RegisterScheme(scheme);
        }
        return _relay;
    }

    /// <summary>The window class the running instance can be found by — one per app.</summary>
    public static string WindowClassName(PhotonApplication app) =>
        "EQPhoton." + (Assembly.GetEntryAssembly()?.GetName().Name ?? app.Options.Title);

    /// <summary>The URL schemes the app declared on its builder, read back off its assembly.</summary>
    public static IReadOnlyList<string> DeclaredSchemes(PhotonApplication app)
    {
        var entry = Assembly.GetEntryAssembly();
        if (entry is null) return [];
        return entry.GetCustomAttributes<PhotonBundleKeyAttribute>()
            .Where(fact => fact.Kind == PhotonBundleValueKind.UrlScheme && fact.Value.Length > 0)
            .Select(fact => fact.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    /// The URL among the process's arguments, if one is there: absolute, and with one of the
    /// declared schemes — or, when nothing was declared, any non-file scheme, so a developer trying
    /// the mechanism sees it work before writing the declaration.
    /// </summary>
    public static Uri? LaunchUrl(PhotonApplication app)
    {
        var schemes = DeclaredSchemes(app);
        foreach (var argument in app.Args)
        {
            if (!Uri.TryCreate(argument, UriKind.Absolute, out var url)) continue;
            if (url.IsFile || url.Scheme.Length < 2) continue;
            if (schemes.Count == 0 || schemes.Contains(url.Scheme, StringComparer.OrdinalIgnoreCase)) return url;
        }
        return null;
    }

    /// <summary>
    /// What a starting process does with the URL among its arguments, <paramref name="launched"/> or
    /// null. When an instance of this app already shows a window and <paramref name="forward"/> hands
    /// the URL to it, this process has nothing to start: false, and the caller ends. Otherwise the relay
    /// is told what the app was started WITH, the URL or nothing, and true.
    /// <para>
    /// Windows knows which link launched the app, so the relay is told rather than left to guess. It
    /// was only OFFERED the launch URL, and a relay that is only offered URLs takes the first it sees
    /// for the launch: an app started from its icon answered <c>Launch</c> with a link that arrived an
    /// hour later through <c>WM_COPYDATA</c> (#874). Told, it answers null for a normal start, and a
    /// later link is still heard.
    /// </para>
    /// </summary>
    internal static bool Start(DeepLinkRelay relay, Uri? launched, Func<Uri, bool> forward)
    {
        if (launched is not null && forward(launched)) return false;
        relay.StartedWith(launched?.OriginalString);
        return true;
    }

    /// <summary>
    /// Hands the URL to an already-running instance. True when one took it. A window that Windows calls hung is given up
    /// on at once, and one that does not answer after <see cref="HandOverLimit"/>: Windows then takes the message back
    /// from a window that had not received it, so a link given up on is opened once, by the caller. The reason goes to the
    /// log, without the URL, which may carry what a sign-in answered.
    /// </summary>
    public static unsafe bool ForwardToRunningInstance(string className, Uri url)
    {
        var target = FindWindowW(className, null);
        if (target == IntPtr.Zero) return false;
        // Windows lets a process bring its window to the front only when it has the front already, or is allowed to by one
        // that may. The person's click started this process, so it may, and it says so before the window has the link (#2742).
        GetWindowThreadProcessId(target, out var owner);
        AllowSetForegroundWindow(owner);
        var text = url.OriginalString;
        fixed (char* characters = text)
        {
            var data = new COPYDATASTRUCT
            {
                Data = LinkData,
                Size = (uint)((text.Length + 1) * sizeof(char)),
                Bytes = (IntPtr)characters,
            };
            if (SendMessageTimeoutW(target, WM_COPYDATA, 0, (nint)(&data), SMTO_ABORTIFHUNG,
                    (uint)HandOverLimit.TotalMilliseconds, out var took) != 0)
            {
                if (took != 0) return true;
                Console.WriteLine("[photon] the window already open refused the link, so the link opens in a window of its own");
                return false;
            }
        }
        // Windows says 0 as well as ERROR_TIMEOUT for a window that did not answer.
        var error = Marshal.GetLastPInvokeError();
        Console.WriteLine(error is 0 or ERROR_TIMEOUT
            ? "[photon] the window already open does not answer, so the link opens in a window of its own"
            : $"[photon] Windows did not hand the link to the window already open (error {error}), so it opens in a window of its own");
        return false;
    }

    /// <summary>
    /// <c>HKCU\Software\Classes\&lt;scheme&gt;</c>: the "URL Protocol" marker and an open command
    /// naming this executable. The app's own class — <c>URL:acme protocol</c> is the display name
    /// Windows expects, and the Mac side's CFBundleURLTypes is the same declaration in a plist.
    /// </summary>
    public static void RegisterScheme(string scheme)
    {
        var executable = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executable)) return;
        // Trimmed by the rule the builder and the generator share, then checked the way .NET checks
        // a scheme — a letter first, then letters, digits, "+", "-" or ".". A name that fails would
        // produce a class Windows never matches, and a registration that cannot fire is worse than
        // none: it looks like a link handler and is not.
        if (BundleFactRule.Scheme(scheme) is not { } accepted || !Uri.CheckSchemeName(accepted)) return;
        var command = $"\"{executable}\" \"%1\"";
        try
        {
            using var classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + accepted);
            if (classes is null) return;
            using var open = classes.CreateSubKey(@"shell\open\command");
            if (open?.GetValue(null) as string == command) return;
            classes.SetValue(null, $"URL:{accepted} protocol");
            classes.SetValue("URL Protocol", "");
            open?.SetValue(null, command);
        }
        catch (UnauthorizedAccessException)
        {
            // A locked-down profile: the app still runs, and a link simply has nothing to open it.
        }
        catch (IOException)
        {
        }
    }
}
