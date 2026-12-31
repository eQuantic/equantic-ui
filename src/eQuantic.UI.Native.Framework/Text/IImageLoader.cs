using System.Runtime.InteropServices;
using eQuantic.UI.Native.Engine;

namespace eQuantic.UI.Native.Framework;

/// <summary>A decoded image: straight sRGB RGBA bytes (4 per pixel).</summary>
public sealed record RgbaImage(int Width, int Height, byte[] Rgba)
{
    /// <summary>
    /// The bytes an image of <paramref name="width"/> by <paramref name="height"/> pixels holds as RGBA, counted
    /// in a type no product of two pixel counts overflows, which a loader asks before it allocates (#1949).
    /// <para>
    /// Counted in <c>int</c>, the product wrapped: a header claiming 65,536 by 65,537 pixels came to 262,144
    /// bytes, a buffer far shorter than the pixels it describes, which a raster tile then read past in the
    /// middle of a frame. An image whose bytes an array cannot hold is refused here, naming its size, as .NET
    /// refuses an array longer than <see cref="Array.MaxLength"/>, and never cut short.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A side of no pixels, or fewer.</exception>
    /// <exception cref="NotSupportedException">Pixels more than an array of bytes holds.</exception>
    public static int ByteCount(ulong width, ulong height)
    {
        ArgumentOutOfRangeException.ThrowIfZero(width);
        ArgumentOutOfRangeException.ThrowIfZero(height);
        // The pixels first: two 64-bit counts multiply within UInt128, and four bytes a pixel on top of that could
        // wrap it, (2^63)² × 4 being 2^128, which came back as 0 (round 1 of #1949's review).
        var pixels = (UInt128)width * height;
        if (pixels > (UInt128)(Array.MaxLength / 4))
            throw new NotSupportedException(
                $"An image of {width} × {height} pixels needs {(System.Numerics.BigInteger)pixels * 4} bytes of RGBA, more than an array holds ({Array.MaxLength}).");
        return (int)(pixels * 4);
    }

    /// <summary>
    /// The picture as it is shown, from pixels decoded as they are stored: turned and mirrored by
    /// <paramref name="orientation"/>, and itself when that is upright (#3072). The platforms' decoders leave the turn to
    /// their caller, so every loader asks for it here.
    /// </summary>
    public RgbaImage Turned(ImageOrientation orientation)
    {
        if (orientation == ImageOrientation.Upright) return this;

        // Where the first pixel shown is stored, and how far apart two are stored that are shown side by side and one
        // above the other.
        var (first, across, down) = orientation.Exif switch
        {
            2 => (Width - 1, -1, Width),
            3 => (Width * Height - 1, -1, -Width),
            4 => (Width * (Height - 1), 1, -Width),
            5 => (0, Width, 1),
            6 => (Width * (Height - 1), -Width, 1),
            7 => (Width * Height - 1, -Width, -1),
            _ => (Width - 1, Width, -1),
        };
        var (width, height) = orientation.Shown(Width, Height);
        var turned = new byte[Rgba.Length];
        var stored = MemoryMarshal.Cast<byte, uint>(Rgba.AsSpan());
        var shown = MemoryMarshal.Cast<byte, uint>(turned.AsSpan());
        var next = 0;
        for (var y = 0; y < height; y++)
        {
            var from = first + y * down;
            for (var x = 0; x < width; x++, from += across) shown[next++] = stored[from];
        }
        return new RgbaImage(width, height, turned);
    }
}

/// <summary>
/// The platform image service (W4, the last Texture consumer): resolves an <c>Image.Source</c> to
/// decoded RGBA. Platform-owned, zero third-party — macOS decodes through ImageIO/CoreGraphics;
/// tests hand fakes in. Null (headless) keeps the SurfaceSubtle placeholder box. v1 sources are
/// local paths/bundled assets; URLs and async loading states are the fence.
/// <para>
/// A source the loader cannot read answers null. An image whose pixels an array cannot hold is no such
/// source: the loader asks <see cref="RgbaImage.ByteCount"/> before it allocates, and its
/// <see cref="NotSupportedException"/>, which names the image's size, reaches the caller (#1949).
/// </para>
/// </summary>
public interface IImageLoader
{
    RgbaImage? Load(string source);
}
