using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What a component was handed by its parent: its type, its key and its arguments, which say whose the server's data is
/// once a page changes (<see cref="LoadedData"/>). <see cref="ComponentFields"/> says which fields those are, and each is
/// told by what it holds (<see cref="ContentText"/>), or by itself where it never crosses, as the browser tells it
/// (<c>handedTo</c>, <c>shared/lowering/server-data.ts</c>).
/// </summary>
internal sealed class HandedValues
{
    private readonly Type _type;
    private readonly string? _key;
    private readonly Dictionary<FieldInfo, (object? Held, object? Told)> _values = [];
    /// <summary>What an argument the page's rounds changed in place holds since then.</summary>
    private readonly Dictionary<FieldInfo, object?> _settled = [];

    private HandedValues(UiComponent component)
    {
        _type = component.GetType();
        _key = component.Key;
        var fields = ComponentFields.Of(_type);
        foreach (var field in fields.Handed)
        {
            var held = field.GetValue(component);
            var told = fields.Crosses(field) ? ContentText.Of(held) : held;
            if (told is string || !fields.IsMadeInside(field, held)) _values.Add(field, (held, told));
        }
    }

    /// <summary>What <paramref name="component"/> was handed, read before it builds and before anything lands on it: a
    /// build may write into what it was handed.</summary>
    public static HandedValues Of(UiComponent component) => new(component);

    /// <summary>
    /// Reads the arguments again once the page has loaded. One the server's code changed in place, a list it filled or a
    /// service that counts its calls, is what the parent hands from now on, beside what it was: a parent that keeps it
    /// hands it changed, and one that makes it anew hands it as it was.
    /// </summary>
    public void Settle()
    {
        foreach (var (field, (held, told)) in _values)
            if (told is string && ContentText.Of(held) is var now && !AreSame(told, now))
                _settled[field] = now;
    }

    /// <summary>Whether <paramref name="other"/> is a component of the same type, handed the same key and the same
    /// arguments: each says the same, or is the very object, whatever the page and the component have done to it since.</summary>
    public bool IsSame(HandedValues other) =>
        _type == other._type && _key == other._key && _values.Keys.All(field => Says(other, field) || IsItself(other, field));

    /// <summary>How many objects <paramref name="other"/> was handed in place of the very ones here.</summary>
    public int OthersIn(HandedValues other) =>
        _values.Count(value => value.Value.Held is not (null or string or ValueType) && !IsItself(other, value.Key));

    /// <summary>Whether <paramref name="field"/> is no argument, or says what the one <paramref name="other"/> was handed says.</summary>
    public bool Says(HandedValues other, FieldInfo field) =>
        !_values.TryGetValue(field, out var here) || (other._values.TryGetValue(field, out var there)
            && (AreSame(here.Told, there.Told) || (_settled.TryGetValue(field, out var settled) && AreSame(settled, there.Told))));

    /// <summary>Whether <paramref name="told"/> (<see cref="ContentText"/>) is what <paramref name="field"/> was handed.</summary>
    public bool Holds(FieldInfo field, object? told) => _values.TryGetValue(field, out var here) && AreSame(here.Told, told);

    private bool IsItself(HandedValues other, FieldInfo field) =>
        _values[field].Held is { } held and not (string or ValueType)
        && other._values.TryGetValue(field, out var there) && ReferenceEquals(held, there.Held);

    /// <summary>Two texts, two values, or one instance.</summary>
    private static bool AreSame(object? one, object? other) =>
        one is string or ValueType ? Equals(one, other) : ReferenceEquals(one, other);
}
