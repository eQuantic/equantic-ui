using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// An allowed frame host that is not an origin stops the app at start, naming the value: the browser
/// compares a message's origin with each one exactly, so a value with a path or a trailing slash would
/// match no page at all, and the frame it was written for would be heard by nobody, in silence.
/// </summary>
internal sealed class FrameHostOptionsValidator : IValidateOptions<FrameHostOptions>
{
    public ValidateOptionsResult Validate(string? name, FrameHostOptions options)
    {
        var failures = options.AllowedOrigins.Where(origin => ServerActionOrigins.Normalize(origin) is null)
            .Select(origin =>
                $"'{origin}' in {FrameHostOptions.SectionName}:AllowedOrigins is not an origin: write scheme://host[:port], with no path or query.")
            .ToList();
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
