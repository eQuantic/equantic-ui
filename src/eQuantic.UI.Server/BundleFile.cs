using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server;

/// <summary>
/// A JSON file eqc writes beside the app's bundle for the server to read, parsed once for each web root and again when the
/// file changes: a save under hot reload writes it.
/// </summary>
/// <param name="path">The file's path in the web root.</param>
/// <param name="parse">What its root says.</param>
internal sealed class BundleFile<T>(string path, Func<JsonElement, T> parse) where T : class
{
    private readonly ConditionalWeakTable<IFileProvider, Kept> _read = new();

    /// <summary>What the file in <paramref name="files"/> says now, or null where there is none, or where eqc is writing it
    /// as a save lands and it reads halfway.</summary>
    public T? In(IFileProvider? files)
    {
        if (files is null) return null;
        var file = files.GetFileInfo(path);
        if (!file.Exists || file.IsDirectory) return null;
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
            return null;
        }
    }

    /// <summary>What it said the last time it was read whole, or null where it never was.</summary>
    public T? LastIn(IFileProvider? files) => files is not null && _read.TryGetValue(files, out var kept) ? kept.Current?.Said : null;

    /// <summary>The last reading of one web root's file.</summary>
    private sealed class Kept
    {
        public volatile Snapshot? Current;
    }

    /// <summary>What the file said, with its time and its length then.</summary>
    private sealed record Snapshot(DateTimeOffset Modified, long Length, T Said);
}
