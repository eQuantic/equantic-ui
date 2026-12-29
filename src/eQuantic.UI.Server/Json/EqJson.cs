using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// JSON serialization for the eQuantic.UI wire protocol. Types that JavaScript cannot represent
/// without precision loss cross the wire as <b>strings</b> so the client compat runtime can restore
/// them exactly:
/// <list type="bullet">
///   <item>64-bit integers (<see cref="long"/>/<see cref="ulong"/>) → client BigInt-backed `long`.</item>
///   <item><see cref="decimal"/> → client base-10 `Decimal` (a JSON number would round through a
///   double and lose digits beyond ~17 significant figures).</item>
/// </list>
/// A dictionary crosses as its <c>[key, value]</c> pairs, which keep the order a JSON object loses for
/// integer-like keys (<see cref="DictionaryPairsConverter"/>), a rectangular array as its lengths and its
/// elements (<see cref="RectangularArrayConverter"/>), and a value tuple or a pair as the array of its items
/// (<see cref="PositionalConverter"/>). What a value of the SDK's works out from its own members is not
/// written (<see cref="DerivedMembers"/>), and a member left out by its value is (<see cref="ConditionalMembers"/>).
/// A stack is read back with the top it was written from (<see cref="StackOrder"/>).
/// A member is called what its twin calls it (<see cref="MemberNames"/>), in <see cref="Options"/>, the wire's own.
/// Reads stay lenient (string <i>or</i> number). This keeps Server Action payloads and SSR state precise.
/// </summary>
public static partial class EqJson
{
    /// <summary>What the wire is written and read with: every member under its twin's name, letter for letter, since a twin
    /// may hold two that are only a case apart (Int64/UInt64 as string). JSON of the app's own keeps the names
    /// <c>[JsonPropertyName]</c> gives, in whatever options it is written with.</summary>
    public static JsonSerializerOptions Options { get; } = Wire();

    private static JsonSerializerOptions Wire()
    {
        var options = Create(MemberNames.Policy);
        options.PropertyNameCaseInsensitive = false;
        options.TypeInfoResolver = options.TypeInfoResolver!.WithAddedModifier(MemberNames.Give);
        return options;
    }

