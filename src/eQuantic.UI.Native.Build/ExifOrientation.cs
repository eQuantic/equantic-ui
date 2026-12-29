using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>
/// The orientation an EXIF block states (tag 0x0112 of its first directory), which a browser turns a JPEG and a PNG by.
/// </summary>
public static class ExifOrientation
{
    /// <summary>Whether <paramref name="tiff"/>, the TIFF structure of an EXIF block, lays the picture on a side (5 to 8),
    /// so its width is shown as its height.</summary>
    public static bool LaysOnItsSide(ReadOnlySpan<byte> tiff)
    {
        if (tiff.Length < 8) return false;
        var little = tiff[..2].SequenceEqual("II"u8);
        if (!little && !tiff[..2].SequenceEqual("MM"u8)) return false;

        static int Short(ReadOnlySpan<byte> at, bool little) =>
            little ? BinaryPrimitives.ReadUInt16LittleEndian(at) : BinaryPrimitives.ReadUInt16BigEndian(at);

        long directory = little
            ? BinaryPrimitives.ReadUInt32LittleEndian(tiff[4..8])
            : BinaryPrimitives.ReadUInt32BigEndian(tiff[4..8]);
        if (directory + 2 > tiff.Length) return false;
        var entries = Short(tiff[(int)directory..], little);
        for (var i = 0; i < entries; i++)
        {
            var entry = (int)directory + 2 + i * 12;
            if (entry + 12 > tiff.Length) return false;
            if (Short(tiff[entry..], little) == 0x0112) return Short(tiff[(entry + 8)..], little) is >= 5 and <= 8;
        }

        return false;
    }
}
