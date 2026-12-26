using System.Globalization;
using System.Xml;

namespace eQuantic.UI.Build;

/// <summary>
/// An SVG's size is its root's <c>width</c> and <c>height</c> where both are absolute lengths, in CSS pixels; with one of
/// them absolute and a <c>viewBox</c>, the other follows its shape, as both browsers compute it; with neither, the
/// <c>viewBox</c>'s own. A browser reports no size of its own for a file that states only a <c>viewBox</c> (it fits the
/// shape into 300 by 150, and two engines answer differently), so what such a member holds of the browser's is the aspect.
/// </summary>
public sealed class SvgHeader : PictureHeader
{
    /// <inheritdoc />
    protected override ImageRead ReadHeader(ReadOnlySpan<byte> head)
    {
        using var stream = new MemoryStream(head.ToArray());
        try
        {
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
            });
            reader.MoveToContent();
            if (reader.LocalName != "svg") return ImageRead.Refused("it is not an SVG");

            var width = Length(reader.GetAttribute("width"));
            var height = Length(reader.GetAttribute("height"));
            if (width is { } wide && height is { } tall) return ImageRead.Of(wide, tall);
            if (ViewBox(reader.GetAttribute("viewBox")) is not { } box)
                return ImageRead.Refused("it states neither an absolute width and height nor a viewBox");
            if (width is { } only) return ImageRead.Of(only, only * box.Height / box.Width);
            if (height is { } alone) return ImageRead.Of(alone * box.Width / box.Height, alone);
            return ImageRead.Of(box.Width, box.Height);
        }
        catch (XmlException broken)
        {
            // Where the reading stopped, never the parser's text, which quotes what the file holds.
            if (head.IndexOf("<!ENTITY"u8) >= 0) return ImageRead.Refused("it states entities of its own, which the build does not read");
            return ImageRead.Refused($"it is not XML (line {broken.LineNumber}, position {broken.LinePosition})");
        }
    }

    /// <summary>A length in CSS pixels, or null where it is no absolute one: a percentage, a font's or a window's unit.</summary>
    private static float? Length(string? written)
    {
        if (written?.Trim() is not { Length: > 0 } text) return null;
        var digits = text.Length;
        while (digits > 0 && char.IsLetter(text[digits - 1])) digits--;
        float? pixels = text[digits..].ToLowerInvariant() switch
        {
            "" or "px" => 1,
            "pt" => 96f / 72,
            "pc" => 16,
            "in" => 96,
            "cm" => 96f / 2.54f,
            "mm" => 96f / 25.4f,
            "q" => 96f / 101.6f,
            _ => null,
        };
        return pixels is { } unit
               && float.TryParse(text[..digits], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value * unit
            : null;
    }

    private static (float Width, float Height)? ViewBox(string? written)
    {
        var numbers = written?.Split([' ', ',', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        return numbers is { Length: 4 }
               && float.TryParse(numbers[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var width)
               && float.TryParse(numbers[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var height)
               && width > 0 && height > 0
            ? (width, height)
            : null;
    }
}
