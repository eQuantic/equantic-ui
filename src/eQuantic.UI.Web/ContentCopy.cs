using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Reflection;

namespace eQuantic.UI.Web;

/// <summary>
/// A copy of what a component loaded, as deep as its text (<see cref="ContentText"/>), so what one instance writes into its
/// list is not in the next one's: each has its own, made of the page's data. Asked only of a value that has a text, which
/// holds no service and not itself.
/// <para>
/// A collection nothing can change is copied for its items, which something may, and a query becomes the list of what it
/// answers, as the page carries it, where the member can hold one. A collection of a type of the app's own, which nothing
/// here knows how to make, is the same one in every copy, and so is what nothing writes into.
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

    private static readonly MethodInfo Answered = typeof(ContentCopy).GetMethod(nameof(AnswerOf), BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>A copy of <paramref name="value"/>, which a member of type <paramref name="member"/> holds, or the value
    /// itself where nothing can change it.</summary>
    public static object? Of(object? value, Type member)
    {
        if (value is null or string or Delegate) return value;
        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum) return value;
        if (value is Array array) return ArrayAgain(array);
        var shape = ContentShape.Of(type);
        if (shape.IsCollection) return CopierOf(type) is { } again ? again.Invoke(null, [value]) : value;
        if (shape.IsQuery) return Answered.MakeGenericMethod(ContentShape.ItemOf(type)!).Invoke(null, [value]) is var list && member.IsInstanceOfType(list) ? list : value;
        // A pair and a tuple hold what they are given, and .NET's other structs are what they say.
        if (shape.NeverChanges || shape.IsOpaque || (ContentShape.IsSystem(type) && !type.IsGenericType)) return value;

        var copy = Cloned.Invoke(value, null)!;
        foreach (var field in shape.Fields)
            if (!field.FieldType.IsPrimitive && field.FieldType != typeof(string)) field.SetValue(copy, Of(field.GetValue(value), field.FieldType));
        return copy;
    }

    private static MethodInfo? CopierOf(Type type)
    {
        for (var made = type; made is not null; made = made.BaseType)
        {
            // A frozen collection is of one of many types, each for its keys, over an abstract one that says what it is.
            if (!made.IsGenericType || (made != type && !made.IsAbstract)) continue;
            var definition = made.GetGenericTypeDefinition();
            // C# makes a list of its own for `IReadOnlyList<T> rows = [..]`, a type of the assembly it is written in.
            if (definition == typeof(ReadOnlyCollection<>) || made.Name.StartsWith("<>z__ReadOnly", StringComparison.Ordinal))
                definition = typeof(IReadOnlyList<>);
            if (Copies.GetValueOrDefault(definition) is { } again) return again.MakeGenericMethod(made.GetGenericArguments());
        }

        return null;
    }

    private static List<T> AnswerOf<T>(IEnumerable<T> query) => [.. query.Select(Item)];

    private static T Item<T>(T item) => (T)Of(item, typeof(T))!;

    private static Array ArrayAgain(Array array)
    {
        var copy = (Array)array.Clone();
        if (array.GetType() is { IsSZArray: true } type && type.GetElementType() is { IsPrimitive: false } element && element != typeof(string))
            for (var at = 0; at < copy.Length; at++) copy.SetValue(Of(array.GetValue(at), element), at);
        return copy;
    }

    private static List<T> Again<T>(List<T> items) => items.ConvertAll(Item);

    private static ObservableCollection<T> Again<T>(ObservableCollection<T> items) => [.. items.Select(Item)];

    private static ReadOnlyCollection<T> Again<T>(IReadOnlyList<T> items) => new([.. items.Select(Item)]);

    private static Collection<T> Again<T>(Collection<T> items) => [.. items.Select(Item)];

    private static ImmutableArray<T> Again<T>(ImmutableArray<T> items) => [.. items.Select(Item)];

    private static ImmutableList<T> Again<T>(ImmutableList<T> items) => [.. items.Select(Item)];

    private static LinkedList<T> Again<T>(LinkedList<T> items) => new(items.Select(Item));

    private static Queue<T> Again<T>(Queue<T> items) => new(items.Select(Item));

    /// <summary>A stack is read from its top, and made from its bottom.</summary>
    private static Stack<T> Again<T>(Stack<T> items) => new(Enumerable.Reverse(items).Select(Item));

    private static HashSet<T> Again<T>(HashSet<T> items) => new(items.Select(Item), items.Comparer);

    private static SortedSet<T> Again<T>(SortedSet<T> items) => new(items.Select(Item), items.Comparer);

    private static ImmutableHashSet<T> Again<T>(ImmutableHashSet<T> items) => items.Select(Item).ToImmutableHashSet(items.KeyComparer);

    private static ImmutableSortedSet<T> Again<T>(ImmutableSortedSet<T> items) => items.Select(Item).ToImmutableSortedSet(items.KeyComparer);

    private static ImmutableQueue<T> Again<T>(ImmutableQueue<T> items) => ImmutableQueue.CreateRange(items.Select(Item));

    /// <summary>As <see cref="Stack{T}"/>'s is.</summary>
    private static ImmutableStack<T> Again<T>(ImmutableStack<T> items) => ImmutableStack.CreateRange(Enumerable.Reverse(items).Select(Item));

    private static FrozenSet<T> Again<T>(FrozenSet<T> items) => items.Select(Item).ToFrozenSet(items.Comparer);

    private static Dictionary<TKey, TValue> Again<TKey, TValue>(Dictionary<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new Dictionary<TKey, TValue>(pairs.Comparer), pairs);

    private static OrderedDictionary<TKey, TValue> Again<TKey, TValue>(OrderedDictionary<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new OrderedDictionary<TKey, TValue>(pairs.Comparer), pairs);

    private static ConcurrentDictionary<TKey, TValue> Again<TKey, TValue>(ConcurrentDictionary<TKey, TValue> pairs) where TKey : notnull =>
        new(pairs.Select(pair => KeyValuePair.Create(pair.Key, Item(pair.Value))), pairs.Comparer);

    private static SortedDictionary<TKey, TValue> Again<TKey, TValue>(SortedDictionary<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new SortedDictionary<TKey, TValue>(pairs.Comparer), pairs);

    private static SortedList<TKey, TValue> Again<TKey, TValue>(SortedList<TKey, TValue> pairs) where TKey : notnull =>
        Filled(new SortedList<TKey, TValue>(pairs.Comparer), pairs);

    private static ReadOnlyDictionary<TKey, TValue> Again<TKey, TValue>(ReadOnlyDictionary<TKey, TValue> pairs) where TKey : notnull =>
        new((IDictionary<TKey, TValue>)Of(pairs.GetType().GetProperty("Dictionary", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(pairs),
            typeof(IDictionary<TKey, TValue>))!);

    private static ImmutableDictionary<TKey, TValue> Again<TKey, TValue>(ImmutableDictionary<TKey, TValue> pairs) where TKey : notnull =>
        pairs.ToImmutableDictionary(pair => pair.Key, pair => Item(pair.Value), pairs.KeyComparer, pairs.ValueComparer);

    private static ImmutableSortedDictionary<TKey, TValue> Again<TKey, TValue>(ImmutableSortedDictionary<TKey, TValue> pairs) where TKey : notnull =>
        pairs.ToImmutableSortedDictionary(pair => pair.Key, pair => Item(pair.Value), pairs.KeyComparer, pairs.ValueComparer);

    private static FrozenDictionary<TKey, TValue> Again<TKey, TValue>(FrozenDictionary<TKey, TValue> pairs) where TKey : notnull =>
        pairs.ToFrozenDictionary(pair => pair.Key, pair => Item(pair.Value), pairs.Comparer);

    private static TPairs Filled<TPairs, TKey, TValue>(TPairs copy, IEnumerable<KeyValuePair<TKey, TValue>> pairs)
        where TPairs : IDictionary<TKey, TValue>
    {
        foreach (var (key, value) in pairs) copy.Add(key, Item(value));
        return copy;
    }
}
