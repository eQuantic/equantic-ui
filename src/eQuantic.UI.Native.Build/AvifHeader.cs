using System.Buffers.Binary;

namespace eQuantic.UI.Build;

/// <summary>
/// An AVIF states a size per item: the primary item's (<c>pitm</c>) spatial extent (<c>ispe</c>), found through the
/// properties associated with it (<c>ipma</c>, into <c>ipco</c>). A rotation of a quarter turn (<c>irot</c>) swaps the two,
/// as a browser draws it. A clean aperture (<c>clap</c>) crops what is shown and is not read.
/// </summary>
public sealed class AvifHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head)
    {
        if (!head[4..8].SequenceEqual("ftyp"u8)) return ImageRead.Refused("it is not an AVIF");
        if (!IsoBox.Find(head, "meta"u8, out var meta)) return ImageRead.Refused("it has no metadata box");
        // `meta` is a full box: a version and flags before its children.
        var children = meta[4..];
        if (!IsoBox.Find(children, "pitm"u8, out var pitm)
            || !IsoBox.Find(children, "iprp"u8, out var iprp)
            || !IsoBox.Find(iprp, "ipco"u8, out var properties)
            || !IsoBox.Find(iprp, "ipma"u8, out var associations))
            return ImageRead.Refused("it names no primary item with properties");

        var primary = pitm[0] == 0
            ? BinaryPrimitives.ReadUInt16BigEndian(pitm[4..6])
            : BinaryPrimitives.ReadUInt32BigEndian(pitm[4..8]);

        ImageRead? size = null;
        var quarter = false;
        var associated = AssociatedWith(primary, associations);
        var at = 0;
        // A property is named by its place in `ipco`, from 1.
        for (var index = 1; IsoBox.Next(properties, ref at, out var type, out var property); index++)
        {
            if (!associated.Contains(index)) continue;
            if (type.SequenceEqual("clap"u8)) return ImageRead.Refused("its primary item has a clean aperture");
            if (type.SequenceEqual("irot"u8)) quarter = (property[0] & 1) == 1;
            if (type.SequenceEqual("ispe"u8))
                size = ImageRead.Of(BinaryPrimitives.ReadUInt32BigEndian(property[4..8]),
                    BinaryPrimitives.ReadUInt32BigEndian(property[8..12]));
        }

        if (size is not { } read) return ImageRead.Refused("its primary item states no spatial extent");
        return quarter && read.Refusal is null ? ImageRead.Of(read.Height, read.Width) : read;
    }

    private static List<int> AssociatedWith(uint item, ReadOnlySpan<byte> ipma)
    {
        var (version, wide) = (ipma[0], (ipma[3] & 1) == 1);
        var count = BinaryPrimitives.ReadUInt32BigEndian(ipma[4..8]);
        var at = 8;
        for (var entry = 0; entry < count; entry++)
        {
            uint id;
            if (version < 1)
            {
                id = BinaryPrimitives.ReadUInt16BigEndian(ipma[at..(at + 2)]);
                at += 2;
            }
            else
            {
                id = BinaryPrimitives.ReadUInt32BigEndian(ipma[at..(at + 4)]);
                at += 4;
            }

            var associations = ipma[at++];
            var indices = new List<int>(associations);
            for (var i = 0; i < associations; i++)
            {
                // The high bit says the property is essential; the rest is its place in `ipco`, from 1.
                indices.Add(wide ? (ipma[at] & 0x7F) << 8 | ipma[at + 1] : ipma[at] & 0x7F);
                at += wide ? 2 : 1;
            }

            if (id == item) return indices;
        }

        return [];
    }
}
