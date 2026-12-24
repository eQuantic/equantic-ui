using System.Collections;
using System.Globalization;
using System.Text;

namespace eQuantic.UI.Web;

/// <summary>
/// What tells one value from another by what it HOLDS, taken as text at the moment it is asked, so a list
/// filled in place afterwards is not the list it was: the browser asks the same of the text a value crosses
/// the wire in (<c>witnessOf</c>, <c>shared/lowering/server-data.ts</c>).
/// <para>
/// A value with no such text is told by itself, as it is there: a node, a controller or another object of the
/// SDK's that is no record, one of .NET's own that is no collection, an object that holds itself or holds others
/// deeper than a page's data can carry, one that cannot be read, and whatever holds one of them.
/// </para>
/// </summary>
internal static class ContentText
{
    /// <summary>How deep objects may hold one another: what System.Text.Json writes, which the server sends a page's data with.</summary>
    private const int MaxDepth = 64;

    /// <summary>The text of <paramref name="value"/>, or the value itself where nothing but the instance tells it.</summary>
    public static object? Of(object? value)
    {
        var text = new StringBuilder();
        try
        {
            return Write(value, text, new HashSet<object>(ReferenceEqualityComparer.Instance)) ? text.ToString() : value;
        }
        // Reading a collection runs its code, and one that was never filled in (an `ImmutableArray` no code set) throws.
        // The browser's text is taken the same way.
        catch (Exception)
        {
            return value;
        }
    }

    /// <summary>Writes what <paramref name="value"/> holds. <paramref name="open"/> is what it is inside of.</summary>
    private static bool Write(object? value, StringBuilder text, HashSet<object> open)
    {
        switch (value)
        {
            case null:
                text.Append("null,");
                return true;
            case string written:
                text.Append(written.Length).Append(':').Append(written).Append(',');
                return true;
            // A handler is made again by every build, and says nothing of whose the value is.
            case Delegate:
                return true;
            // Written whole: a time's own text leaves its kind and its last digits out.
            case DateTime time:
                text.Append(time.Ticks).Append((int)time.Kind).Append(',');
                return true;
            case DateTimeOffset time:
                text.Append(time.Ticks).Append('+').Append(time.Offset.Ticks).Append(',');
                return true;
            case DateOnly or TimeOnly:
                text.Append(((IFormattable)value).ToString("O", CultureInfo.InvariantCulture)).Append(',');
                return true;
            case bool or char or Uri or Version:
                text.Append(value).Append(',');
                return true;
            case IFormattable plain when value.GetType() is { IsValueType: true } type && (type.IsEnum || type.IsPrimitive || ContentShape.IsSystem(type)):
                text.Append(type.IsEnum ? plain.ToString("D", null) : plain.ToString(null, CultureInfo.InvariantCulture)).Append(',');
                return true;
        }

        var holder = value.GetType();
        var shape = ContentShape.Of(holder);
        if (shape.IsOpaque || (!holder.IsValueType && (open.Count >= MaxDepth || !open.Add(value)))) return false;
        try
        {
            return shape.IsCollection ? WriteItems((IEnumerable)value, text, open) : WriteFields(value, holder, shape, text, open);
        }
        finally
        {
            if (!holder.IsValueType) open.Remove(value);
        }
    }

    private static bool WriteItems(IEnumerable items, StringBuilder text, HashSet<object> open)
    {
        text.Append('[');
        foreach (var item in items)
            if (!Write(item, text, open)) return false;
        text.Append(']');
        return true;
    }

    private static bool WriteFields(object value, Type holder, ContentShape shape, StringBuilder text, HashSet<object> open)
    {
        // Two types with the same fields hold two different things.
        text.Append(holder.FullName).Append('{');
        foreach (var field in shape.Fields)
            if (!Write(field.GetValue(value), text, open)) return false;
        text.Append('}');
        return true;
    }
}
