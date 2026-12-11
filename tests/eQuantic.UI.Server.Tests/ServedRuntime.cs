using System.Reflection;
using System.Text.Json;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The runtime's set as the Server this suite runs against embeds and serves it (#2196): its folder, its files and its
/// manifest, so a case names a file of the set and asks what its closure reaches without spelling a hash.
/// </summary>
internal sealed class ServedRuntime
{
    private static readonly Assembly Server = typeof(UIExtensions).Assembly;

    /// <summary>The set's hash, which names the folder.</summary>
    public string Hash => ServedRuntimeSet.Current.Hash;

    /// <summary>The folder the set is served from.</summary>
    public string Folder => ServedRuntimeSet.Current.Folder;

    /// <summary>The URL of a file of the set, the core's own by default.</summary>
    public string Url(string file = "runtime.js") => Folder + file;

    /// <summary>The embedded manifest.</summary>
    public JsonDocument Manifest()
    {
        using var stream = Server.GetManifestResourceStream("eQuantic.UI.Server.runtime/runtime.modules.json")
            ?? throw new InvalidOperationException("the Server embeds the set's manifest");
        return JsonDocument.Parse(stream);
    }

    /// <summary>The files of the core's closure, or of the dev runtime's.</summary>
    public IReadOnlyList<string> Closure(bool dev)
    {
        using var manifest = Manifest();
        return manifest.RootElement.GetProperty(dev ? "devClosure" : "closure").EnumerateArray().Select(file => file.GetString()!).ToList();
    }

    /// <summary>Every module of the set the Server embeds: the core's closure, the entries and the chunks they share.</summary>
    public IReadOnlyList<string> Modules()
    {
        const string prefix = "eQuantic.UI.Server.runtime/";
        return Server.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".js", StringComparison.Ordinal))
            .Select(name => name[prefix.Length..]).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>The bytes of an embedded file of the set.</summary>
    public byte[] Bytes(string file)
    {
        using var stream = Server.GetManifestResourceStream("eQuantic.UI.Server.runtime/" + file)
            ?? throw new InvalidOperationException($"the Server embeds {file}");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>The sources the maps of <paramref name="files"/> name.</summary>
    public List<string> SourcesOf(IEnumerable<string> files) =>
        files.SelectMany(file =>
        {
            using var map = JsonDocument.Parse(Bytes(file + ".map"));
            return map.RootElement.GetProperty("sources").EnumerateArray().Select(source => source.GetString()!).ToList();
        }).ToList();
}
