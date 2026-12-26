using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// A dictionary a <c>[JsonExtensionData]</c> marks, in options of the app's own that take the SDK's converters
/// (<see cref="EqJson.Configure"/>): its entries are members of the value. <c>System.Text.Json</c> hands the member to its
/// converter where that is not its own, and the one that writes a dictionary as its pairs wrote an array among the
/// members, which is not JSON (#2990). A converter the app gives the member itself is its own to keep, and so is what
/// .NET does with a <c>JsonObject</c>. The wire's own options have none of it (<see cref="MemberNames"/>).
/// </summary>
internal static class ExtensionData
{
    /// <summary>Has the entries of each written as members.</summary>
    public static void Write(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object) return;
        foreach (var member in type.Properties)
            if (member is { IsExtensionData: true, CustomConverter: null } && EqJson.DictionaryEntries(member.PropertyType) is { } entries)
                member.CustomConverter = (JsonConverter)Activator.CreateInstance(
                    typeof(EntriesConverter<,>).MakeGenericType(member.PropertyType, entries.Value))!;
    }

    private sealed class EntriesConverter<TDictionary, TValue> : JsonConverter<TDictionary>
        where TDictionary : IEnumerable<KeyValuePair<string, TValue>>
    {
        public override void Write(Utf8JsonWriter writer, TDictionary value, JsonSerializerOptions options)
        {
            foreach (var (name, item) in value)
            {
                writer.WritePropertyName(name);
                JsonSerializer.Serialize(writer, item, options);
            }
        }

        /// <summary>Never asked: a member no property takes is read by the converter of the dictionary's values.</summary>
        public override TDictionary Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException($"The entries of a {typeof(TDictionary).Name} are read one at a time.");
    }
}
