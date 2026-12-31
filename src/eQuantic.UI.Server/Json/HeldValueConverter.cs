using System.Collections.Frozen;
using System.Dynamic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using eQuantic.UI.Server.Rendering;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// A value held where its type says nothing of it (<see cref="HeldPositions"/>): written with what it is beside it, so the browser holds
/// what boxing it there makes (#3165). JSON has no place for that, and a long arrived as a text, a member as its name and a pair as an
/// array, each of which a cast to its own type answered wrong.
/// <para>
/// A text, a bool, a number of 53 bits, and a <c>Uri</c> and a <c>Version</c>, which the browser holds as their text, are written bare. ANYTHING else goes inside <c>{ "$held": …, "value": … }</c>: a JSON object or array in such a place is always this one,
/// and what a visitor typed is inside a value, whatever its members are called.
/// </para>
/// <para>
/// A type is written by its name where the component's own code names it (<see cref="HeldNames"/>), and .NET's scalars by theirs. A
/// sequence, a tuple and an anonymous object need none, each of what they hold being a held value itself. Any other value is refused,
/// which leaves its member out of the page and says so in the log: the browser showed <c>[object Object]</c> for it, or a member's name
/// in another casing.
/// </para>
/// </summary>
/// <param name="names">The types the component's code says how to build.</param>
/// <param name="contract">The options a value of a type is written with by its members.</param>
internal sealed class HeldValueConverter(HeldNames names, Func<Type, JsonSerializerOptions> contract) : JsonConverterFactory
{
    /// <summary>The scalars whose JSON says all there is to say, or that the browser holds as the text .NET writes them as.</summary>
    private static readonly FrozenSet<Type> Bare = new[]
    {
        typeof(bool), typeof(string), typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(Uri), typeof(Version),
    }.ToFrozenSet();

    private static readonly FrozenSet<Type> Named = ActionTypes.Values.Except(Bare).ToFrozenSet();

    /// <summary>How deep a value is written, which is as deep as the serializer goes by itself: one that holds itself has no end.</summary>
    private const int Deepest = 64;

