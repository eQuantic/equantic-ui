using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>The boxes an ISO base media file is made of, which an AVIF is: a length, a four-letter type, a payload.</summary>
public static class IsoBox
{
    /// <summary>The payload of the first box of <paramref name="type"/> among those <paramref name="boxes"/> holds.</summary>
    public static bool Find(ReadOnlySpan<byte> boxes, ReadOnlySpan<byte> type, out ReadOnlySpan<byte> payload)
    {
        var at = 0;
        while (Next(boxes, ref at, out var name, out var found))
        {
            if (!name.SequenceEqual(type)) continue;
            payload = found;
            return true;
        }

        payload = default;
        return false;
    }

    /// <summary>The box that starts at <paramref name="at"/>, which moves past it. A box cut short keeps what there is.</summary>
    public static bool Next(ReadOnlySpan<byte> boxes, scoped ref int at, out ReadOnlySpan<byte> type, out ReadOnlySpan<byte> payload)
    {
        type = default;
        payload = default;
        if (at + 8 > boxes.Length) return false;

        long length = BinaryPrimitives.ReadUInt32BigEndian(boxes[at..]);
        type = boxes.Slice(at + 4, 4);
        var header = 8;
        if (length == 1)
        {
            if (at + 16 > boxes.Length) return false;
            length = (long)Math.Min(BinaryPrimitives.ReadUInt64BigEndian(boxes[(at + 8)..]), int.MaxValue);
            header = 16;
        }
        // A length of 0 is the rest of the file.
        else if (length == 0) length = boxes.Length - at;

        if (length < header) return false;
        var end = (int)Math.Min(at + length, boxes.Length);
        payload = boxes[(at + header)..end];
        at = end;
        return true;
    }
}
