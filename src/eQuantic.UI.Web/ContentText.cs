using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What tells one value from another by what it HOLDS, taken as text at the moment it is asked, so a list
/// filled in place afterwards is not the list it was: the browser asks the same of the text a value crosses
/// the wire in (<c>witnessOf</c>, <c>shared/lowering/server-data.ts</c>).
/// <para>
/// A node is told by its text too, since a page makes its content anew on every build: a component in it by what its
/// parent handed it, and a controller or a key in it by its instance, which is what the page keeps.
/// </para>
/// <para>
/// A value with no such text is told by itself, as it is there: a controller or another object of the
/// SDK's that does not say it is what it holds, one of .NET's own that is no collection and no query, an object that
/// holds itself or holds others deeper than a page's data can carry, one that cannot be read, and whatever but a node
/// holds one of them.
/// </para>
/// </summary>
internal sealed class ContentText
{
    /// <summary>How deep objects may hold one another: what System.Text.Json writes, which the server sends a page's data with.</summary>
    public const int MaxDepth = 64;

    /// <summary>The number of each object a node's text named by its instance.</summary>
    private static readonly ConditionalWeakTable<object, object> Numbers = [];
    private static long _numbered;

    private readonly StringBuilder _text = new();
    /// <summary>What the value being written is inside of.</summary>
    private readonly HashSet<object> _open = new(ReferenceEqualityComparer.Instance);
    /// <summary>How many nodes the value being written is inside of.</summary>
    private int _nodes;

    private ContentText() { }

    /// <summary>The text of <paramref name="value"/>, or the value itself where nothing but the instance tells it.</summary>
    public static object? Of(object? value)
    {
        var written = new ContentText();
        try
        {
            return written.Write(value) ? written._text.ToString() : value;
        }
        // Reading a collection runs its code, and one that was never filled in (an `ImmutableArray` no code set) throws.
        // The browser's text is taken the same way.
        catch (Exception)
        {
            return value;
        }
    }

    /// <summary>Writes what <paramref name="value"/> holds, or answers that it has no text.</summary>
    private bool Write(object? value)
    {
        switch (value)
        {
            case null:
                _text.Append("null,");
                return true;
            case string written:
                _text.Append(written.Length).Append(':').Append(written).Append(',');
                return true;
            // A handler is made again by every build, and says nothing of whose the value is.
            case Delegate:
                return true;
            // Written whole: a time's own text leaves its kind and its last digits out.
            case DateTime time:
                _text.Append(time.Ticks).Append((int)time.Kind).Append(',');
                return true;
            case DateTimeOffset time:
                _text.Append(time.Ticks).Append('+').Append(time.Offset.Ticks).Append(',');
                return true;
            case DateOnly or TimeOnly:
                _text.Append(((IFormattable)value).ToString("O", CultureInfo.InvariantCulture)).Append(',');
                return true;
            case bool or char or Uri or Version:
                _text.Append(value).Append(',');
                return true;
            case IFormattable plain when value.GetType() is { IsValueType: true } type && (type.IsEnum || type.IsPrimitive || ContentShape.IsSystem(type)):
                _text.Append(type.IsEnum ? plain.ToString("D", null) : plain.ToString(null, CultureInfo.InvariantCulture)).Append(',');
                return true;
        }

        var holder = value.GetType();
        var shape = ContentShape.Of(holder);
        if (shape.IsOpaque) return _nodes > 0 && WriteInstance(value);
        if (!holder.IsValueType && (_open.Count >= MaxDepth || !_open.Add(value))) return false;
        if (shape.IsNode) _nodes++;
        try
        {
            return shape.IsCollection || shape.IsQuery ? WriteItems((IEnumerable)value)
                : value is UiComponent component ? WriteComponent(component)
                : WriteFields(value, shape.Fields);
        }
        finally
        {
            if (shape.IsNode) _nodes--;
            if (!holder.IsValueType) _open.Remove(value);
        }
    }

    private bool WriteItems(IEnumerable items)
    {
        _text.Append('[');
        foreach (var item in items)
            if (!Write(item)) return false;
        _text.Append(']');
        return true;
    }

    private bool WriteFields(object value, IEnumerable<FieldInfo> fields)
    {
        // Two types with the same fields hold two different things.
        _text.Append(value.GetType().FullName).Append('{');
        foreach (var field in fields)
            if (!Write(field.GetValue(value))) return false;
        _text.Append('}');
        return true;
    }

    /// <summary>What a component in the content was handed, after what every node holds (its key, its place).</summary>
    private bool WriteComponent(UiComponent component)
    {
        var fields = ComponentFields.Of(component.GetType());
        if (!WriteFields(component, ContentShape.Of(typeof(VisualNode)).Fields)) return false;
        foreach (var field in fields.Handed)
        {
            var held = field.GetValue(component);
            if (!(fields.IsMadeInside(field, held) ? WriteOwn(held) : Write(held))) return false;
        }

        return true;
    }

    /// <summary>Writes what a component may have made for itself, and nothing where only its instance tells it: another
    /// one is there in the next instance.</summary>
    private bool WriteOwn(object? held)
    {
        var (nodes, length) = (_nodes, _text.Length);
        _nodes = 0;
        if (!Write(held)) _text.Length = length;
        _nodes = nodes;
        return true;
    }

    private bool WriteInstance(object value)
    {
        _text.Append('#').Append(Numbers.GetValue(value, static _ => Interlocked.Increment(ref _numbered))).Append(',');
        return true;
    }
}
