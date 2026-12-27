using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// What the server reads a Server Action's argument with, beside the wire's own converters (#2528): a fill is abstract
/// and names its kind as data; a gradient's line, an ellipse's extent and a tile's side are built through factories,
/// which System.Text.Json would read as their defaults; and a layered brush is built from its layers.
/// </summary>
public static partial class EqJson
{
    /// <summary>The readers, which the Server Action endpoint adds to the options it reads arguments with.</summary>
    internal static IEnumerable<JsonConverter> ArgumentReaders() =>
    [
        new BrushReader<Brush>(), new BrushReader<Gradient>(), new BrushReader<Pattern>(), new BrushReader<ArtworkPattern>(),
        new LayeredBrushReader(), new GradientLineReader(), new RadialExtentReader(), new TileLengthReader(),
    ];

    /// <summary>A member the value cannot be built without.</summary>
    private static T Required<T>(JsonElement element, string member, JsonSerializerOptions options) =>
        Find(element, member) is { } found && found.Deserialize<T>(options) is { } value
            ? value
            : throw new JsonException($"A {member} is missing.");

    /// <summary>A tile with neither a length nor a fit draws nothing a box can keep, and its constructor cannot refuse
    /// it, since a fit is set after: refused once the whole value is read.</summary>
    internal static void RefuseATileWithNoSize(JsonTypeInfo info)
    {
        if (info.Kind == JsonTypeInfoKind.Object && typeof(ArtworkPattern).IsAssignableFrom(info.Type))
            info.OnDeserialized = read =>
            {
                if (read is ArtworkPattern { Fit: null, Width.IsAuto: true, Height.IsAuto: true })
                    throw new JsonException("A tile has neither a width, a height nor a fit.");
            };
    }

    /// <summary>A fill declared by a base of the closed set, read as the kind its <c>brushKind</c> names, which must be
    /// one of that base's. One of one colour crosses as its token and names none, so it is read as a solid.</summary>
    private sealed class BrushReader<TBrush> : JsonConverter<TBrush>
        where TBrush : Brush
    {
        public override TBrush Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var type = Find(root, nameof(Brush.BrushKind)) is { } kind ? TypeOf(kind.Deserialize<BrushKind>(options)) : typeof(SolidBrush);
            return typeof(TBrush).IsAssignableFrom(type)
                ? (TBrush)root.Deserialize(type, options)!
                : throw new JsonException($"A {type.Name} is no {typeof(TBrush).Name}.");
        }

        public override void Write(Utf8JsonWriter writer, TBrush value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, Options);
    }

    private static Type TypeOf(BrushKind kind) => kind switch
    {
        BrushKind.Solid => typeof(SolidBrush),
        BrushKind.Linear => typeof(LinearGradient),
        BrushKind.Radial => typeof(RadialGradient),
        BrushKind.Grid => typeof(GridPattern),
        BrushKind.Drawing => typeof(DrawingPattern),
        BrushKind.Image => typeof(ImagePattern),
        BrushKind.Layered => typeof(LayeredBrush),
        _ => throw new JsonException($"No fill is of kind {kind}."),
    };

    /// <summary>
    /// A layered brush, built from its layers, each with its own area. An area set on the layered brush is set on every
    /// layer, so the one it crosses with says more only where it is not the default: set back, the default would move a
    /// pattern out of its padding box.
    /// </summary>
    private sealed class LayeredBrushReader : JsonConverter<LayeredBrush>
    {
        public override LayeredBrush Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var layers = Required<List<Brush>>(root, nameof(LayeredBrush.Layers), options);
            var layered = new LayeredBrush(layers);
            if (Find(root, nameof(Brush.Area))?.Deserialize<BoxArea>(options) is { } area && area != BoxArea.Border)
                layered = layered with { Area = area };
            if (Find(root, nameof(Brush.ClipTo))?.Deserialize<BoxArea>(options) is { } clip && clip != BoxArea.Border)
                layered = layered with { ClipTo = clip };
            return layered;
        }

        public override void Write(Utf8JsonWriter writer, LayeredBrush value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize<Brush>(writer, value, Options);
    }

    private sealed class GradientLineReader : JsonConverter<GradientLine>
    {
        public override GradientLine Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var kind = Required<GradientLineKind>(root, nameof(GradientLine.Kind), options);
            return kind switch
            {
                GradientLineKind.Angle => GradientLine.Angle(Required<float>(root, nameof(GradientLine.Degrees), options)),
                GradientLineKind.Between => GradientLine.Between(Required<Point>(root, nameof(GradientLine.Start), options),
                    Required<Point>(root, nameof(GradientLine.End), options)),
                _ => (GradientLine)Required<GradientDirection>(root, nameof(GradientLine.Direction), options),
            };
        }

        public override void Write(Utf8JsonWriter writer, GradientLine value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, Options);
    }

    private sealed class RadialExtentReader : JsonConverter<RadialExtent>
    {
        public override RadialExtent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var kind = Required<RadialExtentKind>(root, nameof(RadialExtent.Kind), options);
            float Radius(string member) => Required<float>(root, member, options);
            return kind switch
            {
                RadialExtentKind.Fraction => RadialExtent.Fraction(Radius(nameof(RadialExtent.X)), Radius(nameof(RadialExtent.Y))),
                RadialExtentKind.Dp => RadialExtent.Dp(Radius(nameof(RadialExtent.X)), Radius(nameof(RadialExtent.Y))),
                RadialExtentKind.ClosestSide => RadialExtent.ClosestSide,
                RadialExtentKind.FarthestSide => RadialExtent.FarthestSide,
                RadialExtentKind.ClosestCorner => RadialExtent.ClosestCorner,
                RadialExtentKind.FarthestCorner => RadialExtent.FarthestCorner,
                RadialExtentKind.ClosestSideCircle => RadialExtent.ClosestSideCircle,
                RadialExtentKind.FarthestSideCircle => RadialExtent.FarthestSideCircle,
                RadialExtentKind.ClosestCornerCircle => RadialExtent.ClosestCornerCircle,
                RadialExtentKind.FarthestCornerCircle => RadialExtent.FarthestCornerCircle,
                _ => throw new JsonException($"No ellipse is of kind {kind}."),
            };
        }

        public override void Write(Utf8JsonWriter writer, RadialExtent value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, Options);
    }

    private sealed class TileLengthReader : JsonConverter<TileLength>
    {
        public override TileLength Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            if (Required<bool>(root, nameof(TileLength.IsAuto), options)) return default;
            var value = Required<float>(root, nameof(TileLength.Value), options);
            var fraction = Required<bool>(root, nameof(TileLength.IsFraction), options);
            return fraction ? TileLength.Fraction(value) : (TileLength)value;
        }

        public override void Write(Utf8JsonWriter writer, TileLength value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, Options);
    }
}
