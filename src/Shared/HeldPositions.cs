using System;
using System.Collections.Generic;

namespace eQuantic.UI;

/// <summary>
/// The types of .NET's that a value is held as without saying what it is: <c>object</c>, <c>ValueType</c>, <c>Enum</c>, and the
/// interfaces a number, a text, a date and an enum answer to. JSON has no place for the type of what such a member holds, so the
/// server writes it beside the value there, and the browser reads it there and nowhere else (#3165).
/// <para>
/// ONE list, which the server's writer and eqc's description of a value both read: a position one side marked and the other did
/// not would show the mark itself. An interface or an abstract class of the app's own is described by its members, and a collection
/// by what it holds.
/// </para>
/// </summary>
internal static class HeldPositions
{
    /// <summary>The member that names what a held value is, beside <see cref="Value"/>. No C# member is called so, and what a visitor
    /// typed is always inside the value, never where this is read.</summary>
    internal const string Type = "$held";

    /// <summary>The member that holds the value itself.</summary>
    internal const string Value = "value";

    /// <summary>The member that says the text .NET writes for the value, where neither the browser's own copy nor its name does: a list's
    /// the text itself, the name of its class, and an anonymous object's the names of its members.</summary>
    internal const string Text = "text";

    /// <summary>What stands in the name's place for a list or an array: its elements are held values, each of which says what it is.</summary>
    internal const string Items = "[]";

    /// <summary>The same of a value tuple.</summary>
    internal const string Tuple = "()";

    /// <summary>The same of a <c>KeyValuePair</c>.</summary>
    internal const string Pair = "(,)";

    /// <summary>The same of an object read by its members' names alone, an anonymous one: each member is a held value.</summary>
    internal const string Members = "{}";

    /// <summary>What stands there for data that is JSON already, which is read as it is, whatever its own members are called.</summary>
    internal const string Json = "";

    /// <summary>The same of a <c>JsonNode</c>, which writes its JSON where it is asked for its text.</summary>
    internal const string Node = "{:}";

    /// <summary>Whether a type of this full name, a generic one's definition, says nothing of what it holds.</summary>
    internal static bool Holds(string? fullName) => fullName is not null && Names.Contains(fullName);

    private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "System.Object", "System.ValueType", "System.Enum",
        "System.IComparable", "System.IComparable`1", "System.IEquatable`1", "System.IConvertible", "System.ICloneable",
        "System.IFormattable", "System.ISpanFormattable", "System.IUtf8SpanFormattable",
    };
}
