using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// A type with two members only a case apart, <c>Id</c> and <c>ID</c>, read letter for letter where an action's arguments
/// are read in whatever case a client writes a name (#2988). One name would be both's there, and <c>System.Text.Json</c>
/// refuses the type, so the action answered 500 to every call. What such a value holds is read letter for letter too, and so
/// is a base whose <c>[JsonDerivedType]</c> leads to one: only .NET's own converter reads a type by its discriminator.
/// </summary>
internal sealed class CaseApartArgumentConverter : JsonConverterFactory
{
    private static readonly JsonSerializerOptions Exact = new(EqJson.Options) { Converters = { new UploadedFileArgumentConverter() } };

    /// <summary>The type is asked by its own members first: few have such a pair, and the rest are not described twice.</summary>
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.GetCustomAttributes<JsonDerivedTypeAttribute>(inherit: false).Select(known => known.DerivedType).Prepend(typeToConvert).Any(HasAPair);

    private static bool HasAPair(Type type) => AreApartByCase(MemberNames.Of(type))
        && Exact.GetTypeInfo(type) is { Kind: JsonTypeInfoKind.Object } described && AreApartByCase(described.Properties.Select(member => member.Name));

    private static bool AreApartByCase(IEnumerable<string> names) =>
        names.GroupBy(name => name, StringComparer.OrdinalIgnoreCase).Any(same => same.Skip(1).Any());

    /// <summary>
    /// A type this reads whole keeps its discriminators to the options it is read with: <c>System.Text.Json</c> refuses a
    /// type that has both them and a converter that is not its own.
    /// </summary>
    public static void TakeDiscriminators(JsonTypeInfo type)
    {
        if (type.Converter is ILetterForLetter) type.PolymorphismOptions = null;
    }

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(LetterForLetter<>).MakeGenericType(typeToConvert))!;

    private interface ILetterForLetter;

    private sealed class LetterForLetter<T> : JsonConverter<T>, ILetterForLetter
    {
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<T>(ref reader, Exact);

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            throw new NotSupportedException("The converter reads an action's arguments only.");
    }
}
