namespace eQuantic.UI.Server;

/// <summary>
/// The pages allowed to frame the app's pages and talk to them through <c>IFrameHost</c>, read from
/// <c>EQuantic:FrameHost</c> in configuration and added to with <see cref="UIOptions.AllowFrameHostOrigins"/>.
/// <para>
/// One list says both, because talking needs both: a page that may talk to the app's pages has to be
/// able to frame them, and a page that talks to the page framing it must not be framed by any other.
/// So these origins, beside the app's own, are the only pages that may frame the app's pages, whether
/// or not the app turned the Content-Security-Policy on: with it on they join its
/// <c>frame-ancestors</c>, and with it off every page is written
/// <c>Content-Security-Policy: frame-ancestors 'self'</c> and these, and nothing else. With none, the
/// framing is the app's as it always was. Framing alone does not need this list:
/// <see cref="ContentSecurityPolicyBuilder.AllowFramingBy"/> lets a page frame without being heard.
/// </para>
/// <para>
/// A value that is not an origin stops the app at start, and so does a plain <c>http</c> one outside
/// Development unless its host is the loopback (<c>localhost</c>, <c>127.0.0.1</c>, <c>[::1]</c>).
/// </para>
/// </summary>
public sealed class FrameHostOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "EQuantic:FrameHost";

    /// <summary>
    /// The origins of the pages that may frame the app's pages and talk to them, each a bare
    /// <c>scheme://host[:port]</c> with no path. A message from a page of any other origin is dropped
    /// in the browser, and a page of any other origin is never posted to.
    /// </summary>
    public IList<string> AllowedOrigins { get; } = new List<string>();
}