    public override bool CanConvert(Type typeToConvert) =>
        HeldPositions.Holds((typeToConvert.IsGenericType ? typeToConvert.GetGenericTypeDefinition() : typeToConvert).FullName);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(Held<>).MakeGenericType(typeToConvert), this)!;

    /// <summary>Writes <paramref name="value"/> as one of a held position.</summary>
    /// <param name="writer">Where it goes.</param>
    /// <param name="value">The value.</param>
    /// <param name="isErased">Whether a type parameter of the component's own holds it, whose code reads its members through what
    /// constrains it: a type nothing names crosses as those members, where an <c>object</c> of it is refused.</param>
    public void Write(Utf8JsonWriter writer, object? value, bool isErased = false)
    {
        if (writer.CurrentDepth >= Deepest)
            throw new InvalidOperationException($"A value held as an object is more than {Deepest} levels deep, or holds itself.");
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }
        var type = value.GetType();
        if (Bare.Contains(type) || value is double and not (double.NaN or double.PositiveInfinity or double.NegativeInfinity))
        {
            JsonSerializer.Serialize(writer, value, type, EqJson.Options);
            return;
        }

        writer.WriteStartObject();
        switch (value)
        {
            // The names no JSON number has, as the text the browser's Number reads.
            case double number:
                Name(type.FullName!);
                writer.WriteStringValue(number.ToString(CultureInfo.InvariantCulture));
                break;
            case float number when !float.IsFinite(number):
                Name(type.FullName!);
                writer.WriteStringValue(number.ToString(CultureInfo.InvariantCulture));
                break;
            case var _ when Named.Contains(type):
                Name(type.FullName!);
                JsonSerializer.Serialize(writer, value, type, EqJson.Options);
                break;
            case JsonElement or JsonNode or JsonDocument:
                Name(value is JsonNode ? HeldPositions.Node : HeldPositions.Json);
                JsonSerializer.Serialize(writer, value, type, EqJson.Options);
                break;
            case var _ when EqJson.Positions(type) is not null:
                Name(type.IsAssignableTo(typeof(ITuple)) ? HeldPositions.Tuple : HeldPositions.Pair);
                Items(EqJson.PlacedIn(value));
                break;
            case var _ when names.Holds(type):
                // The wire carries what a set holds and never how it finds it, here as in a member of its own type.
                if (ForeignComparer.Of(value, type) is { } foreign)
                    throw new InvalidOperationException($"{foreign} is held as an object, and the browser's copy would not find or order what "
                        + "it holds as it does. Build it with the default comparer, or decide on the server and keep the result.");
                Name(type.ToString());
                JsonSerializer.Serialize(writer, value, type, contract(type));
                break;
            case ExpandoObject bag:
                Name(HeldPositions.Members);
                Members(bag);
                Text();
                break;
            case var _ when IsAnonymous(type):
                Name(HeldPositions.Members);
                Members(MembersOf(type).Select(member => KeyValuePair.Create(member.Name, member.Get!(value))));
                // The browser's names are lower case, and the text has the ones the C# says.
                writer.WriteStartArray(HeldPositions.Text);
                foreach (var member in type.GetProperties()) writer.WriteStringValue(member.Name);
                writer.WriteEndArray();
                break;
            case var _ when isErased && value is not System.Collections.IEnumerable && MembersOf(type).Any():
                Name(HeldPositions.Members);
                Members(MembersOf(type).Select(member => KeyValuePair.Create(member.Name, member.Get!(value))));
                break;
            case System.Collections.IEnumerable items:
                Name(HeldPositions.Items);
                Items(items);
                Text();
                break;
            default:
                throw new InvalidOperationException($"A {type} is held as an object, and no code of the page names that type, so the browser "
                    + "could not tell what it is. Declare it by its own type, cast it to its type where the page reads it, or keep its text.");
        }
        writer.WriteEndObject();

        void Name(string name)
        {
            writer.WriteString(HeldPositions.Type, name);
            writer.WritePropertyName(HeldPositions.Value);
        }

        // The name of its class, which is what one with no ToString of its own writes. A type of the app's stays on the server.
        void Text()
        {
            if (IsDotNets(type) && type.GetMethod(nameof(ToString), Type.EmptyTypes)!.DeclaringType is { } says && (says == typeof(object) || says == typeof(ValueType)))
                writer.WriteString(HeldPositions.Text, type.ToString());
        }

        void Items(System.Collections.IEnumerable items)
        {
            writer.WriteStartArray();
            foreach (var item in items) Write(writer, item);
            writer.WriteEndArray();
        }

        void Members(IEnumerable<KeyValuePair<string, object?>> members)
        {
            writer.WriteStartObject();
            foreach (var (name, held) in members)
            {
                writer.WritePropertyName(name);
                Write(writer, held);
            }
            writer.WriteEndObject();
        }
    }

    private static IEnumerable<System.Text.Json.Serialization.Metadata.JsonPropertyInfo> MembersOf(Type type) =>
        TwinWire.Contract(type)?.Properties.Where(member => member.Get is not null) ?? [];

    /// <summary>Whether .NET ships the type and every one it is made of, so its name says nothing of the app.</summary>
    private static bool IsDotNets(Type type) => type.HasElementType
        ? IsDotNets(type.GetElementType()!)
        : type.Assembly.GetName().Name!.StartsWith("System.", StringComparison.Ordinal) && type.GetGenericArguments().All(IsDotNets);

    private static bool IsAnonymous(Type type) =>
        type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false) && type.Name.Contains("AnonymousType", StringComparison.Ordinal);

    private sealed class Held<T>(HeldValueConverter held) : JsonConverter<T>
    {
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => held.Write(writer, value);

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("What a value held as an object is goes from the server to the browser alone, and is never read here.");
    }
}
