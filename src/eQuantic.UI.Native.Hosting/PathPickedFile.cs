using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// A file a person chose or dropped on a desktop, read from where it lies (#1216). The path stays inside: a page
/// gets the file's name, its type and its size, and reads its content, as a browser's <c>File</c> gives them,
/// and never learns where on the machine the file is.
/// <para>
/// The content is read when it is asked for, not when the file is chosen, so a large file a page only lists costs
/// nothing, and what is read is the file as it is at that moment, as a browser reads a <c>File</c>.
/// </para>
/// </summary>
public sealed class PathPickedFile : PickedFile
{
    private readonly string _path;

    private PathPickedFile(string path, string mimeType, long size)
        : base(Path.GetFileName(path), mimeType, size) => _path = path;

    /// <summary>The file at <paramref name="path"/>, of <paramref name="mimeType"/>, or null when there is no file
    /// there to read: a folder, or one gone or out of reach since it was chosen.</summary>
    public static PathPickedFile? At(string path, string mimeType)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? new PathPickedFile(info.FullName, mimeType, info.Length) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public override async ValueTask<byte[]> ReadAllBytesAsync(CancellationToken cancellationToken = default) =>
        await File.ReadAllBytesAsync(_path, cancellationToken);

    /// <summary>The content as text, UTF-8 unless the file begins with another encoding's mark, as a browser's
    /// <c>File.text()</c> reads it.</summary>
    public override async ValueTask<string> ReadAllTextAsync(CancellationToken cancellationToken = default) =>
        await File.ReadAllTextAsync(_path, cancellationToken);
}
