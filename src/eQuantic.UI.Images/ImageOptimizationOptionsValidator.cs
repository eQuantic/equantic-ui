using Microsoft.Extensions.Options;

namespace eQuantic.UI.Images;

/// <summary>
/// Refuses, when the app starts, settings the optimizer cannot serve an image with, naming each one's key: a quality no
/// encoder takes, a format it has none for, a list with nothing in it, a limit of no byte.
/// </summary>
internal sealed class ImageOptimizationOptionsValidator : IValidateOptions<ImageOptimizationOptions>
{
    // The formats the optimizer has an encoder for. AVIF is not one: listed first, it was negotiated
    // with every browser that takes it and answered with JPEG, past the WebP listed after it.
    private static readonly HashSet<string> ValidFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/webp", "image/png", "image/jpeg"
    };

    public ValidateOptionsResult Validate(string? name, ImageOptimizationOptions options)
    {
        var failures = new List<string>();

        if (options.DefaultQuality is < 1 or > 100)
            failures.Add(Failure(nameof(options.DefaultQuality), options.DefaultQuality, "between 1 and 100"));

        if (options.Qualities is not { Length: > 0 })
            failures.Add(Empty(nameof(options.Qualities), "quality"));
        else
        {
            foreach (var quality in options.Qualities.Where(quality => quality is < 1 or > 100))
                failures.Add(Failure(nameof(options.Qualities), quality, "between 1 and 100"));
            if (!options.Qualities.Contains(options.DefaultQuality))
                failures.Add(Failure(nameof(options.DefaultQuality), options.DefaultQuality,
                    $"one of {nameof(options.Qualities)} ({string.Join(", ", options.Qualities)})"));
        }

        if (options.MaxCacheSize <= 0)
            failures.Add(Failure(nameof(options.MaxCacheSize), options.MaxCacheSize, "at least 1"));
        if (options.CacheTtlSeconds < 0)
            failures.Add(Failure(nameof(options.CacheTtlSeconds), options.CacheTtlSeconds, "at least 0"));
        if (options.MaxSourceSize <= 0)
            failures.Add(Failure(nameof(options.MaxSourceSize), options.MaxSourceSize, "at least 1"));

        if (options.Formats is not { Length: > 0 })
            failures.Add(Empty(nameof(options.Formats), "format"));
        else
        {
            foreach (var format in options.Formats.Where(format => !ValidFormats.Contains(format)))
                failures.Add(Failure(nameof(options.Formats), $"'{format}'", $"one of {string.Join(", ", ValidFormats)}"));
        }

        foreach (var (setting, widths) in new[]
                 {
                     (nameof(options.DeviceSizes), options.DeviceSizes), (nameof(options.ImageSizes), options.ImageSizes),
                 })
        {
            if (widths is not { Length: > 0 }) failures.Add(Empty(setting, "width"));
            else foreach (var width in widths.Where(width => width <= 0)) failures.Add(Failure(setting, width, "at least 1"));
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string Failure(string setting, object value, string expected) =>
        $"{ImageOptimizationOptions.SectionName}:{setting} is {value}, and it must be {expected}.";

    private static string Empty(string setting, string item) =>
        $"{ImageOptimizationOptions.SectionName}:{setting} is empty, and it must name at least one {item}.";
}
