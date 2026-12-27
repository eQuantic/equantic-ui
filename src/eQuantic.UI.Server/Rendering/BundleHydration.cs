using System.Collections.Concurrent;
using System.Text.Json;
using eQuantic.UI.Primitives;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server.Rendering;

/// <summary>
/// What eqc says components carry that no assembly does (<c>_equantic/hydration.json</c>, #2958): the members a base of
/// another project declares, which the source generator of the component's own project cannot see, and every component of a
/// project the generator never ran in. A component it read and found nothing in is listed with nothing, so one the file does
/// not list is one the build never read.
/// </summary>
internal sealed class BundleHydration
{
    /// <summary>The file's path in the web root, where eqc writes it beside the bundle.</summary>
    public const string Path = "_equantic/hydration.json";

    /// <summary>What an app with no such file has.</summary>
    public static readonly BundleHydration None = new();

    private static readonly BundleFile<BundleHydration> Written = new(Path, None, root => new BundleHydration(root));

    private readonly Dictionary<string, IReadOnlyList<HydratedMemberAttribute>> _components = new(StringComparer.Ordinal);

    private BundleHydration() { }

    private BundleHydration(JsonElement root)
    {
        foreach (var component in root.GetProperty("components").EnumerateObject())
            _components[component.Name] = component.Value.EnumerateObject()
                .SelectMany(type => type.Value.EnumerateObject().Select(member => new HydratedMemberAttribute(
                    component.Name, type.Name, member.Name,
                    Enum.Parse<HydratedMemberKind>(member.Value.GetProperty("kind").GetString()!))
                {
                    Projection = member.Value.TryGetProperty("projection", out var projection) ? projection.GetString() : null,
                }))
                .ToList();
    }

    /// <summary>The contracts resolved from this reading, which a later one starts over.</summary>
    public ConcurrentDictionary<Type, HydrationContract?> Contracts { get; } = new();

    /// <summary>What <paramref name="files"/> holds, or one that lists nothing. Read as a save writes it, it is what it was
    /// before the save.</summary>
    public static BundleHydration Of(IFileProvider? files)
    {
        var now = Written.In(files);
        return ReferenceEquals(now, None) ? Written.LastIn(files) : now;
    }

    /// <summary>The members it lists for <paramref name="component"/>, or null where it does not list it.</summary>
    public IReadOnlyList<HydratedMemberAttribute>? MembersOf(Type component) =>
        _components.GetValueOrDefault($"{component.Assembly.GetName().Name}:{component.FullName}");
}
