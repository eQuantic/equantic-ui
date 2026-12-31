using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>
/// A JPEG states its size in its first frame header (<c>SOFn</c>), of the pixels as they are stored. A browser turns
/// the picture by the EXIF orientation of its <c>APP1</c>, so where that lies on a side (5 to 8) the two are swapped.
/// </summary>
public sealed class JpegHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head)
    {
        if (head[0] != 0xFF || head[1] != 0xD8) return ImageRead.Refused("it is not a JPEG");

        var turned = false;
        var at = 2;
        while (true)
        {
            if (head[at] != 0xFF) return ImageRead.Refused("its markers are broken before a frame header");
            while (head[at] == 0xFF) at++;
            var marker = head[at++];
            // Markers that stand alone carry no length.
            if (marker is 0x01 or (>= 0xD0 and <= 0xD8)) continue;
            if (marker is 0xD9 or 0xDA) return ImageRead.Refused("it has no frame header before its picture");

            var length = BinaryPrimitives.ReadUInt16BigEndian(head[at..(at + 2)]);
            if (length < 2) return ImageRead.Refused("its markers are broken before a frame header");
            // Start of frame: every SOF but DHT (C4), JPG (C8) and DAC (CC).
            if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                var height = BinaryPrimitives.ReadUInt16BigEndian(head[(at + 3)..(at + 5)]);
                var width = BinaryPrimitives.ReadUInt16BigEndian(head[(at + 5)..(at + 7)]);
                return turned ? ImageRead.Of(height, width) : ImageRead.Of(width, height);
            }

            if (marker == 0xE1 && head[(at + 2)..(at + length)] is var app1 && app1.Length > 6 && app1[..6].SequenceEqual("Exif\0\0"u8))
                turned = ExifOrientation.LaysOnItsSide(app1[6..]);
            at += length;
        }
    }
}
