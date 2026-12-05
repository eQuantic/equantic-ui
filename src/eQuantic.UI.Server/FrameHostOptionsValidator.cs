using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// An allowed frame host the app cannot trust stops the app at start, naming the value (#2078).
/// <list type="bullet">
/// <item>One that is not an origin: the browser compares a message's origin with each one exactly, so
/// a value with a path or a trailing slash would match no page at all, and the frame it was written
/// for would be heard by nobody, in silence. A wildcard, <c>null</c> and a second directive are not
/// origins either, and none of them reaches the <c>frame-ancestors</c> the list is written into.</item>
/// <item>A plain <c>http</c> one outside Development whose host is not the loopback: anyone on the
/// network between the browser and that page could pose as it, frame the app's pages and be heard.
/// Development keeps any, as a machine's other name or a device on the bench is how one is tried, and
/// the loopback is never on a network.</item>
/// </list>
/// </summary>
internal sealed class FrameHostOptionsValidator(IHostEnvironment environment) : IValidateOptions<FrameHostOptions>
{
    public ValidateOptionsResult Validate(string? name, FrameHostOptions options)
    {
        var failures = new List<string>();
        foreach (var origin in options.AllowedOrigins)
        {
            if (ServerActionOrigins.Normalize(origin) is not { } written)
                failures.Add(
                    $"'{origin}' in {FrameHostOptions.SectionName}:AllowedOrigins is not an origin: write scheme://host[:port], with no path or query.");
            else if (IsPlainHttpOffTheLoopback(written) && !environment.IsDevelopment())
                failures.Add(
                    $"'{origin}' in {FrameHostOptions.SectionName}:AllowedOrigins is plain http outside Development: anyone on the network between the browser and it could pose as it. Serve it over https, or frame from the loopback (localhost, 127.0.0.1, [::1]).");
        }
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsPlainHttpOffTheLoopback(string origin) =>
        new Uri(origin) is { Scheme: "http" } uri && !uri.IsLoopback;
}
