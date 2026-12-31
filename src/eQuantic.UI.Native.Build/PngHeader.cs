using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>
/// A PNG states its size in <c>IHDR</c>, its first chunk. A browser turns one by the orientation of an <c>eXIf</c> chunk
/// that stands before the picture's data (measured in Chromium 145 and Firefox 146, which ignore one after it).
/// </summary>
public sealed class PngHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head)
    {
        if (!head[..8].SequenceEqual<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) || !head[12..16].SequenceEqual("IHDR"u8))
            return ImageRead.Refused("it is not a PNG");

        var width = BinaryPrimitives.ReadUInt32BigEndian(head[16..20]);
        var height = BinaryPrimitives.ReadUInt32BigEndian(head[20..24]);
        // Each chunk after IHDR: a length, a type, the data and a checksum. Nothing past the picture's data is read.
        long at = 33;
        while (at + 8 <= head.Length)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(head[(int)at..]);
            var type = head.Slice((int)at + 4, 4);
            if (type.SequenceEqual("IDAT"u8)) break;
            if (type.SequenceEqual("eXIf"u8) && at + 8 + length <= head.Length
                && ExifOrientation.LaysOnItsSide(head.Slice((int)at + 8, (int)length)))
                return ImageRead.Of(height, width);
            at += 12 + length;
        }

        return ImageRead.Of(width, height);
    }
}
