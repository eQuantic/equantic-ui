namespace eQuantic.UI.Tests;

/// <summary>
/// An encoded picture, and the pixels every platform's loader answers for it: straight sRGB RGBA, row by row. A lossy
/// format says how far a colour may be from the one it was made from, and the two columns where the halves of such a
/// picture meet are not read, since it keeps the colours at half the size and each decoder mixes them there its own way.
/// </summary>
public sealed record PictureCase(string Name, string MediaType, string Encoded, int Width, int Height, int Tolerance, byte[] Expected)
{
    /// <summary>How near another colour a pixel is not read, in a lossy picture of more than two.</summary>
    public int Blend { get; init; }

    /// <summary>The picture as a source an <c>Image</c> takes.</summary>
    public string Source => $"data:{MediaType};base64,{Encoded}";

    public byte[] Bytes => Convert.FromBase64String(Encoded);

    /// <summary>What <paramref name="rgba"/> gets wrong, or null when it is the picture.</summary>
    public string? Difference(int width, int height, byte[] rgba)
    {
        if ((width, height) != (Width, Height)) return $"{width}x{height} where the picture is {Width}x{Height}";
        if (rgba.Length != Width * Height * 4) return $"{rgba.Length} bytes for {Width}x{Height} pixels";
        for (var pixel = 0; pixel < Width * Height; pixel++)
        {
            var halves = Expected.Length != rgba.Length;
            if (halves && Tolerance > 0 && (pixel % Width) - (Width / 2) is -1 or 0) continue;
            if (Blend > 0 && Blends(pixel % Width, pixel / Width)) continue;
            var expected = Expected.AsSpan(!halves ? pixel * 4 : pixel % Width < Width / 2 ? 0 : 4, 4);
            var read = rgba.AsSpan(pixel * 4, 4);
            // A pixel with no alpha paints nothing, and a platform that premultiplies no longer knows its colour.
            var same = read[3] == expected[3];
            for (var channel = 0; same && expected[3] != 0 && channel < 3; channel++)
                same = Math.Abs(read[channel] - expected[channel]) <= Tolerance;
            if (!same)
                return $"pixel {pixel} is {string.Join(",", read.ToArray())} where {string.Join(",", expected.ToArray())} was drawn";
        }
        return null;
    }

    private bool Blends(int x, int y)
    {
        ReadOnlySpan<byte> At(int column, int row) =>
            Expected.AsSpan((Math.Clamp(row, 0, Height - 1) * Width + Math.Clamp(column, 0, Width - 1)) * 4, 4);
        return !At(x - Blend, y).SequenceEqual(At(x + Blend, y)) || !At(x, y - Blend).SequenceEqual(At(x, y + Blend));
    }
}
