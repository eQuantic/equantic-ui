using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// A pyramid level's pixels in the GPU's own storage format: PREMULTIPLIED, sRGB-encoded RGBA
/// bytes. The CPU blur quantizes each level through this exactly because the GPU does — every
/// intermediate target is an 8-bit render target — so the two implementations round at the same
/// places instead of drifting apart level by level.
/// </summary>
public sealed class BlurImage
{
    public BlurImage(int width, int height)
    {
        Width = width;
        Height = height;
        PremultipliedSrgb = new byte[width * height * 4];
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Tightly-packed premultiplied sRGB RGBA scanlines, top-down.</summary>
    public byte[] PremultipliedSrgb { get; }
}

/// <summary>
/// The NORMATIVE dual-Kawase blur (plan W3, decision D6b) — the CPU implementation the shader
/// entry points <c>blur_down</c>/<c>blur_up</c> transliterate tap for tap. Downsampling averages
/// 5 bilinear taps /8; upsampling 8 taps /12; offsets are half a DESTINATION texel, times the
/// kernel's reach (<see cref="BlurKernel"/>). Sampling is
/// bilinear with clamp-to-edge over the ENCODED texels the targets store, the space the engine blends
/// in and the browser blurs in (#1953), accumulation is float, and each level stores 8 bits again.
/// </summary>
public static class Blur
{
    /// <summary>
    /// The pyramid depth for a BACKDROP's blur radius (dp): each level roughly doubles the spread, so depth
    /// grows with log₂ of the radius, clamped to 1–4 (beyond four levels a UI blur reads as fog).
    /// This mapping is NORMATIVE — CSS equivalence is approximate by nature; what must be exact is
    /// that every rasterizer uses this same function.
    /// </summary>
    public static int Levels(float radius) =>
        Math.Clamp((int)MathF.Ceiling(MathF.Log2(MathF.Max(2f, radius) / 2f)), 1, 4);

    /// <summary>One downsample step: destination is half the source (floor, min 1).</summary>
    public static BlurImage Downsample(BlurImage source, float reachX = 1, float reachY = 1)
    {
        var destination = new BlurImage(Math.Max(1, source.Width / 2), Math.Max(1, source.Height / 2));
        var halfX = 0.5f * reachX / destination.Width;
        var halfY = 0.5f * reachY / destination.Height;

        ForEachPixel(destination, (u, v) =>
        {
            var sum = Sample(source, u, v) * 4f;
            sum += Sample(source, u - halfX, v - halfY);
            sum += Sample(source, u + halfX, v + halfY);
            sum += Sample(source, u + halfX, v - halfY);
            sum += Sample(source, u - halfX, v + halfY);
            return sum * (1f / 8f);
        });
        return destination;
    }

    /// <summary>One upsample step into an explicit destination size (the matching down level's).</summary>
    public static BlurImage Upsample(BlurImage source, int destinationWidth, int destinationHeight,
        float reachX = 1, float reachY = 1)
    {
        var destination = new BlurImage(destinationWidth, destinationHeight);
        var halfX = 0.5f * reachX / destinationWidth;
        var halfY = 0.5f * reachY / destinationHeight;

        ForEachPixel(destination, (u, v) =>
        {
            var sum = Sample(source, u - halfX * 2, v);
            sum += Sample(source, u - halfX, v + halfY) * 2f;
            sum += Sample(source, u, v + halfY * 2);
            sum += Sample(source, u + halfX, v + halfY) * 2f;
            sum += Sample(source, u + halfX * 2, v);
            sum += Sample(source, u + halfX, v - halfY) * 2f;
            sum += Sample(source, u, v - halfY * 2);
            sum += Sample(source, u - halfX, v - halfY) * 2f;
            return sum * (1f / 12f);
        });
        return destination;
    }

    /// <summary>The full pyramid for <paramref name="kernel"/>: down N levels, back up to full size. A kernel with no
    /// level is two upsampling passes at the source's own size.</summary>
    public static BlurImage Apply(BlurImage source, in BlurKernel kernel)
    {
        var (levels, reachX, reachY) = kernel;
        if (levels == 0)
            return Upsample(Upsample(source, source.Width, source.Height, reachX, reachY),
                source.Width, source.Height, reachX, reachY);
        var sizes = new (int W, int H)[levels];
        var current = source;
        for (var i = 0; i < levels; i++)
        {
            sizes[i] = (current.Width, current.Height);
            current = Downsample(current, reachX, reachY);
        }
        for (var i = levels - 1; i >= 0; i--)
            current = Upsample(current, sizes[i].W, sizes[i].H, reachX, reachY);
        return current;
    }

    private static void ForEachPixel(BlurImage destination, Func<float, float, Rgba> shade)
    {
        var pixels = destination.PremultipliedSrgb;
        var index = 0;
        for (var y = 0; y < destination.Height; y++)
        {
            var v = (y + 0.5f) / destination.Height;
            for (var x = 0; x < destination.Width; x++, index += 4)
            {
                var u = (x + 0.5f) / destination.Width;
                var color = shade(u, v);
                pixels[index + 0] = ColorSpace.ToByte(color.R);
                pixels[index + 1] = ColorSpace.ToByte(color.G);
                pixels[index + 2] = ColorSpace.ToByte(color.B);
                pixels[index + 3] = ColorSpace.ToByte(color.A);
            }
        }
    }

    /// <summary>Bilinear tap with clamp-to-edge, filtering the encoded premultiplied texels — the exact read the
    /// GPU's linear sampler performs on an 8-bit target.</summary>
    private static Rgba Sample(BlurImage image, float u, float v)
    {
        var tx = u * image.Width - 0.5f;
        var ty = v * image.Height - 0.5f;
        var x0 = (int)MathF.Floor(tx);
        var y0 = (int)MathF.Floor(ty);
        var fx = tx - x0;
        var fy = ty - y0;

        var x1 = Math.Clamp(x0 + 1, 0, image.Width - 1);
        var y1 = Math.Clamp(y0 + 1, 0, image.Height - 1);
        x0 = Math.Clamp(x0, 0, image.Width - 1);
        y0 = Math.Clamp(y0, 0, image.Height - 1);

        var t00 = Texel(image, x0, y0);
        var t10 = Texel(image, x1, y0);
        var t01 = Texel(image, x0, y1);
        var t11 = Texel(image, x1, y1);

        var w00 = (1 - fx) * (1 - fy);
        var w10 = fx * (1 - fy);
        var w01 = (1 - fx) * fy;
        var w11 = fx * fy;
        return t00 * w00 + t10 * w10 + t01 * w01 + t11 * w11;
    }

    private static Rgba Texel(BlurImage image, int x, int y)
    {
        var i = (y * image.Width + x) * 4;
        var pixels = image.PremultipliedSrgb;
        return new Rgba(pixels[i + 0] / 255f, pixels[i + 1] / 255f, pixels[i + 2] / 255f, pixels[i + 3] / 255f);
    }

    /// <summary>A float accumulator for premultiplied RGBA, each channel a fraction of its byte.</summary>
    private readonly record struct Rgba(float R, float G, float B, float A)
    {
        public static Rgba operator *(Rgba c, float s) => new(c.R * s, c.G * s, c.B * s, c.A * s);
        public static Rgba operator +(Rgba a, Rgba b) => new(a.R + b.R, a.G + b.G, a.B + b.B, a.A + b.A);
    }
}
