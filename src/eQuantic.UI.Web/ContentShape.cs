using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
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
        IsQuery = !IsNode && !IsCollection && IsRunToBeRead(type);
        NeverChanges = IsNode || type.IsDefined(typeof(ToldByWhatItHoldsAttribute));
        // One of .NET's own classes that is no collection, or a class of the SDK's that is no record.
        IsOpaque = !IsCollection && !IsQuery && !NeverChanges && !type.IsValueType && (IsSystem(type) || IsMadeByTheSdk(type));
        // What an object that never changes keeps to itself once made, a list's offsets say, is no part of what it holds.
        Fields = IsCollection || IsQuery || IsOpaque ? [] : [.. FieldsOf(type).Where(field => IsNode || !NeverChanges || field.IsInitOnly)];
    }

    /// <summary>Whether it is content: a node of the vocabulary, or a component.</summary>
    public bool IsNode { get; }

    /// <summary>Whether its items are what it holds.</summary>
    public bool IsCollection { get; }

    /// <summary>Whether it is a sequence whose items are there once it is run: a LINQ query, or what a method with a
    /// <c>yield</c> answers. The browser has the items, which eqc's code writes at once, so they tell it here too.</summary>
    public bool IsQuery { get; }

    /// <summary>Whether nothing writes into an object of it once it is made: a node, and what the SDK marks as told by what
    /// it holds (<see cref="ToldByWhatItHoldsAttribute"/>).</summary>
    public bool NeverChanges { get; }

    /// <summary>Whether nothing but its instance tells an object of it.</summary>
    public bool IsOpaque { get; }

    /// <summary>The fields that hold its data, its own and its bases'.</summary>
    public IReadOnlyList<FieldInfo> Fields { get; }

    /// <summary>The shape of <paramref name="type"/>, read once.</summary>
    public static ContentShape Of(Type type) => Known.GetOrAdd(type, static read => new(read));

    /// <summary>What the items of <paramref name="sequence"/> are, or null for a type that answers none.</summary>
    public static Type? ItemOf(Type sequence) => sequence.GetInterfaces()
        .FirstOrDefault(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];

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
        // An immutable queue or stack counts no items, and is a collection all the same.
        || (type.Namespace is { } space && space.StartsWith("System.Collections", StringComparison.Ordinal) && ItemOf(type) is not null)
        || type.GetInterfaces().Any(face => face.IsGenericType
            && (face.GetGenericTypeDefinition() == typeof(ICollection<>) || face.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>)));

    private static bool IsRunToBeRead(Type type) => ItemOf(type) is not null
        && (type.Namespace == "System.Linq" || type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false));

    private static bool IsMadeByTheSdk(Type type) => type.GetMethod("<Clone>$") is null
        && type.Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(entry => entry.Key == "eQuantic.Surface");
}
