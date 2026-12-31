using Android.Graphics;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using AndroidColorSpace = Android.Graphics.ColorSpace;
using ColorSpace = eQuantic.UI.Native.Engine.ColorSpace;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// Pictures on Android, through the platform's own decoder, SYSTEM only (the zero third-party rule; the twin of
/// ImageIO on Apple and WIC on Windows): any format the OS decodes (PNG, JPEG, GIF, WebP, BMP, HEIF from Android 9)
/// lands as straight sRGB RGBA for the engine's Rgba8 texture path. Stateless: the HOST keeps the decoded pictures.
/// Sources are local file paths and data URIs, as on the other shells.
/// <para>
/// <see cref="BitmapFactory"/> and not <c>ImageDecoder</c>, which starts at Android 9 where the shell starts at 8, so
/// every version decodes through the same code (#302).
/// </para>
/// </summary>
public sealed class AndroidImageLoader : IImageLoader
{
    public RgbaImage? Load(string source) =>
        DataUri.TryDecode(source, out var inline)
            ? Decode(options => BitmapFactory.DecodeByteArray(inline!, 0, inline!.Length, options))
            : File.Exists(source) ? Decode(options => BitmapFactory.DecodeFile(source, options)) : null;

    private static RgbaImage? Decode(Func<BitmapFactory.Options, Bitmap?> decode)
    {
        // The header alone first: the size is counted before the system allocates a pixel, so an image whose pixels an
        // array cannot hold is refused with its size, as on the other shells (#1949).
        using var header = new BitmapFactory.Options { InJustDecodeBounds = true };
        using (decode(header)) { }
        if (header.OutWidth <= 0 || header.OutHeight <= 0) return null;
        var length = RgbaImage.ByteCount((ulong)header.OutWidth, (ulong)header.OutHeight);

        // Straight alpha is the engine's contract, and the decoder answers it directly: no pass takes the alpha back
        // out of the colours, which loses the ones under a low alpha.
        using var options = new BitmapFactory.Options
        {
            InPremultiplied = false,
            InScaled = false,
            InPreferredConfig = Bitmap.Config.Argb8888,
            InPreferredColorSpace = AndroidColorSpace.Get(AndroidColorSpace.Named.Srgb!),
        };
        using var bitmap = decode(options);
        if (bitmap is null) return null;
        try
        {
            var pixels = bitmap.LockPixels();
            if (pixels == IntPtr.Zero) return null;
            try
            {
                var rgba = new byte[length];
                // The configuration asked for is a hint: a picture of sixteen bits a channel comes in half floats
                // whatever it says.
                if (Bitmap.Config.RgbaF16!.Equals(bitmap.GetConfig())) ReadHalfFloats(bitmap, pixels, rgba);
                else ReadBytes(bitmap, pixels, rgba);
                return new RgbaImage(bitmap.Width, bitmap.Height, rgba);
            }
            finally
            {
                bitmap.UnlockPixels();
            }
        }
        finally
        {
            // Disposing lets go of the reference and leaves the pixels to Java's collector, which does not count them:
            // the megabytes of a photograph would wait for a collection nothing asks for.
            bitmap.Recycle();
        }
    }

    /// <summary>ARGB_8888 is R, G, B, A in memory, which is the engine's own order. A row may be padded.</summary>
    private static unsafe void ReadBytes(Bitmap bitmap, IntPtr pixels, Span<byte> rgba)
    {
        var stride = bitmap.Width * 4;
        for (var row = 0; row < bitmap.Height; row++)
            new ReadOnlySpan<byte>((byte*)pixels + (nint)row * bitmap.RowBytes, stride).CopyTo(rgba.Slice(row * stride, stride));
    }

    /// <summary>
    /// Four half floats a pixel, brought down to eight bits. On Android 9 they hold LINEAR light and on 16 the encoded
    /// colour, and the bitmap says which. Its own copy to eight bits is not used, because Android 9's writes the linear
    /// values as they are, and a grey of 128 comes to 55.
    /// </summary>
    private static unsafe void ReadHalfFloats(Bitmap bitmap, IntPtr pixels, Span<byte> rgba)
    {
        var linear = AndroidColorSpace.Get(AndroidColorSpace.Named.LinearExtendedSrgb!).Equals(bitmap.ColorSpace);
        var stride = bitmap.Width * 4;
        for (var row = 0; row < bitmap.Height; row++)
        {
            var halves = new ReadOnlySpan<Half>((byte*)pixels + (nint)row * bitmap.RowBytes, stride);
            var bytes = rgba.Slice(row * stride, stride);
            for (var channel = 0; channel < stride; channel++)
            {
                var value = (float)halves[channel];
                bytes[channel] = linear && channel % 4 != 3
                    ? ColorSpace.LinearToSrgb(value)
                    : ColorSpace.ToByte(value);
            }
        }
    }
}