    public static JsonSerializerOptions Create(JsonNamingPolicy? namingPolicy = null)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = namingPolicy,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
        };
        Configure(options);
        return options;
    }

    /// <summary>Adds the eQuantic.UI converters to an existing options instance.</summary>
    public static void Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new Int64StringConverter());
        options.Converters.Add(new UInt64StringConverter());
        options.Converters.Add(new DecimalStringConverter());
        options.Converters.Add(new CamelCaseEnumConverter());
        options.Converters.Add(new FlagsEnumConverter());
        options.Converters.Add(new DictionaryPairsConverter());
        options.Converters.Add(new RectangularArrayConverter());
        options.Converters.Add(new PositionalConverter());
        options.Converters.Add(new ColorTokenConverter());
        options.Converters.Add(new SpaceConverter());
        options.Converters.Add(new SolidBrushConverter());
        options.TypeInfoResolver = (options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver())
            .WithAddedModifier(WriteTheKindHeld)
            .WithAddedModifier(LeaveTheDerivedOut)
            .WithAddedModifier(DerivedMembers.LeaveOut)
            .WithAddedModifier(ConditionalMembers.Write)
            .WithAddedModifier(StackOrder.Keep)
            .WithAddedModifier(ExtensionData.Write);
    }

    /// <summary>
    /// A closed hierarchy of the vocabulary (<see cref="Brush"/>, <c>OpacityGradient</c>) is written as the kind a
    /// value holds: System.Text.Json writes a value as its DECLARED type, so a member typed with the base crossed as the
    /// base's members alone, and a gradient arrived with no stop (#2528). No type is named on the wire: the kind every
    /// one of them writes as data says which twin rebuilds it. An abstract type of the vocabulary that declares such a
    /// kind, or stands under one that does, is such a hierarchy.
    /// </summary>
    private static void WriteTheKindHeld(JsonTypeInfo info)
    {
        var type = info.Type;
        // A type a converter reads (a fill a Server Action is handed) has no members to say this about.
        if (info.Kind != JsonTypeInfoKind.Object || !type.IsAbstract || type.Assembly != typeof(Brush).Assembly
            || !NamesItsKind(type)) return;
        var polymorphism = new JsonPolymorphismOptions();
        foreach (var kind in type.Assembly.GetExportedTypes()
                     .Where(candidate => !candidate.IsAbstract && candidate.IsSubclassOf(type)))
            polymorphism.DerivedTypes.Add(new JsonDerivedType(kind));
        if (polymorphism.DerivedTypes.Count > 0) info.PolymorphismOptions = polymorphism;
    }

    /// <summary>
    /// What a fill derives is not data (#2528): its colours are read from its members and a gradient's resolved stops
    /// from its stops, so neither crosses, and the browser's twins answer both themselves. <see cref="DerivedMembers"/>
    /// leaves a type that keeps a store of its own alone, as a gradient and layers of fills do, so a fill says it here.
    /// </summary>
    private static void LeaveTheDerivedOut(JsonTypeInfo info)
    {
        if (info.Kind != JsonTypeInfoKind.Object || !typeof(Brush).IsAssignableFrom(info.Type)) return;
        for (var i = info.Properties.Count - 1; i >= 0; i--)
            if (info.Properties[i].AttributeProvider is System.Reflection.PropertyInfo { Name: nameof(Brush.Colors) or nameof(Gradient.Resolved) })
                info.Properties.RemoveAt(i);
    }

    private static bool NamesItsKind(Type type)
    {
        for (var at = type; at is { IsAbstract: true }; at = at.BaseType)
            if (at.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly)
                .Any(property => property.PropertyType.IsEnum && property.GetMethod?.IsAbstract == true))
                return true;
        return false;
    }

    /// <summary>
    /// A solid brush laid where every solid is, crosses as the token it holds, so what a fill of one colour writes is
    /// what it wrote when a fill was a colour (#2528). One laid or clipped elsewhere says so beside its colour, or the
    /// area would be lost on the way. The browser reads a bare token as a solid (<c>Brush.$revive</c>).
    /// </summary>
    private sealed class SolidBrushConverter : JsonConverter<SolidBrush>
    {
        public override void Write(Utf8JsonWriter writer, SolidBrush value, JsonSerializerOptions options)
        {
            if (value is { Area: BoxArea.Border, ClipTo: BoxArea.Border })
            {
                JsonSerializer.Serialize(writer, value.Color, options);
                return;
            }
            writer.WriteStartObject();
            Member(writer, options, nameof(value.BrushKind), value.BrushKind);
            Member(writer, options, nameof(value.Color), value.Color);
            Member(writer, options, nameof(value.Area), value.Area);
            Member(writer, options, nameof(value.ClipTo), value.ClipTo);
            writer.WriteEndObject();
        }

        public override SolidBrush Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            if (Find(root, nameof(SolidBrush.Color)) is not { } color)
                return new SolidBrush(root.Deserialize<ColorToken>(options));
            var solid = new SolidBrush(color.Deserialize<ColorToken>(options));
            if (Find(root, nameof(SolidBrush.Area)) is { } area) solid = solid with { Area = area.Deserialize<BoxArea>(options) };
            if (Find(root, nameof(SolidBrush.ClipTo)) is { } clip) solid = solid with { ClipTo = clip.Deserialize<BoxArea>(options) };
            return solid;
        }

        private static void Member<T>(Utf8JsonWriter writer, JsonSerializerOptions options, string member, T value)
        {
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName(member) ?? member);
            JsonSerializer.Serialize(writer, value, options);
        }
    }

    /// <summary>The member of an object named <paramref name="member"/>, in any casing, or null.</summary>
    private static JsonElement? Find(JsonElement element, string member)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        foreach (var property in element.EnumerateObject())
            if (string.Equals(property.Name, member, StringComparison.OrdinalIgnoreCase)) return property.Value;
        return null;
    }

    /// <summary>
    /// A <see cref="eQuantic.UI.Primitives.Space"/> crosses as the browser's twin takes it (#2448): a literal as the bare
    /// number of dp it is, so an <see cref="eQuantic.UI.Primitives.EdgeInsets"/> of literals in a page's state keeps the
    /// shape it had when its sides were numbers, and a step as its rung and how many times over,
    /// <c>{ "step": "s4", "value": 2 }</c>. Read back from either: the browser sends its twin, a literal's included, as the
    /// object it holds.
    /// </summary>
    private sealed class SpaceConverter : JsonConverter<eQuantic.UI.Primitives.Space>
    {
        public override void Write(Utf8JsonWriter writer, eQuantic.UI.Primitives.Space value, JsonSerializerOptions options)
        {
            if (value.IsLiteral)
            {
                writer.WriteNumberValue(value.Value);
                return;
            }
            writer.WriteStartObject();
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName(nameof(value.Step)) ?? nameof(value.Step));
            JsonSerializer.Serialize(writer, value.Step, options);
            writer.WriteNumber(options.PropertyNamingPolicy?.ConvertName(nameof(value.Value)) ?? nameof(value.Value), value.Value);
            writer.WriteEndObject();
        }

        public override eQuantic.UI.Primitives.Space Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number) return reader.GetSingle();
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"A distance is read from a number of dp or from its step and value, not from {reader.TokenType}.");
            var space = default(eQuantic.UI.Primitives.Space);
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var name = reader.GetString();
                reader.Read();
                if (string.Equals(name, nameof(space.Step), StringComparison.OrdinalIgnoreCase))
                    space = space with { Step = JsonSerializer.Deserialize<eQuantic.UI.Primitives.SpaceStep>(ref reader, options) };
                else if (string.Equals(name, nameof(space.Value), StringComparison.OrdinalIgnoreCase))
                    space = space with { Value = reader.GetSingle() };
                else reader.Skip();
            }
            return space;
        }
    }

    /// <summary>
    /// A <see cref="eQuantic.UI.Primitives.ColorToken"/> crosses as its twin holds it: its light and dark legs, its
    /// More pair where it differs from Standard at either level, and its Medium pair where that is not its More pair
    /// (the fewest legs that say it: a reader states each pair it finds, so what comes back equals what was written).
    /// Written as
    /// its public properties, every token carried both More legs, equal to its Standard ones when it states none, and
    /// the browser, which reads a More leg's presence as the token switching at More, wrote a contrast switch for a
    /// token the server wrote without one: a token of a theme's own record hydrated to another class. The browser's
    /// twin now also drops a More leg equal to its Standard one when it revives a token, so that symptom has two
    /// guards; this converter is still the wire's shape (`ThemeValuesShellTests`) and what keeps a token whole when
    /// it is read back. Read back from the same shape, so the More legs a browser sends are kept, where the record's
    /// constructor dropped them.
    /// </summary>
    private sealed class ColorTokenConverter : JsonConverter<eQuantic.UI.Primitives.ColorToken>
    {
        public override void Write(Utf8JsonWriter writer, eQuantic.UI.Primitives.ColorToken value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            Leg(writer, options, nameof(value.Light), value.Light);
            Leg(writer, options, nameof(value.Dark), value.Dark);
            if (value.DiffersAtMore || value.DiffersAtMedium)
            {
                Leg(writer, options, nameof(value.MoreLight), value.MoreLight);
                Leg(writer, options, nameof(value.MoreDark), value.MoreDark);
            }
            if (value.DiffersAtMedium)
            {
                Leg(writer, options, nameof(value.MediumLight), value.MediumLight);
                Leg(writer, options, nameof(value.MediumDark), value.MediumDark);
            }
            writer.WriteEndObject();
        }

        public override eQuantic.UI.Primitives.ColorToken Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"A colour token is read from an object of its legs, not from {reader.TokenType}.");
            eQuantic.UI.Primitives.Color? light = null, dark = null, moreLight = null, moreDark = null, mediumLight = null, mediumDark = null;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var name = reader.GetString();
                reader.Read();
                // A member of the token's own JSON that is no leg (`differsAtMore`, which it answers from them) is skipped.
                if (Is(name, nameof(eQuantic.UI.Primitives.ColorToken.Light))) light = Color(ref reader, options);
                else if (Is(name, nameof(eQuantic.UI.Primitives.ColorToken.Dark))) dark = Color(ref reader, options);
                else if (Is(name, nameof(eQuantic.UI.Primitives.ColorToken.MoreLight))) moreLight = Color(ref reader, options);
                else if (Is(name, nameof(eQuantic.UI.Primitives.ColorToken.MoreDark))) moreDark = Color(ref reader, options);
                else if (Is(name, nameof(eQuantic.UI.Primitives.ColorToken.MediumLight))) mediumLight = Color(ref reader, options);
                else if (Is(name, nameof(eQuantic.UI.Primitives.ColorToken.MediumDark))) mediumDark = Color(ref reader, options);
                else reader.Skip();
            }
            var standard = light ?? throw new JsonException("A colour token names its light leg.");
            var token = new eQuantic.UI.Primitives.ColorToken(standard, dark ?? standard);
            // Each pair found is stated, and a leg a present pair lacks is the one the token answers without it: the other
            // level's, then the Standard one.
            if (moreLight is not null || moreDark is not null)
                token = token.WithMore(moreLight ?? mediumLight ?? token.Light, moreDark ?? mediumDark ?? token.Dark);
            if (mediumLight is not null || mediumDark is not null)
                token = token.WithMedium(mediumLight ?? moreLight ?? token.Light, mediumDark ?? moreDark ?? token.Dark);
            return token;
        }

        private static void Leg(Utf8JsonWriter writer, JsonSerializerOptions options, string member, eQuantic.UI.Primitives.Color color)
        {
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName(member) ?? member);
            JsonSerializer.Serialize(writer, color, options);
        }

        private static eQuantic.UI.Primitives.Color Color(ref Utf8JsonReader reader, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<eQuantic.UI.Primitives.Color>(ref reader, options);

        private static bool Is(string? name, string member) => string.Equals(name, member, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The key and value types of a dictionary of .NET's own collections (<c>System.Collections.*</c>),
    /// which crosses the wire as its pairs, or null for any other type: one that is a dictionary only in
    /// shape (an <c>ExpandoObject</c>, a <c>JsonObject</c>, a type of an app's own) is written as
    /// System.Text.Json writes it, an object. The conformance harness writes a .NET value by the same rule.
    /// </summary>
    internal static (Type Key, Type Value)? DictionaryEntries(Type type)
    {
        if (!type.IsGenericType || type.Namespace?.StartsWith("System.Collections", StringComparison.Ordinal) != true)
            return null;
        foreach (var candidate in type.IsInterface ? type.GetInterfaces().Prepend(type) : type.GetInterfaces())
        {
            if (!candidate.IsGenericType) continue;
            var definition = candidate.GetGenericTypeDefinition();
            if (definition != typeof(IReadOnlyDictionary<,>) && definition != typeof(IDictionary<,>)) continue;
            var arguments = candidate.GetGenericArguments();
            return (arguments[0], arguments[1]);
        }
        return null;
    }

    /// <summary>
    /// A dictionary crosses as its PAIRS, a JSON array of <c>[key, value]</c> arrays in the order it
    /// enumerates (#437). A JSON object lists every integer-like name first and ascending in the browser,
    /// which parses one before any code sees it, so a <c>Dictionary&lt;int, string&gt;</c> holding 3, then
    /// 1 arrived as 1, 3. A key is written as a value of its type, by the converter that writes that type
    /// everywhere else, and a double's or a single's NaN and infinities, which no JSON number holds, as
    /// the text .NET and the browser's <c>Number</c> read back.
    /// <para>
    /// It takes every dictionary of .NET's own collections (<see cref="DictionaryEntries"/>): the shapes the
    /// browser holds as its class, and whatever implements them behind a member typed <c>object</c>, a
    /// read-only view, a frozen, an immutable or a concurrent dictionary, each in the order .NET enumerates
    /// it. Reads take the pairs, the only form the browser writes, into the shapes it holds as its class
    /// and a read-only view; a repeated key keeps its last value, as a repeated property name does.
    /// </para>
    /// </summary>
    private sealed class DictionaryPairsConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => DictionaryEntries(typeToConvert) is not null;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            var (key, value) = DictionaryEntries(typeToConvert)!.Value;
            return (JsonConverter)Activator.CreateInstance(
                typeof(DictionaryPairsConverter<,,>).MakeGenericType(typeToConvert, key, value))!;
        }
    }

    private sealed class DictionaryPairsConverter<TDictionary, TKey, TValue> : JsonConverter<TDictionary>
        where TDictionary : IEnumerable<KeyValuePair<TKey, TValue>>
        where TKey : notnull
    {
        /// <summary>What a read builds, chosen once for the type: the dictionary itself behind every shape
        /// it implements, the sorted two as their own classes, a read-only view over one. Null for a type
        /// the browser never sends, which is refused.</summary>
        private static readonly Func<Dictionary<TKey, TValue>, TDictionary>? Build = Builder();

        public override void Write(Utf8JsonWriter writer, TDictionary value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (var (key, item) in value)
            {
                writer.WriteStartArray();
                WriteKey(writer, key, options);
                JsonSerializer.Serialize(writer, item, options);
                writer.WriteEndArray();
            }
            writer.WriteEndArray();
        }

        public override TDictionary Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (Build is null)
                throw new JsonException($"A {typeof(TDictionary).Name} is written as its pairs, and read back only as a dictionary the browser holds as its class.");
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException($"A dictionary is read from its pairs, an array of [key, value] arrays, not from {reader.TokenType}.");
            var dictionary = new Dictionary<TKey, TValue>();
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                if (reader.TokenType != JsonTokenType.StartArray || !reader.Read() || reader.TokenType == JsonTokenType.EndArray)
                    throw NotAPair();
                var key = ReadKey(ref reader, options);
                if (!reader.Read() || reader.TokenType == JsonTokenType.EndArray) throw NotAPair();
                var value = JsonSerializer.Deserialize<TValue>(ref reader, options)!;
                if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray) throw NotAPair();
                dictionary[key] = value;
            }
            try
            {
                return Build(dictionary);
            }
            catch (InvalidOperationException unordered)
            {
                // A sorted one of keys that have no order, which no page can build.
                throw new JsonException($"The keys of a {typeof(TDictionary).Name} have no order.", unordered);
            }
        }

        private static void WriteKey(Utf8JsonWriter writer, TKey key, JsonSerializerOptions options)
        {
            if (key is double d && !double.IsFinite(d)) writer.WriteStringValue(d.ToString(CultureInfo.InvariantCulture));
            else if (key is float f && !float.IsFinite(f)) writer.WriteStringValue(f.ToString(CultureInfo.InvariantCulture));
            else JsonSerializer.Serialize(writer, key, options);
        }

        private static TKey ReadKey(ref Utf8JsonReader reader, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String && typeof(TKey) == typeof(double))
                return (TKey)(object)double.Parse(reader.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (reader.TokenType == JsonTokenType.String && typeof(TKey) == typeof(float))
                return (TKey)(object)float.Parse(reader.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture);
            return JsonSerializer.Deserialize<TKey>(ref reader, options)
                ?? throw new JsonException("A dictionary's key cannot be null.");
        }

        private static Func<Dictionary<TKey, TValue>, TDictionary>? Builder()
        {
            if (typeof(TDictionary).IsAssignableFrom(typeof(Dictionary<TKey, TValue>)))
                return dictionary => (TDictionary)(object)dictionary;
            var definition = typeof(TDictionary).GetGenericTypeDefinition();
            if (definition == typeof(SortedDictionary<,>))
                return dictionary => (TDictionary)(object)new SortedDictionary<TKey, TValue>(dictionary);
            if (definition == typeof(SortedList<,>))
                return dictionary => (TDictionary)(object)new SortedList<TKey, TValue>(dictionary);
            if (definition == typeof(ReadOnlyDictionary<,>))
                return dictionary => (TDictionary)(object)new ReadOnlyDictionary<TKey, TValue>(dictionary);
            return null;
        }

        private static JsonException NotAPair() => new("A dictionary's pair is a [key, value] array.");
    }

    /// <summary>
    /// A rectangular array, <c>T[,]</c> and every higher rank, crosses as the browser's class holds it: the length
    /// of each dimension beside the elements in the order .NET enumerates them,
    /// <c>{"lengths":[2,3],"items":[…]}</c> (#2651). System.Text.Json refuses one, so a page's field of that type
    /// was left out of the document and a Server Action that took or answered one failed. Rows of arrays would
    /// lose the columns of an array with no row. A read is a browser's input: lengths that are not the type's
    /// rank, that .NET cannot create, or that do not count the elements sent are refused before anything is
    /// created.
    /// </summary>
    private sealed class RectangularArrayConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => typeToConvert.IsArray && typeToConvert.GetArrayRank() > 1;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(
                typeof(RectangularArrayConverter<,>).MakeGenericType(typeToConvert, typeToConvert.GetElementType()!))!;
    }

    private sealed class RectangularArrayConverter<TArray, TElement> : JsonConverter<TArray> where TArray : class
    {
        private const string Lengths = "lengths";
        private const string Items = "items";

        public override void Write(Utf8JsonWriter writer, TArray value, JsonSerializerOptions options)
        {
            var array = (Array)(object)value;
            writer.WriteStartObject();
            writer.WriteStartArray(Lengths);
            for (var dimension = 0; dimension < array.Rank; dimension++) writer.WriteNumberValue(array.GetLength(dimension));
            writer.WriteEndArray();
            writer.WriteStartArray(Items);
            foreach (TElement item in array) JsonSerializer.Serialize(writer, item, options);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        public override TArray Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"A rectangular array is read from an object of its lengths and its items, not from {reader.TokenType}.");
            int[]? lengths = null;
            List<TElement>? items = null;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var name = reader.GetString();
                reader.Read();
                if (name == Lengths) lengths = JsonSerializer.Deserialize<int[]>(ref reader, options);
                else if (name == Items) items = JsonSerializer.Deserialize<List<TElement>>(ref reader, options);
                else reader.Skip();
            }
            if (lengths is null || items is null || lengths.Length != typeToConvert.GetArrayRank()
                || lengths.Any(length => length < 0 || length > Array.MaxLength) || Count(lengths) != items.Count)
                throw new JsonException("A rectangular array names the length of each dimension, and as many items as they hold.");

            var array = Array.CreateInstance(typeof(TElement), lengths);
            var index = new int[lengths.Length];
            foreach (var item in items)
            {
                array.SetValue(item, index);
                // The next place, the last dimension moving fastest.
                for (var dimension = index.Length - 1; dimension >= 0 && ++index[dimension] == lengths[dimension]; dimension--)
                    index[dimension] = 0;
            }
            return (TArray)(object)array;
        }

        /// <summary>The elements the lengths hold, or -1 where their count passes what .NET creates before a later
        /// length is read, a 0 included, which would answer the request with an error of its own.</summary>
        private static long Count(int[] lengths)
        {
            var count = 1L;
            foreach (var length in lengths)
                if ((count *= length) > uint.MaxValue) return -1;
            return count;
        }
    }

    /// <summary>
    /// Enums cross as their MEMBER NAME in camelCase — the representation transpiled code compares
    /// against (`PackageCategory.Data` is the string `'data'` in the browser). A JSON number would
    /// silently fail every comparison the client makes, ANYWHERE in the payload: SSR state, Server
    /// Action arguments and results alike. Reads accept the name (either casing) or the ordinal, so
    /// a client that still sends a number keeps working, and refuse a name no member has, as
    /// System.Text.Json's own enum converter does: read as the enum's default, a stale or forged value
    /// became its first member, and two such keys of a dictionary collapsed into one.
    /// <para>Flags enums are the exception the transpiler already carves out — they are numeric on
    /// both sides (a combination has no member name), so they stay numbers here too.</para>
    /// </summary>
    private sealed class CamelCaseEnumConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) =>
            typeToConvert.IsEnum && !typeToConvert.IsDefined(typeof(FlagsAttribute), inherit: false);

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(
                typeof(CamelCaseEnumConverter<>).MakeGenericType(typeToConvert))!;
    }

    private sealed class CamelCaseEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
    {
        private static readonly bool Unsigned = Enum.GetUnderlyingType(typeof(TEnum)) == typeof(ulong);

        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number)
                return (TEnum)(Unsigned ? Enum.ToObject(typeof(TEnum), reader.GetUInt64()) : Enum.ToObject(typeof(TEnum), reader.GetInt64()));
            return Parse(reader.GetString());
        }

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
            writer.WriteStringValue(Name(value));

        /// <summary>
        /// A dictionary's key, which is the same camelCase name as a property name. System.Text.Json
        /// writes a key only through a converter that says how, and this one did not, so a dictionary
        /// keyed by an enum was refused both ways (#442).
        /// </summary>
        public override void WriteAsPropertyName(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
            writer.WritePropertyName(Name(value));

        public override TEnum ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            Parse(reader.GetString());

        private static string Name(TEnum value) => TwinName.Of(value.ToString());

        private static TEnum Parse(string? name) => ParseOrRefuse<TEnum>(name);
    }

    /// <summary>
    /// A <c>[Flags]</c> enum crosses as its NUMBER, which the transpiled side holds, a dictionary's key
    /// included. System.Text.Json's own converter already writes the value as a number, but it writes a
    /// key by the member names (<c>"Read, Write"</c>), which the browser does not hold (#442). A 64-bit
    /// enum's value is written as its digits in a string, as a <c>long</c> is, which the browser holds as
    /// a BigInt: a JSON number past 2^53 lost its low digits there (#551). Reads take the number, as a
    /// number or as text, or the names, and refuse anything else.
    /// </summary>
    private sealed class FlagsEnumConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) =>
            typeToConvert.IsEnum && typeToConvert.IsDefined(typeof(FlagsAttribute), inherit: false);

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(
                typeof(FlagsEnumConverter<>).MakeGenericType(typeToConvert))!;
    }

    private sealed class FlagsEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
    {
        private static readonly bool Unsigned = Enum.GetUnderlyingType(typeof(TEnum)) == typeof(ulong);

        private static readonly bool Wide = Unsigned || Enum.GetUnderlyingType(typeof(TEnum)) == typeof(long);

        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.Number
                ? (TEnum)(Unsigned ? Enum.ToObject(typeof(TEnum), reader.GetUInt64()) : Enum.ToObject(typeof(TEnum), reader.GetInt64()))
                : Parse(reader.GetString());

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            if (Wide) writer.WriteStringValue(Text(value));
            else writer.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture));
        }

        public override void WriteAsPropertyName(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
            writer.WritePropertyName(Text(value));

        /// <summary>The value's digits, a ulong's past long's range included.</summary>
        private static string Text(TEnum value) => Unsigned
            ? Convert.ToUInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
            : Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

        public override TEnum ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            Parse(reader.GetString());

        // A number's text and a name both parse, as Enum.Parse reads them.
        private static TEnum Parse(string? text) => ParseOrRefuse<TEnum>(text);
    }

    /// <summary>An enum's value from its text, a name in either casing or a number, as
    /// <c>Enum.Parse</c> reads it, or a <see cref="JsonException"/> for text that names no member.</summary>
    private static TEnum ParseOrRefuse<TEnum>(string? text) where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(text, ignoreCase: true, out var value)
            ? value
            : throw new JsonException($"'{text}' is not a value of {typeof(TEnum).Name}.");

    private sealed class Int64StringConverter : JsonConverter<long>
    {
        public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String
                ? long.Parse(reader.GetString()!, CultureInfo.InvariantCulture)
                : reader.GetInt64();

        public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }

    private sealed class UInt64StringConverter : JsonConverter<ulong>
    {
        public override ulong Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String
                ? ulong.Parse(reader.GetString()!, CultureInfo.InvariantCulture)
                : reader.GetUInt64();

        public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }

    private sealed class DecimalStringConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String
                ? decimal.Parse(reader.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture)
                : reader.GetDecimal();

        // Round-trip ("R"-equivalent) form preserves all significant digits and the decimal's scale,
        // which the client base-10 Decimal restores exactly.
        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }
}
