using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What a page's data cannot carry to the browser: a handler, a node, and whatever holds one where the server would write
/// it. Each side makes its own from what it was handed. A button a component keeps in a field runs the handler of the
/// component that made it, so on another instance a tap would answer for the first one.
/// <para>
/// The server writes a page's data with System.Text.Json: a collection's items, and an object's public members. One it
/// cannot write is left out of the page, so what makes its writer give up counts here too: an object that holds itself,
/// one deeper than <see cref="ContentText.MaxDepth"/>, and a member that throws. A handler an object keeps to itself is
/// not written, and stops nothing.
/// </para>
/// </summary>
internal static class Uncarried
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Members = new();

    /// <summary>Whether the page's data leaves <paramref name="value"/> out.</summary>
    public static bool Is(object? value)
    {
        try
        {
            return Is(value, new HashSet<object>(ReferenceEqualityComparer.Instance));
        }
        // A member of the app's own that throws throws at the server's writer too.
        catch (Exception)
        {
            return true;
        }
    }

    private static bool Is(object? value, HashSet<object> open)
    {
        if (value is Delegate or VisualNode) return true;
        if (value is null or string) return false;
        var type = value.GetType();
        var shape = ContentShape.Of(type);
        var items = shape.IsCollection || shape.IsQuery ? ((IEnumerable)value).Cast<object?>() : value is ITuple tuple ? ItemsOf(tuple) : null;
        // Of .NET's other types a pair alone holds the app's.
        if (items is null && (shape.IsOpaque || (ContentShape.IsSystem(type) && !IsPair(type)))) return false;
        if (open.Count >= ContentText.MaxDepth || !open.Add(value)) return true;
        var isLeftOut = (items ?? MembersOf(type).Select(member => member.GetValue(value))).Any(held => Is(held, open));
        open.Remove(value);
        return isLeftOut;
    }

    private static bool IsPair(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>);

    private static IEnumerable<object?> ItemsOf(ITuple tuple) => Enumerable.Range(0, tuple.Length).Select(at => tuple[at]);

    private static PropertyInfo[] MembersOf(Type type) => Members.GetOrAdd(type, static read =>
    [
        .. read.IsPrimitive || read.IsEnum || read.IsDefined(typeof(JsonConverterAttribute)) ? [] : read.GetProperties()
            .Where(member => member.GetMethod is { IsPublic: true } && member.GetIndexParameters().Length == 0
                && !member.IsDefined(typeof(JsonConverterAttribute))
                && member.GetCustomAttribute<JsonIgnoreAttribute>() is not { Condition: JsonIgnoreCondition.Always }),
    ]);
}
