using System.Runtime.InteropServices;
using Android.Graphics;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using ColorSpace = Android.Graphics.ColorSpace;
using ExifInterface = Android.Media.ExifInterface;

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
        DataUri.BytesOf(source) is { } encoded
            ? Decode(options => BitmapFactory.DecodeByteArray(encoded, 0, encoded.Length, options))
                ?.Turned(ImageHeader.OrientationOf(encoded) ?? OrientationOf(encoded))
            : null;

    /// <summary>
    /// What Android says of a format the header's reader does not know, a HEIF and an AVIF, whose turn is in their
    /// container. <see cref="BitmapFactory"/> decodes both as they are stored, as it does the others.
    /// </summary>
    private static ImageOrientation OrientationOf(byte[] encoded)
    {
        try
        {
            using var stream = new MemoryStream(encoded, writable: false);
            using var exif = new ExifInterface(stream);
            return new ImageOrientation(exif.GetAttributeInt(ExifInterface.TagOrientation, 1));
        }
        catch (Java.IO.IOException)
        {
            return ImageOrientation.Upright;     // a format this version's reader does not know either
        }
    }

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
            InPreferredColorSpace = ColorSpace.Get(ColorSpace.Named.Srgb!),
        };
        using var bitmap = decode(options);
        if (bitmap is null) return null;
        try
        {
            var rgba = new byte[length];
            // The configuration asked for is a hint: a picture of sixteen bits a channel comes in half floats whatever it
            // says, and Android 8 leaves a GIF in its palette, a byte a pixel, with no configuration at all.
            if (Bitmap.Config.Argb8888!.Equals(bitmap.GetConfig())) CopyBytes(bitmap, rgba);
            else ReadColors(bitmap, rgba);
            return new RgbaImage(bitmap.Width, bitmap.Height, rgba);
        }
        finally
        {
            // Disposing lets go of the reference and leaves the pixels to Java's collector, which does not count them:
            // the megabytes of a photograph would wait for a collection nothing asks for.
            bitmap.Recycle();
        }
    }

    /// <summary>ARGB_8888 is R, G, B, A in memory, which is the engine's own order. A row may be padded.</summary>
    private static void CopyBytes(Bitmap bitmap, byte[] rgba)
    {
        var stride = bitmap.Width * 4;
        var pixels = bitmap.LockPixels();
        try
        {
            for (var row = 0; row < bitmap.Height; row++)
                Marshal.Copy(pixels + (nint)row * bitmap.RowBytes, rgba, row * stride, stride);
        }
        finally
        {
            bitmap.UnlockPixels();
        }
    }

    /// <summary>
    /// Any other layout, a row at a time through the platform's own reading, which answers straight sRGB colours whatever
    /// the bitmap holds. Its copy to ARGB_8888 is not that: Android 9's writes a half float's linear light as it is, and a
    /// grey of 128 comes to 55.
    /// </summary>
    private static void ReadColors(Bitmap bitmap, byte[] rgba)
    {
        var colors = new int[bitmap.Width];
        var next = 0;
        for (var row = 0; row < bitmap.Height; row++)
        {
            bitmap.GetPixels(colors, 0, colors.Length, 0, row, colors.Length, 1);
            foreach (var argb in colors)
            {
                rgba[next++] = (byte)(argb >> 16);
                rgba[next++] = (byte)(argb >> 8);
                rgba[next++] = (byte)argb;
                rgba[next++] = (byte)(argb >> 24);
            }
        }
    }
}
