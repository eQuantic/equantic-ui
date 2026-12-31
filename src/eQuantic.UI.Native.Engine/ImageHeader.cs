using System.Buffers.Binary;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// How big an encoded image is and which way up it is shown, read from its HEADER — a few dozen bytes, without decoding
/// megabytes of pixels. A caller usually wants the dimensions to decide what to do next (a slot to
/// lay out, a size to warn about before uploading), and decoding first would cost far more than the
/// answer is worth.
/// <para>
/// Unknown formats answer (0, 0) rather than throwing: not knowing how big a picture is has never
/// been a reason to refuse to hand it over.
/// </para>
/// </summary>
public static class ImageHeader
{
    /// <summary>The size the picture is shown at, its orientation applied, as a browser's <c>naturalWidth</c> is.</summary>
    public static (int Width, int Height) Measure(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 16) return (0, 0);

        // PNG: the IHDR chunk is always first, at a fixed offset.
        if (IsPng(bytes))
            return bytes.Length < 24 ? (0, 0) : PngOrientation(bytes).Shown(
                BinaryPrimitives.ReadInt32BigEndian(bytes[16..20]), BinaryPrimitives.ReadInt32BigEndian(bytes[20..24]));

        // GIF: little-endian, right after the signature.
        if (IsGif(bytes))
            return (BinaryPrimitives.ReadUInt16LittleEndian(bytes[6..8]),
                    BinaryPrimitives.ReadUInt16LittleEndian(bytes[8..10]));

        if (!IsJpeg(bytes)) return (0, 0);
        var (width, height, orientation) = Jpeg(bytes);
        return orientation.Shown(width, height);
    }

    /// <summary>
    /// Which way up a browser shows the picture these bytes hold (#3072): the one reading of it, which the image loaders turn
    /// the decoded pixels by and the build states a picture's size by. Null for a format whose turn is not read here, HEIF
    /// and AVIF among them, where only the platform that decodes it can tell.
    /// <para>
    /// A WebP is upright whatever its EXIF says, as Chrome and Firefox show it (Safari turns it).
    /// </para>
    /// </summary>
    public static ImageOrientation? OrientationOf(ReadOnlySpan<byte> bytes)
    {
        if (IsPng(bytes)) return PngOrientation(bytes);
        if (IsJpeg(bytes)) return Jpeg(bytes).Orientation;
        if (IsGif(bytes) || (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8)))
            return ImageOrientation.Upright;
        return null;
    }

    private static bool IsPng(ReadOnlySpan<byte> bytes) =>
        bytes.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

    private static bool IsJpeg(ReadOnlySpan<byte> bytes) => bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8]);

    private static bool IsGif(ReadOnlySpan<byte> bytes) => bytes.StartsWith("GIF"u8);

    /// <summary>A PNG says it in an <c>eXIf</c> chunk before the picture's data. A browser ignores one that comes after.</summary>
    private static ImageOrientation PngOrientation(ReadOnlySpan<byte> bytes)
    {
        // Each chunk: a length, a type, the data and a checksum.
        long at = 8;
        while (at + 8 <= bytes.Length)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes[(int)at..]);
            var type = bytes.Slice((int)at + 4, 4);
            if (type.SequenceEqual("IDAT"u8)) break;
            if (type.SequenceEqual("eXIf"u8) && at + 8 + length <= bytes.Length) return Exif(bytes.Slice((int)at + 8, (int)length));
            at += 12 + length;
        }
        return ImageOrientation.Upright;
    }

    /// <summary>
    /// JPEG keeps its size in a START-OF-FRAME marker, and where that sits depends on everything
    /// before it — thumbnails, colour profiles, whatever the camera felt like adding. So the
    /// segments are walked, up to the picture's first scan: the EXIF a browser reads is the first there, and it may
    /// come after the frame header.
    /// </summary>
    private static (int Width, int Height, ImageOrientation Orientation) Jpeg(ReadOnlySpan<byte> bytes)
    {
        var (width, height) = (0, 0);
        ImageOrientation? orientation = null;
        var at = 2;
        while (at + 4 <= bytes.Length)
        {
            if (bytes[at] != 0xFF) { at++; continue; }         // resync: padding is legal here
            var marker = bytes[at + 1];
            if (marker == 0xFF) { at++; continue; }
            if (marker is 0xD8 or 0x01 or >= 0xD0 and <= 0xD7) { at += 2; continue; }
            if (marker is 0xD9 or 0xDA) break;                  // the end, or the first scan

            var length = BinaryPrimitives.ReadUInt16BigEndian(bytes[(at + 2)..(at + 4)]);
            if (length < 2) break;                              // malformed; stop rather than spin
            var data = bytes[(at + 4)..Math.Min(bytes.Length, at + 2 + length)];
            // C0..CF are the frame headers, except C4 (Huffman), C8 (extension) and CC (arithmetic).
            if (width == 0 && marker is >= 0xC0 and <= 0xCF && marker is not (0xC4 or 0xC8 or 0xCC) && data.Length >= 5)
                (width, height) = (BinaryPrimitives.ReadUInt16BigEndian(data[3..5]), BinaryPrimitives.ReadUInt16BigEndian(data[1..3]));
            else if (orientation is null && marker == 0xE1 && data.StartsWith("Exif\0\0"u8))
                orientation = Exif(data[6..]);
            at += 2 + length;
        }
        return (width, height, orientation ?? ImageOrientation.Upright);
    }

    /// <summary>The orientation of an EXIF block, tag 0x0112 of the first directory of its TIFF structure.</summary>
    private static ImageOrientation Exif(ReadOnlySpan<byte> tiff)
    {
        var little = tiff.StartsWith("II"u8);
        if (tiff.Length < 8 || (!little && !tiff.StartsWith("MM"u8))) return ImageOrientation.Upright;

        int Short(ReadOnlySpan<byte> at) =>
            little ? BinaryPrimitives.ReadUInt16LittleEndian(at) : BinaryPrimitives.ReadUInt16BigEndian(at);

        long directory = little
            ? BinaryPrimitives.ReadUInt32LittleEndian(tiff[4..8])
            : BinaryPrimitives.ReadUInt32BigEndian(tiff[4..8]);
        if (directory + 2 > tiff.Length) return ImageOrientation.Upright;
        var entries = Short(tiff[(int)directory..]);
        for (var i = 0; i < entries; i++)
        {
            var entry = (int)directory + 2 + i * 12;
            if (entry + 12 > tiff.Length) break;
            if (Short(tiff[entry..]) == 0x0112) return new ImageOrientation(Short(tiff[(entry + 8)..]));
        }
        return ImageOrientation.Upright;
    }
}
