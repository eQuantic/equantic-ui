using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// How a type holds data (<see cref="ContentText"/>, <see cref="ContentCopy"/>): as items, as fields, or not at all, since
/// what an object of it is was never only what it holds.
/// </summary>
internal sealed class ContentShape
{
    private static readonly ConcurrentDictionary<Type, ContentShape> Known = new();

    private ContentShape(Type type)
    {
        IsNode = typeof(VisualNode).IsAssignableFrom(type);
        IsCollection = !IsNode && IsMadeOfItems(type);
        // One of .NET's own classes that is no collection, or a class of the SDK's that is no record.
        IsOpaque = !IsNode && !IsCollection && !type.IsValueType && (IsSystem(type) || IsMadeByTheSdk(type));
        Fields = IsCollection || IsOpaque ? [] : [.. FieldsOf(type)];
    }

    /// <summary>Whether it is content: a node of the vocabulary, or a component.</summary>
    public bool IsNode { get; }

    /// <summary>Whether its items are what it holds. A query is no collection: walking it would run it.</summary>
    public bool IsCollection { get; }

    /// <summary>Whether nothing but its instance tells an object of it.</summary>
    public bool IsOpaque { get; }

    /// <summary>The fields that hold its data, its own and its bases'.</summary>
    public IReadOnlyList<FieldInfo> Fields { get; }

    /// <summary>The shape of <paramref name="type"/>, read once.</summary>
    public static ContentShape Of(Type type) => Known.GetOrAdd(type, static read => new(read));

    /// <summary>Whether <paramref name="type"/> is one of .NET's own.</summary>
    public static bool IsSystem(Type type) =>
        type.Namespace is { } space && (space == "System" || space.StartsWith("System.", StringComparison.Ordinal));

    private static IEnumerable<FieldInfo> FieldsOf(Type holder)
    {
        for (var type = holder; type is not null && type != typeof(object) && type != typeof(ValueType); type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                yield return field;
    }

    private static bool IsMadeOfItems(Type type) => type.IsArray || typeof(ICollection).IsAssignableFrom(type)
        || type.GetInterfaces().Any(face => face.IsGenericType
            && (face.GetGenericTypeDefinition() == typeof(ICollection<>) || face.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>)));

    private static bool IsMadeByTheSdk(Type type) => type.GetMethod("<Clone>$") is null
        && type.Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(entry => entry.Key == "eQuantic.Surface");
}
