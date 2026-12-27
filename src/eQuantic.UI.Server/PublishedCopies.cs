using System.Collections.Concurrent;
using System.IO.Compression;

namespace eQuantic.UI.Server;

/// <summary>
/// The compressed copies a publish leaves beside each of an app's modules, <c>HomePage.js.br</c> and <c>HomePage.js.gz</c>
/// (#2338). The .NET SDK writes them at the best level of each encoding and <c>MapStaticAssets</c> alone answers with them;
/// the modules are answered by the SDK's own route, which compressed the module again for every request, at the quality an
/// answer is compressed at while it is written. A build that is not published has none, and nothing here is asked of it.
/// <para>
/// A copy is used once it has been read to be the module's: it decompresses to the module beside it. A module replaced in
/// a published folder keeps the old copy beside it, and a browser would run yesterday's code from it with no sign of it
/// (#361). It is read once, and again when either file changes.
/// </para>
/// </summary>
internal sealed class PublishedCopies
{
    private static readonly (string Encoding, string Extension, Func<Stream, Stream> Decompress)[] Kinds =
    [
        (CompressedCopies.Brotli, ".br", body => new BrotliStream(body, CompressionMode.Decompress)),
        (CompressedCopies.Gzip, ".gz", body => new GZipStream(body, CompressionMode.Decompress)),
    ];

    private readonly record struct Stamp(DateTime ModuleWritten, long ModuleLength, DateTime CopyWritten, long CopyLength);

    /// <summary>What reading a copy found, by the copy's path: only a file beside a module of the app has one.</summary>
    private readonly ConcurrentDictionary<string, (Stamp Stamp, bool IsTheModules)> _read = new(StringComparer.Ordinal);

    /// <summary>The encodings <paramref name="module"/> has a copy of its own in.</summary>
    public IReadOnlyList<string> Of(string module)
    {
        List<string>? encodings = null;
        foreach (var (encoding, extension, decompress) in Kinds)
            if (IsTheModules(module, module + extension, decompress)) (encodings ??= []).Add(encoding);
        return encodings ?? (IReadOnlyList<string>)[];
    }

    /// <summary>The path of the copy of <paramref name="module"/> in <paramref name="encoding"/>.</summary>
    public static string Path(string module, string encoding) =>
        module + Kinds.First(kind => kind.Encoding == encoding).Extension;

    private bool IsTheModules(string module, string copy, Func<Stream, Stream> decompress)
    {
        var copied = new FileInfo(copy);
        if (!copied.Exists) return false;
        var original = new FileInfo(module);
        var stamp = new Stamp(original.LastWriteTimeUtc, original.Length, copied.LastWriteTimeUtc, copied.Length);
        if (_read.TryGetValue(copy, out var read) && read.Stamp == stamp) return read.IsTheModules;
        var isTheModules = DecompressesTo(copy, module, decompress);
        _read[copy] = (stamp, isTheModules);
        return isTheModules;
    }

    private static bool DecompressesTo(string copy, string module, Func<Stream, Stream> decompress)
    {
        try
        {
            var expected = File.ReadAllBytes(module);
            using var reader = decompress(File.OpenRead(copy));
            using var decoded = new MemoryStream(expected.Length);
            reader.CopyTo(decoded);
            return decoded.GetBuffer().AsSpan(0, (int)decoded.Length).SequenceEqual(expected);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
