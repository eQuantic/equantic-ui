using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>A GIF's size is its logical screen's, right after the signature.</summary>
public sealed class GifHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head) =>
        head[..6].SequenceEqual("GIF89a"u8) || head[..6].SequenceEqual("GIF87a"u8)
            ? ImageRead.Of(BinaryPrimitives.ReadUInt16LittleEndian(head[6..8]), BinaryPrimitives.ReadUInt16LittleEndian(head[8..10]))
            : ImageRead.Refused("it is not a GIF");
}
