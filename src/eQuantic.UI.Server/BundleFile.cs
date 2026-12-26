using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server;

/// <summary>
/// A JSON file eqc writes beside the app's bundle for the server to read, as the web root holds it: read once, and again
/// when the file changes, which a save under hot reload does.
/// </summary>
/// <typeparam name="T">What the file says, as the server asks it.</typeparam>
/// <param name="path">The file's path in the web root.</param>
/// <param name="none">What a server answers with where there is no file: a build before the one that writes it, a server with
/// no web root.</param>
/// <param name="parse">Reads the file's root. It throws on a file of another shape, which is then read as none.</param>
internal sealed class BundleFile<T>(string path, T none, Func<JsonElement, T> parse) where T : class
{
    private readonly ConditionalWeakTable<IFileProvider, Kept> _read = new();

    /// <summary>What <paramref name="files"/> holds at the path, or none.</summary>
    public T In(IFileProvider? files)
    {
        if (files is null) return none;
        var file = files.GetFileInfo(path);
        if (!file.Exists || file.IsDirectory) return none;
        var kept = _read.GetValue(files, _ => new Kept());
        if (kept.Current is { } current && current.Modified == file.LastModified && current.Length == file.Length) return current.Said;
        try
        {
            using var stream = file.CreateReadStream();
            using var document = JsonDocument.Parse(stream);
            var said = parse(document.RootElement);
            kept.Current = new Snapshot(file.LastModified, file.Length, said);
            return said;
        }
        catch (Exception ex) when (ex is JsonException or IOException or KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            // A file eqc is writing as a save lands, read halfway: this request does without it, and the next reads it whole.
            return none;
        }
    }

    /// <summary>What it held the last time it was read whole, or none where it never was: for a reader to whom a file read
    /// halfway would say something else than what it said a moment ago.</summary>
    public T LastIn(IFileProvider? files) => files is not null && _read.TryGetValue(files, out var kept) ? kept.Current?.Said ?? none : none;

    /// <summary>The last reading of one web root.</summary>
    private sealed class Kept
    {
        public volatile Snapshot? Current;
    }

    /// <summary>What a file said, with the time and the length it was read at.</summary>
    private sealed record Snapshot(DateTimeOffset Modified, long Length, T Said);
}
