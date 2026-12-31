using System.Buffers.Binary;
using eQuantic.UI.Native.Engine;

namespace eQuantic.UI.Build;

/// <summary>
/// A PNG states its size in <c>IHDR</c>, its first chunk. A browser turns one by the orientation of an <c>eXIf</c> chunk
/// that stands before the picture's data (measured in Chromium 145 and Firefox 146, which ignore one after it), which
/// <see cref="ImageHeader.OrientationOf"/> reads.
/// </summary>
public sealed class PngHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head)
    {
        if (!head[..8].SequenceEqual<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) || !head[12..16].SequenceEqual("IHDR"u8))
            return ImageRead.Refused("it is not a PNG");

        var width = BinaryPrimitives.ReadInt32BigEndian(head[16..20]);
        var height = BinaryPrimitives.ReadInt32BigEndian(head[20..24]);
        var shown = (ImageHeader.OrientationOf(head) ?? ImageOrientation.Upright).Shown(width, height);
        return ImageRead.Of(shown.Width, shown.Height);
    }
}
