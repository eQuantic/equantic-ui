using System.Text.Json;

namespace eQuantic.UI.Server.Tests;

/// <summary>The list eqc writes beside the bundle of every twin it wrote and the members each derives
/// (<c>_equantic/derived-members.json</c>), written here into a web root for the types of this assembly.</summary>
internal static class DerivedMembersFile
{
    /// <summary>Writes the list into <paramref name="webRoot"/>, with a time of its own, so a server that read the last one
    /// sees a new file.</summary>
    public static void Write(string webRoot, IReadOnlyDictionary<Type, string[]> twins)
    {
        var path = Path.Combine(webRoot, "_equantic", "derived-members.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path).AddSeconds(2) : DateTime.UtcNow;
        File.WriteAllText(path, JsonSerializer.Serialize(twins
            .GroupBy(twin => twin.Key.Assembly.GetName().Name!)
            .ToDictionary(assembly => assembly.Key, assembly => assembly.ToDictionary(twin => twin.Key.FullName!, twin => twin.Value))));
        File.SetLastWriteTimeUtc(path, stamp);
    }
}
