using System.IO.Compression;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The modules of the runtime's set compressed once, by the build that wrote them (#2338): each in Brotli at its best
/// quality and in gzip at its best level, under a folder named by the encoding (<c>br/</c>, <c>gzip/</c>), at the path the
/// module has in the set. The Server embeds them beside the set and answers a browser with these bytes. A module was
/// compressed again for every request, at the quality an answer is compressed at while it is written: the core left in
/// about 194 KB where it takes 165 KB, and each request paid for compressing it.
/// <para>
/// The best Brotli quality costs seconds over the whole set, so a file is compressed only when it has no compressed copy
/// yet. A copy is this file's when it decompresses to it, which is read from the copy itself and never from a date or a
/// record beside it: a build once compressed the previous build's modules under the new names (#361), and a build stopped
/// halfway leaves a copy cut short.
/// </para>
/// </summary>
public static class CompressedRuntimeSet
{
    private static readonly (string Encoding, Func<Stream, Stream> Compress, Func<Stream, Stream> Decompress)[] Encodings =
    [
        ("br", body => new BrotliStream(body, CompressionLevel.SmallestSize, leaveOpen: true),
            body => new BrotliStream(body, CompressionMode.Decompress)),
        ("gzip", body => new GZipStream(body, CompressionLevel.SmallestSize, leaveOpen: true),
            body => new GZipStream(body, CompressionMode.Decompress)),
    ];

    /// <summary>
    /// Compresses the modules of the set in <paramref name="served"/> into <paramref name="compressed"/>, leaves a copy
    /// that is already a module's as it was, and removes what no module of the set has. Returns how many copies it wrote.
    /// </summary>
    public static int Write(string served, string compressed)
    {
        var modules = Directory.GetFiles(served, "*.js", SearchOption.AllDirectories);
        var copies = modules
            .SelectMany(module => Encodings.Select(encoding => (Module: module, Encoding: encoding,
                Copy: Path.Combine(compressed, encoding.Encoding, Path.GetRelativePath(served, module)))))
            .ToList();
        var written = 0;
        Parallel.ForEach(copies, copy =>
        {
            var bytes = File.ReadAllBytes(copy.Module);
            if (IsCopyOf(copy.Copy, bytes, copy.Encoding.Decompress)) return;
            using var body = new MemoryStream();
            using (var encoder = copy.Encoding.Compress(body)) encoder.Write(bytes);
            Directory.CreateDirectory(Path.GetDirectoryName(copy.Copy)!);
            File.WriteAllBytes(copy.Copy, body.ToArray());
            Interlocked.Increment(ref written);
        });

        var held = copies.Select(copy => copy.Copy).ToHashSet(StringComparer.Ordinal);
        if (Directory.Exists(compressed))
            foreach (var stale in Directory.GetFiles(compressed, "*", SearchOption.AllDirectories).Where(file => !held.Contains(file)))
                File.Delete(stale);
        return written;
    }

    /// <summary>Whether <paramref name="copy"/> is there and decompresses to <paramref name="bytes"/>, all of them and
    /// nothing more.</summary>
    private static bool IsCopyOf(string copy, byte[] bytes, Func<Stream, Stream> decompress)
    {
        if (!File.Exists(copy)) return false;
        try
        {
            using var reader = decompress(File.OpenRead(copy));
            using var decoded = new MemoryStream(bytes.Length);
            reader.CopyTo(decoded);
            return decoded.GetBuffer().AsSpan(0, (int)decoded.Length).SequenceEqual(bytes);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or IOException)
        {
            // Cut short, or no compressed file at all: it is written again.
            return false;
        }
    }
}
