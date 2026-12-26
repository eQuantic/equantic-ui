using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace eQuantic.UI.Primitives;

/// <summary>
/// A <see cref="TypeScaling"/> as JSON, both ways: the object its members make (<c>kind</c>, <c>growth</c>, <c>ceiling</c> and
/// <c>table</c>), and the scaling that object states, through the factories that refuse what is refused. A scaling's members
/// have no accessor that sets them, and its constructor is private, so a serializer left to itself brought a style a browser
/// sent back through a Server Action as the platform's curve with nothing said: it comes back as it went. A missing ceiling
/// is <c>null</c> and also a ceiling written as the text <c>Infinity</c>, which is how .NET and the browser spell the number.
/// </summary>
internal sealed class TypeScalingJsonConverter : JsonConverter<TypeScaling>
{
    public override TypeScaling Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("A type scaling is an object.");
        TypeScalingKind? kind = null;
        float? growth = null;
        float? ceiling = null;
        var table = new List<TypeStop>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString() ?? "";
            reader.Read();
            switch (name.ToLowerInvariant())
            {
                case "kind":
                    kind = Kind(ref reader);
                    break;
                case "growth":
                    growth = Number(ref reader);
                    break;
                case "ceiling":
                    ceiling = reader.TokenType == JsonTokenType.Null ? null : Number(ref reader);
                    break;
                case "table":
                    if (reader.TokenType == JsonTokenType.Null) break;
                    if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException("A table is a list of stops.");
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndArray) table.Add(Stop(ref reader));
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        return kind switch
        {
            null => throw new JsonException("A type scaling states its kind."),
            TypeScalingKind.Linear => TypeScaling.Linear(
                growth ?? throw new JsonException("A linear type scaling states its growth."), ceiling ?? float.PositiveInfinity),
            TypeScalingKind.Stops => TypeScaling.Stops(table),
            _ => TypeScaling.Platform,
        };
    }

    /// <summary>A kind by its name or its number. One this vocabulary does not have is refused: read as the platform's
    /// curve, a style a browser sent back would change how it grows with nothing said.</summary>
    private static TypeScalingKind Kind(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.Number when reader.TryGetByte(out var number) && Enum.IsDefined((TypeScalingKind)number) => (TypeScalingKind)number,
        JsonTokenType.String when Enum.TryParse<TypeScalingKind>(reader.GetString(), ignoreCase: true, out var named) && Enum.IsDefined(named) => named,
        _ => throw new JsonException("A type scaling's kind is platform, linear or stops."),
    };

    private static TypeStop Stop(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("A stop is an object.");
        float scale = 0, size = 0, lineHeight = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString() ?? "";
            reader.Read();
            switch (name.ToLowerInvariant())
            {
                case "scale": scale = Number(ref reader); break;
                case "size": size = Number(ref reader); break;
                case "lineheight": lineHeight = Number(ref reader); break;
                default: reader.Skip(); break;
            }
        }

        return new TypeStop(scale, size, lineHeight);
    }

    /// <summary>A number as a single: a JSON number, or the text a non-finite one is written as.</summary>
    private static float Number(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.Number when reader.TryGetSingle(out var number) => number,
        JsonTokenType.String when float.TryParse(reader.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var written) => written,
        _ => throw new JsonException("A growth, a ceiling and each member of a stop is a number."),
    };

    public override void Write(Utf8JsonWriter writer, TypeScaling value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("kind", value.Kind switch
        {
            TypeScalingKind.Linear => "linear",
            TypeScalingKind.Stops => "stops",
            _ => "platform",
        });
        writer.WriteNumber("growth", value.Growth);
        if (value.Ceiling is { } ceiling) writer.WriteNumber("ceiling", ceiling);
        else writer.WriteNull("ceiling");
        if (value.Table is { } table)
        {
            writer.WriteStartArray("table");
            foreach (var stop in table)
            {
                writer.WriteStartObject();
                writer.WriteNumber("scale", stop.Scale);
                writer.WriteNumber("size", stop.Size);
                writer.WriteNumber("lineHeight", stop.LineHeight);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }
        else writer.WriteNull("table");
        writer.WriteEndObject();
    }
}
