namespace eQuantic.UI.Testing;

/// <summary>How <see cref="HydrationAssert"/> draws a page: how long it waits, how wide the window is, the cookies the
/// browser holds, and what the browser reports of the person's settings.</summary>
public sealed class HydrationOptions
{
    /// <summary>How long the page has to load its scripts and hydrate. Thirty seconds unless said.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The window's width in CSS pixels, which decides the arm of every adaptive node. 1280 unless said.</summary>
    public int Width { get; init; } = 1280;

    /// <summary>
    /// The cookies the browser holds for the page's origin before it asks for the page, by name: the page is drawn as a
    /// browser holding them sees it (#2102). They are sent with the page's request and with every request the page makes
    /// once it is drawn, and a cookie a redirect sets on the way joins them, as a browser's jar keeps it. None unless
    /// said.
    /// <para>
    /// Each name is a cookie name as a <c>Set-Cookie</c> header writes one, and each value has no <c>;</c>, comma,
    /// space, backslash or control character, bare or between two double quotes:
    /// <see cref="HydrationAssert.PageAsync{TEntryPoint}"/> refuses any other, as a browser could not have stored it.
    /// </para>
    /// <para>
    /// A cookie given here is held as a script may read it, under the path <c>/</c>, with no expiry. A cookie the app
    /// sets <c>HttpOnly</c> is tested as it is set: through the address that sets it, which the page is then asked for
    /// through, as a browser follows a link that leads there.
    /// </para>
    /// </summary>
    public IReadOnlyDictionary<string, string> Cookies { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Whether the browser reports that the person prefers reduced motion (#499). The server draws a page with motion
    /// as written, since it cannot know, and the page hydrates with it, then settles to what the browser reports: the
    /// report's <see cref="HydrationReport.Html"/> is the page after that. False unless said.
    /// </summary>
    public bool ReducedMotion { get; init; }

    /// <summary>
    /// The mode the browser reports for the person's system (#2613). A page nobody chose a mode for follows it: the
    /// server, which cannot know it, builds the page light, the page hydrates so, then what shows the mode
    /// (<see cref="eQuantic.UI.Primitives.ComponentContext.AppMode"/>) builds at the browser's answer, and the report's
    /// <see cref="HydrationReport.Html"/> is the page after that. A mode the app chose or declared is not moved by it.
    /// Light unless said.
    /// </summary>
    public eQuantic.UI.Primitives.ThemeMode SystemMode { get; init; }
}
