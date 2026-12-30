using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>
/// A WebP's first chunk states its size: the canvas of an extended file (<c>VP8X</c>: an alpha, an animation, metadata),
/// the frame of a lossy one (<c>VP8 </c>) or of a lossless one (<c>VP8L</c>).
/// </summary>
public sealed class WebpHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head)
    {
        if (!head[..4].SequenceEqual("RIFF"u8) || !head[8..12].SequenceEqual("WEBP"u8))
            return ImageRead.Refused("it is not a WebP");

        var chunk = head[12..16];
        var data = head[20..];
        // Fourteen bits a side in both frame formats, and twenty-four in the canvas's, less one where stated so.
        if (chunk.SequenceEqual("VP8X"u8))
            return ImageRead.Of(1 + (data[4] | data[5] << 8 | data[6] << 16), 1 + (data[7] | data[8] << 8 | data[9] << 16));
        if (chunk.SequenceEqual("VP8 "u8) && data[3] == 0x9D && data[4] == 0x01 && data[5] == 0x2A)
            return ImageRead.Of(BinaryPrimitives.ReadUInt16LittleEndian(data[6..8]) & 0x3FFF,
                BinaryPrimitives.ReadUInt16LittleEndian(data[8..10]) & 0x3FFF);
        if (chunk.SequenceEqual("VP8L"u8) && data[0] == 0x2F)
        {
            var bits = BinaryPrimitives.ReadUInt32LittleEndian(data[1..5]);
            return ImageRead.Of(1 + (bits & 0x3FFF), 1 + (bits >> 14 & 0x3FFF));
        }

        return ImageRead.Refused("its first chunk states no size");
    }
}
