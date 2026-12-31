namespace eQuantic.UI.Build;

/// <summary>
/// One question asked of a picture file (#682): what size does it state, as a browser displays it? One reader per
/// format, each reading the header and decoding nothing. No image library: eqicon ships inside both SDKs and runs in
/// every build, so a native codec here would be a library every app installs to read a few dozen bytes a file.
/// </summary>
public abstract class PictureHeader
{
    /// <summary>A header is read this far and no further, the optimizer's own bound (<c>SourceImage.MaxHeaderBytes</c>).</summary>
    public const int MaxBytes = 16 * 1024 * 1024;

    private static readonly Dictionary<string, Func<PictureHeader>> Readers = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = () => new PngHeader(),
        [".jpg"] = () => new JpegHeader(),
        [".jpeg"] = () => new JpegHeader(),
        [".gif"] = () => new GifHeader(),
        [".webp"] = () => new WebpHeader(),
        [".avif"] = () => new AvifHeader(),
        [".svg"] = () => new SvgHeader(),
    };

    /// <summary>The extensions of the files that are pictures, which the web SDK's targets list too.</summary>
    public static IReadOnlyCollection<string> Extensions => Readers.Keys;

    /// <summary>The reader of the format <paramref name="extension"/> names, or null for a file that is no picture.</summary>
    public static PictureHeader? For(string extension) => Readers.TryGetValue(extension, out var reader) ? reader() : null;

    /// <summary>What the file at <paramref name="path"/> states.</summary>
    public ImageRead Read(string path)
    {
        using var stream = File.OpenRead(path);
        var head = new byte[(int)Math.Min(stream.Length, MaxBytes)];
        stream.ReadExactly(head);
        var read = Read(head);
        return read.Refusal is not null && stream.Length > MaxBytes
            ? ImageRead.Refused($"its header runs past {MaxBytes / (1024 * 1024)} MB ({read.Refusal})")
            : read;
    }

    /// <summary>What these first bytes of a file state.</summary>
    public ImageRead Read(byte[] head)
    {
        try
        {
            return ReadHeader(head);
        }
        catch (Exception short_) when (short_ is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            return ImageRead.Refused("it ends before its header states a size");
        }
    }

    /// <summary>The format's own reading, free to index past the end of a file that is too short.</summary>
    protected abstract ImageRead ReadHeader(ReadOnlySpan<byte> head);
}
