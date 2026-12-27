using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// A value tuple and a <see cref="KeyValuePair{TKey, TValue}"/>, which the browser holds as an array: a tuple as its items,
/// a pair as its key and its value (#3110). System.Text.Json writes neither: a tuple's items are fields, which it leaves
/// out, so one arrived as <c>{}</c>, and a pair arrived as an object no read of one answers. A name a tuple gives an item
/// is the compiler's alone, so the array says all there is to say.
/// </summary>
public static partial class EqJson
{
    /// <summary>
    /// What <paramref name="type"/> holds at each place, where it crosses as an array of its items: a value tuple's, the
    /// ones past the seventh that .NET keeps in a tuple of their own included, or a pair's key and value. Null for every
    /// other type.
    /// </summary>
    internal static IReadOnlyList<(string Name, Type Type)>? Positions(Type type)
    {
        if (!type.IsGenericType) return null;
        var arguments = type.GetGenericArguments();
        if (type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            return [(nameof(KeyValuePair<int, int>.Key), arguments[0]), (nameof(KeyValuePair<int, int>.Value), arguments[1])];
        return ItemTypes(type)?.Select((item, at) => ($"Item{at + 1}", item)).ToArray();
    }

    /// <summary>The values <paramref name="value"/> holds at those places, in their order.</summary>
    internal static IReadOnlyList<object?> PlacedIn(object value)
    {
        if (value is ITuple tuple) return Enumerable.Range(0, tuple.Length).Select(at => tuple[at]).ToArray();
        var type = value.GetType();
        return [.. Positions(type)!.Select(place => type.GetProperty(place.Name)!.GetValue(value))];
    }

    private static bool IsAValueTuple(Type type) =>
        type is { IsValueType: true, IsGenericType: true } && typeof(ITuple).IsAssignableFrom(type) && type.Assembly == typeof(ValueTuple).Assembly;

    private static IReadOnlyList<Type>? ItemTypes(Type type)
    {
        if (!IsAValueTuple(type)) return null;
        var arguments = type.GetGenericArguments();
        if (arguments.Length < Rest) return arguments;
        return ItemTypes(arguments[^1]) is { } rest ? [.. arguments[..^1], .. rest] : null;
    }

    /// <summary>How many type arguments a tuple with a tuple of its own behind it has: seven items and the rest.</summary>
    private const int Rest = 8;

    private sealed class PositionalConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => Positions(typeToConvert) is not null;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(typeof(PositionalConverter<>).MakeGenericType(typeToConvert))!;
    }

    private sealed class PositionalConverter<TValue> : JsonConverter<TValue>
        where TValue : struct
    {
        private static readonly IReadOnlyList<(string Name, Type Type)> Places = Positions(typeof(TValue))!;

        public override void Write(Utf8JsonWriter writer, TValue value, JsonSerializerOptions options)
        {
            var items = PlacedIn(value);
            writer.WriteStartArray();
            for (var at = 0; at < items.Count; at++) JsonSerializer.Serialize(writer, items[at], Places[at].Type, options);
            writer.WriteEndArray();
        }

        public override TValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartArray) throw NotItsItems();
            var items = new object?[Places.Count];
            for (var at = 0; at < items.Length; at++)
            {
                if (!reader.Read() || reader.TokenType == JsonTokenType.EndArray) throw NotItsItems();
                items[at] = JsonSerializer.Deserialize(ref reader, Places[at].Type, options);
            }
            if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray) throw NotItsItems();
            return (TValue)Build(typeof(TValue), items);
        }

        /// <summary>The value those items make: the ones past the seventh go into the tuple behind it, as C# writes one.</summary>
        private static object Build(Type type, object?[] items)
        {
            var arguments = type.GetGenericArguments();
            object?[] taken = arguments.Length < Rest ? items : [.. items[..(Rest - 1)], Build(arguments[^1], items[(Rest - 1)..])];
            return type.GetConstructor(arguments)!.Invoke(taken);
        }

        private static JsonException NotItsItems() =>
            new($"A tuple or a pair is read from an array of its items, {Places.Count} here.");
    }
}
