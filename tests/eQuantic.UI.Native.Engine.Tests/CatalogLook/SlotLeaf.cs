using System.Reflection;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE LEAF MEMBER of a slot record (#2567): a number, a colour, a flag, an enum, some insets or a list of colours,
/// reached through the records and ladders above it. It says the values it could be moved to: each differs from the
/// value the probe theme states, so a slot that IS read cannot look unread because a component's fallback is the SDK's
/// own number. A member whose type has no second value fails here naming the record, the member and the type, which is
/// the question to answer when a slot gains a kind of member.
/// </summary>
internal sealed class SlotLeaf(ThemeSlot slot, string path, IReadOnlyList<PropertyInfo> chain)
{
    /// <summary>The slot the leaf belongs to.</summary>
    public ThemeSlot Slot => slot;

    /// <summary>The record's name, then each member that reaches the leaf, dotted: <c>ButtonTheme.OutlineWidth</c>.</summary>
    public string Path => path;

    /// <summary>The members that reach the leaf, the last being the leaf itself.</summary>
    public IReadOnlyList<PropertyInfo> Chain => chain;

    /// <summary>The leaf's declared type, nullability taken off.</summary>
    public Type Type => Nullable.GetUnderlyingType(chain[^1].PropertyType) ?? chain[^1].PropertyType;

    /// <summary>The values the leaf could be moved to, each different from <paramref name="stated"/>, in the order they are tried.</summary>
    public IReadOnlyList<object> Candidates(object? stated)
    {
        var type = Type;
        List<object> found;
        if (type == typeof(bool)) found = stated is bool flag ? [!flag] : [true, false];
        else if (type.IsEnum) found = Others(type, stated);
        else if (type == typeof(EdgeInsets)) found = Insets(stated is EdgeInsets insets ? insets : default);
        // The values of a part look (#2568): a colour of the look is a role, a token or none, and moves to a literal of its own,
        // which the census names as the colour it is; a corner, a transition and a type move to others the realizers draw.
        else if (type == typeof(ThemeColor)) found = [.. StyleSample.Tokens.Select(token => (object)(ThemeColor)token)];
        else if (type == typeof(ThemeBrush)) found = [.. StyleSample.Tokens.Select(token => (object)(ThemeBrush)token)];
        else if (type == typeof(ThemeBorder)) found = [.. StyleSample.Tokens.Select(token => (object)new ThemeBorder(2.5f, token))];
        else if (type == typeof(CornerRadii)) found = [new CornerRadii(7), new CornerRadii(3, 5, 7, 9)];
        else if (type == typeof(TransitionSpec)) found = [TransitionSpec.Colors(123), TransitionSpec.All(321)];
        else if (type == typeof(MotionSpec)) found = [new MotionSpec(123, Curve.Decelerate), new MotionSpec(321, Curve.Accelerate)];
        else if (type == typeof(TypeStyle)) found = [TypeStyle.OfSize(19, FontWeight.Bold, 0.5f, TypeScaling.Linear(1, 1.1f)), TypeStyle.OfSize(23, FontWeight.Light, 0.25f, TypeScaling.Linear(1, 1.2f))];
        else if (StyleSample.IsWhole(type) || StyleSurface.ElementOf(type) is not null)
        {
            var step = new StyleStep(chain[^1].Name, chain[^1].DeclaringType!, chain[^1].PropertyType);
            found = [.. StyleSample.For(new StylePath(path, slot.Record, [step], null), stated).Select(value => value!)];
        }
        else throw new InvalidOperationException(
            $"{path}: a slot member of type {type.Name} has no second value in the census. Add one to SlotLeaf, or make the type a record of the slot.");
        found = [.. found.Where(value => !SameValue(value, stated))];
        if (found.Count == 0)
            throw new InvalidOperationException($"{path}: a slot member of type {type.Name} has no value that differs from the theme's ({stated ?? "null"}).");
        return found;
    }

    /// <summary>Whether two values of a leaf are the same value: a list of colours is the same when its elements are, where
    /// <see cref="object.Equals(object?)"/> compares two lists by reference.</summary>
    public static bool SameValue(object? first, object? second)
    {
        if (first is System.Collections.IEnumerable and not string && second is System.Collections.IEnumerable and not string)
            return ((System.Collections.IEnumerable)first).Cast<object?>().SequenceEqual(((System.Collections.IEnumerable)second).Cast<object?>());
        return Equals(first, second);
    }

    /// <summary>The leaf's value on <paramref name="record"/>, or null when the record or the member is.</summary>
    public object? Read(object? record)
    {
        foreach (var member in chain)
        {
            if (record is null) return null;
            record = member.GetValue(record);
        }
        return record;
    }

    private static List<object> Others(Type type, object? stated)
    {
        var values = Enum.GetValues(type).Cast<object>().ToList();
        var at = stated is null ? -1 : values.IndexOf(stated);
        return [.. Enumerable.Range(1, values.Count).Select(step => values[(at + step) % values.Count]).Where(value => !Equals(value, stated))];
    }

    private static List<object> Insets(EdgeInsets stated) =>
    [
        new EdgeInsets(stated.Start + 3, stated.Top + 5, stated.End + 7, stated.Bottom + 9),
        new EdgeInsets(2, 4, 6, 8),
        new EdgeInsets(0, 0, 0, 0),
    ];
}
