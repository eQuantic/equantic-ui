using System.Collections.ObjectModel;
using System.Reflection;

namespace eQuantic.UI.Web;

/// <summary>
/// A copy of what a component loaded, as deep as its text (<see cref="ContentText"/>): the browser builds each instance's
/// from the page's data, so what one writes into its list is not in the next one's. Asked only of a value that has a text,
/// which holds no node, no service and not itself.
/// <para>
/// A collection that never changes, or one of a type .NET does not make from its items, is the same one in every copy.
/// </para>
/// </summary>
internal static class ContentCopy
{
    private static readonly MethodInfo Cloned = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>What makes a copy of each collection, by the type it is made of.</summary>
    private static readonly Dictionary<Type, MethodInfo> Copies = typeof(ContentCopy)
        .GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
        .Where(method => method.Name == nameof(Again))
        .ToDictionary(method => method.GetParameters()[0].ParameterType.GetGenericTypeDefinition());

    /// <summary>A copy of <paramref name="value"/>, or the value itself where nothing can change it.</summary>
    public static object? Of(object? value)
    {
        if (value is null or string or Delegate) return value;
        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum) return value;
        if (value is Array array) return ArrayAgain(array);
        var shape = ContentShape.Of(type);
        if (shape.IsCollection)
            return type.IsGenericType && Copies.TryGetValue(type.GetGenericTypeDefinition(), out var again)
                ? again.MakeGenericMethod(type.GetGenericArguments()).Invoke(null, [value])
                : value;
        if (shape.IsOpaque || ContentShape.IsSystem(type)) return value;

        var copy = Cloned.Invoke(value, null)!;
        foreach (var field in shape.Fields)
            if (!field.FieldType.IsPrimitive && field.FieldType != typeof(string)) field.SetValue(copy, Of(field.GetValue(value)));
        return copy;
    }

    private static T Item<T>(T item) => (T)Of(item)!;

    private static Array ArrayAgain(Array array)
    {
        var copy = (Array)array.Clone();
        if (array.GetType() is { IsSZArray: true } type && type.GetElementType() is { IsPrimitive: false } element && element != typeof(string))
            for (var at = 0; at < copy.Length; at++) copy.SetValue(Of(array.GetValue(at)), at);
        return copy;
    }

    private static List<T> Again<T>(List<T> items) => items.ConvertAll(Item);

    private static ObservableCollection<T> Again<T>(ObservableCollection<T> items) => [.. items.Select(Item)];

    private static LinkedList<T> Again<T>(LinkedList<T> items) => new(items.Select(Item));

    private static Queue<T> Again<T>(Queue<T> items) => new(items.Select(Item));

    /// <summary>A stack is read from its top, and made from its bottom.</summary>
    private static Stack<T> Again<T>(Stack<T> items) => new(Enumerable.Reverse(items).Select(Item));

    private static HashSet<T> Again<T>(HashSet<T> items) => new(items.Select(Item), items.Comparer);

    private static SortedSet<T> Again<T>(SortedSet<T> items) => new(items.Select(Item), items.Comparer);

    private static Dictionary<TKey, TValue> Again<TKey, TValue>(Dictionary<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new Dictionary<TKey, TValue>(pairs.Comparer), pairs);

    private static SortedDictionary<TKey, TValue> Again<TKey, TValue>(SortedDictionary<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new SortedDictionary<TKey, TValue>(pairs.Comparer), pairs);

    private static SortedList<TKey, TValue> Again<TKey, TValue>(SortedList<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new SortedList<TKey, TValue>(pairs.Comparer), pairs);

    private static TPairs Filled<TPairs, TKey, TValue>(TPairs copy, IEnumerable<KeyValuePair<TKey, TValue>> pairs)
        where TPairs : IDictionary<TKey, TValue>
    {
        foreach (var (key, value) in pairs) copy.Add(key, Item(value));
        return copy;
    }
}
