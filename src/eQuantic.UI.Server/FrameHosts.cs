using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The app's frame hosts as the server serves them (#2078): the origins the page's configuration hands
/// the browser, as the browser writes an origin, and the header that lets them alone frame the pages.
/// <para>
/// A page that talks to the page framing it can show it what no other page should reach (an editor's
/// controls), so the list restricts who may frame the pages whether or not the app turned the
/// Content-Security-Policy on: with no enforcing policy, every page is written
/// <c>Content-Security-Policy: frame-ancestors 'self' …</c>, and nothing else. An enforcing policy
/// already carries the frame hosts in its own <c>frame-ancestors</c>, so then nothing more is written.
/// A browser enforces no <c>frame-ancestors</c> from a report-only policy, so beside one the header is
/// written with every page that policy lets frame the app's, the frame hosts among them. A header an
/// app wrote before the shell is left as it is, and the browser enforces both.
/// </para>
/// </summary>
internal sealed class FrameHosts
{
    private const string Enforcing = "Content-Security-Policy";

    private readonly string? _framing;

    public FrameHosts(IOptions<FrameHostOptions> options, ContentSecurityPolicy? policy = null)
    {
        Origins = options.Value.AllowedOrigins.Select(origin => ServerActionOrigins.Normalize(origin) ?? origin)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (Origins.Count == 0 || policy is { Enforces: true }) return;
        _framing = string.Join(' ', new[] { "frame-ancestors", "'self'" }
            .Concat((policy?.FrameAncestors ?? Origins).Distinct(StringComparer.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// The origins of the pages allowed to frame the app's pages and talk to them, each written as the
    /// browser writes an origin (<c>scheme://host[:port]</c>, the default port left out), so the runtime
    /// compares a message's origin with them exactly. Empty when there are none.
    /// </summary>
    public IReadOnlyList<string> Origins { get; }

    /// <summary>Writes the header that lets the frame hosts alone frame a page, when it is owed.</summary>
    public void RestrictFraming(HttpResponse response)
    {
        if (_framing is not null) response.Headers.Append(Enforcing, _framing);
    }
}
