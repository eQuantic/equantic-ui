using System.Text.Json;

namespace eQuantic.UI.Server.Tests;

/// <summary>The list eqc writes beside the bundle of the types each component builds where it holds a value as an <c>object</c>
/// (<c>_equantic/held-types.json</c>), written here into a web root for the types of this assembly.</summary>
internal static class HeldTypesFile
{
    public static void Write(string webRoot, IReadOnlyDictionary<Type, Type[]> components)
    {
        var path = Path.Combine(webRoot, "_equantic", "held-types.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(components
            .GroupBy(component => component.Key.Assembly.GetName().Name!)
            .ToDictionary(assembly => assembly.Key, assembly => assembly.ToDictionary(
                component => component.Key.ToString(), component => component.Value.Select(type => type.ToString())))));
    }
}
