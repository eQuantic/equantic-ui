namespace eQuantic.UI.Images;

/// <summary>
/// How the server optimizes the images it serves, read from <c>Eq:Images</c> in configuration and stated in code with
/// <c>UseImageOptimization(images =&gt; …)</c>, which stands over it. A list configuration names takes the place of the
/// default one, whole.
/// </summary>
public class ImageOptimizationOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "Eq:Images";

    /// <summary>
    /// Allowed output widths for full-width responsive images (matches Next.js defaults).
    /// </summary>
    public int[] DeviceSizes { get; set; } = [640, 750, 828, 1080, 1200, 1920, 2048, 3840];

    /// <summary>
    /// Allowed output widths for smaller-than-viewport images.
    /// </summary>
    public int[] ImageSizes { get; set; } = [32, 48, 64, 96, 128, 256, 384];

    /// <summary>
    /// Preferred output formats, ordered by priority: "image/webp", "image/png" or "image/jpeg".
    /// The first format that matches the browser's Accept header wins.
    /// </summary>
    public string[] Formats { get; set; } = ["image/webp"];

    /// <summary>
    /// Default quality (1-100), one of <see cref="Qualities"/>. Default: 75.
    /// </summary>
    public int DefaultQuality { get; set; } = 75;

    /// <summary>
    /// The qualities the optimizer encodes at (1-100); a request's <c>q</c> is rounded to the nearest one.
    /// Any <c>q</c> from 1 to 100 was a decode, an encode and a cached copy of its own (#1289). Default:
    /// 50, 75, 90 and 100.
    /// </summary>
    public int[] Qualities { get; set; } = [50, 75, 90, 100];

    /// <summary>
    /// The most bytes the cache of optimized images keeps on disk; past it, the oldest copies are removed.
    /// It was bounded by age alone (#1289). Default: 512 MiB.
    /// </summary>
    public long MaxCacheSize { get; set; } = 512L * 1024 * 1024;

    /// <summary>
    /// Cache TTL in seconds. Default: 14400 (4 hours).
    /// </summary>
    public int CacheTtlSeconds { get; set; } = 14400;

    /// <summary>
    /// The folder the optimized images are cached in, a relative one under the app's content root. By default a folder of
    /// the app's own under the system's temporary folder, which a published app may write to where its own folder may not,
    /// and which no other user of the machine can open; the server logs the one it uses.
    /// </summary>
    public string? CacheDirectory { get; set; }

    /// <summary>
    /// Maximum allowed source image size in bytes. Default: 10MB.
    /// </summary>
    public long MaxSourceSize { get; set; } = 10 * 1024 * 1024;

    /// <summary>
    /// All allowed widths (DeviceSizes + ImageSizes), sorted ascending.
    /// </summary>
    internal int[] AllowedWidths =>
        ImageSizes.Concat(DeviceSizes).Distinct().OrderBy(x => x).ToArray();

    /// <summary>The quality of <see cref="Qualities"/> nearest <paramref name="requested"/>, the higher of two
    /// as near.</summary>
    internal int QualityFor(int requested) =>
        Qualities.OrderBy(q => Math.Abs(q - requested)).ThenByDescending(q => q).First();
}
