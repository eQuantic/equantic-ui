namespace eQuantic.UI.Server;

/// <summary>
/// The pages allowed to frame the app's pages and talk to them through <c>IFrameHost</c>, read from
/// <c>EQuantic:FrameHost</c> in configuration and added to with <see cref="UIOptions.AllowFrameHostOrigins"/>.
/// <para>
/// One list says both, because talking needs both: a page that may talk to the app's pages has to be
/// able to frame them, so each origin here also joins the Content-Security-Policy's
/// <c>frame-ancestors</c> when the app turned the policy on. Framing alone does not need this list:
/// <see cref="ContentSecurityPolicyBuilder.AllowFramingBy"/> lets a page frame without being heard.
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
