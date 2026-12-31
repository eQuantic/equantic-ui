using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// The types a component's code says how to build where it holds a value as an <c>object</c> (#3165), as eqc wrote them beside the
/// bundle: <c>_equantic/held-types.json</c>, by the component's assembly and its type's metadata name, each type by .NET's name of it
/// (<c>Type.ToString()</c>). They are the types the modules the component loads name themselves, in a cast, a type test or a value they
/// put there, so a name on the list is one the browser has already, and no other is ever sent.
/// </summary>
internal sealed class HeldTypes
{
    /// <summary>The file's path in the web root.</summary>
    public const string Path = "_equantic/held-types.json";

    private static readonly HeldTypes None = new([]);

    private static readonly BundleFile<HeldTypes> Written = new(Path, None, Parse);

    private readonly Dictionary<(string Assembly, string Component), HeldNames> _components;
    private readonly ConcurrentDictionary<Type, HeldNames> _closed = new();

    private HeldTypes(Dictionary<(string, string), HeldNames> components) => _components = components;

    /// <summary>What <paramref name="files"/> holds, or one that lists nothing. Read as a save writes it, it is what it was before the
    /// save.</summary>
    public static HeldTypes Of(IFileProvider? files)
    {
        var now = Written.In(files);
        return ReferenceEquals(now, None) ? Written.LastIn(files) : now;
    }

    /// <summary>The names <paramref name="component"/>'s code can build, none where it is no component or holds nothing so. A generic one
    /// cannot name what a closing of it holds, so the code that closes it does, and is listed by the closed type's name. The answer is one
    /// object for one component, which what is written by it is kept with.</summary>
    public HeldNames In(Type? component) => component is null ? HeldNames.None
        : component is { IsGenericType: true, IsGenericTypeDefinition: false } ? _closed.GetOrAdd(component, closed => Listed(closed.GetGenericTypeDefinition(), closed.GetGenericTypeDefinition().FullName)
            .And(Listed(closed, closed.ToString())))
        : Listed(component, component.FullName);

    private HeldNames Listed(Type component, string? name) =>
        _components.GetValueOrDefault((component.Assembly.GetName().Name ?? "", name ?? ""), HeldNames.None);

    private static HeldTypes Parse(JsonElement root)
    {
        var components = new Dictionary<(string, string), HeldNames>();
        foreach (var assembly in root.EnumerateObject())
            foreach (var component in assembly.Value.EnumerateObject())
                components[(assembly.Name, component.Name)] = new HeldNames(component.Value.EnumerateArray().Select(name => name.GetString()!));
        return new HeldTypes(components);
    }
}
