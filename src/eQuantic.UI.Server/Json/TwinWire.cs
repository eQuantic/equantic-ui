using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// The wire of a value the browser rebuilds on the twin eqc wrote for its type: <see cref="EqJson.Options"/> less the members
/// that twin answers from a getter of its own (#2357). The browser never read them. A member that arrives where the twin
/// has a getter and no setter is dropped on arrival, so a grid's rows carried a total each of them computes.
/// <para>
/// eqc says which: <c>_equantic/derived-members.json</c> holds every twin it wrote, by its assembly and its type's metadata
/// name, with the members it derives, none for a twin that derives nothing. That one is listed too, since what it holds may
/// be a value with something to leave out, and only a listed type is one the browser rebuilds. A server with no such file
/// writes every member.
/// </para>
/// <para>
/// THE POSITION DECIDES, NOT THE TYPE. The browser rebuilds a value by the type its position declares: a <c>Row</c> in a
/// <c>List&lt;Row&gt;</c> field is rebuilt, and the same <c>Row</c> under <c>object</c> or in a package's type is read as the
/// JSON it arrived as, where a member left out is a member lost. Nor does this say what a plain class does with what it is
/// given. So the lean contract is entered by a declared type (<see cref="For"/>, <see cref="Held"/>) and left at the first
/// member that is not a value rebuilt on its twin, which is written by <see cref="EqJson.Options"/>, whatever it holds. A shape nobody thought of here is whole, never cut.
/// </para>
/// <para>
/// THE APP'S TYPES ALONE. What is written of a type of the SDK's own is <see cref="EqJson"/>'s to say, alike in every position,
/// and this is laid over its contract: a <c>Rect</c> in an app's record is no twin eqc listed, so it is written as anywhere.
/// </para>
/// </summary>
internal sealed class TwinWire
{
    /// <summary>The file's path in the web root, where eqc writes it beside the bundle.</summary>
    public const string Path = "_equantic/derived-members.json";

    /// <summary>How deep a type is read: one that holds itself with a longer argument each time has no end.</summary>
    private const int Deepest = 8;

    private static readonly TwinWire None = new(new Dictionary<(string, string), IReadOnlySet<string>>());

    private static readonly BundleFile<TwinWire> Written = new(Path, None, Parse);

    /// <summary>The dictionaries the browser holds as a class of its own, which is where it rebuilds a key and a value
    /// (<c>BoundaryShape.DictionaryName</c>, on eqc's side).</summary>
    private static readonly HashSet<Type> Dictionaries =
    [
        typeof(Dictionary<,>), typeof(IDictionary<,>), typeof(IReadOnlyDictionary<,>), typeof(SortedDictionary<,>), typeof(SortedList<,>),
    ];

    private readonly IReadOnlyDictionary<(string Assembly, string Type), IReadOnlySet<string>> _twins;
    private readonly ConcurrentDictionary<Type, Crossing> _crossings = new();
    private readonly JsonSerializerOptions _lean;

    private TwinWire(IReadOnlyDictionary<(string Assembly, string Type), IReadOnlySet<string>> twins)
    {
        _twins = twins;
        _lean = new JsonSerializerOptions(EqJson.Options)
        {
            // Over the resolver the wire has, whose modifiers may hide a member of the app's: with one of its own, the
            // lean contract sent it.
            TypeInfoResolver = (EqJson.Options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver()).WithAddedModifier(Trim),
        };
    }

    /// <summary>How a value of a type reaches the browser.</summary>
    private enum Crossing
    {
        /// <summary>Written alike by both contracts: a number, a text, a date, or a sequence of them.</summary>
        Alike,

        /// <summary>Rebuilt on its twin, so what the twin derives stays.</summary>
        Rebuilt,

        /// <summary>Read as the JSON it arrives as, or a shape this cannot say of: everything crosses.</summary>
        Whole,
    }

    /// <summary>The wire of the app whose web root is <paramref name="files"/>.</summary>
    public static TwinWire Of(IFileProvider? files) => Written.In(files);

    /// <summary>The options a value is written with where the browser revives a <paramref name="declared"/> and the server
    /// writes one, by the type it declares: a Server Action's result, a topic's payload.</summary>
    public JsonSerializerOptions For(Type declared) => CrossingOf(declared) == Crossing.Rebuilt ? _lean : EqJson.Options;

    /// <summary>
    /// <paramref name="value"/> as a page's state holds it in a member declared <paramref name="declared"/>: itself, or, where
    /// the browser rebuilds it, what writes it with what its twin derives left out. A page's state is written by the type
    /// each value is and rebuilt by the type its member declares, so a value that is not what the member says, a
    /// <c>Circle</c> held as a <c>Shape</c>, crosses whole: the twin the browser builds it on derives nothing of the circle's.
    /// </summary>
    public object Held(Type declared, object value) =>
        CrossingOf(declared) == Crossing.Rebuilt && HoldsTheSame(declared, value.GetType())
            ? new RebuiltValue(value, _lean)
            : value;

    /// <summary>What both contracts are told apart by, a type at a time: a listed type's derived members leave, and a
    /// member the browser does not rebuild is written by the wire as it is.</summary>
    private void Trim(JsonTypeInfo type)
    {
        // A nullable's own contract writes nothing: its value is written by the contract of the type it wraps.
        if (type.Kind != JsonTypeInfoKind.Object || Nullable.GetUnderlyingType(type.Type) is not null) return;
        var derived = CrossingOf(type.Type) == Crossing.Rebuilt ? _twins[Name(type.Type)] : null;
        foreach (var property in type.Properties)
        {
            if (property.Get is null) continue;
            var described = derived is not null && IsDescribed(property);
            if (described && derived!.Contains(((MemberInfo)property.AttributeProvider!).Name)) property.Get = null;
            else if (!described || CrossingOf(property.PropertyType) == Crossing.Whole)
                property.CustomConverter ??= (JsonConverter)Activator.CreateInstance(
                    typeof(WholeConverter<>).MakeGenericType(property.PropertyType))!;
        }
    }

    /// <summary>Whether the twin's map says how the browser reads <paramref name="property"/>: it says so of the public
    /// members, and nothing of one <c>[JsonInclude]</c> adds. Each has its twin's name already (<see cref="MemberNames"/>).</summary>
    private static bool IsDescribed(JsonPropertyInfo property) =>
        property.AttributeProvider is PropertyInfo { GetMethod.IsPublic: true } or FieldInfo { IsPublic: true };

    private Crossing CrossingOf(Type type) => _crossings.GetOrAdd(type, one => Decide(one, 0));

    private Crossing Decide(Type type, int depth)
    {
        if (depth > Deepest) return Crossing.Whole;
        if (Nullable.GetUnderlyingType(type) is { } underlying) return Decide(underlying, depth);
        if (IsScalar(type)) return Crossing.Alike;
        if (Entries(type) is var (key, value))
            return (Decide(key, depth + 1), Decide(value, depth + 1)) switch
            {
                (Crossing.Whole, _) or (_, Crossing.Whole) => Crossing.Whole,
                (Crossing.Alike, Crossing.Alike) => Crossing.Alike,
                _ => Crossing.Rebuilt,
            };
        // A tuple and a pair cross as the array of their items, each rebuilt by its own place's type.
        if (EqJson.Positions(type) is { } places)
        {
            var crossings = places.Select(place => Decide(place.Type, depth + 1)).ToList();
            return crossings.Contains(Crossing.Whole) ? Crossing.Whole
                : crossings.Contains(Crossing.Rebuilt) ? Crossing.Rebuilt : Crossing.Alike;
        }
        // A sequence before a twin, as eqc describes it: a record that enumerates crosses as the array of what it holds.
        if (IsSequence(type)) return Element(type) is { } element ? Decide(element, depth + 1) : Crossing.Whole;
        return IsRebuilt(type) ? Crossing.Rebuilt : Crossing.Whole;
    }

    /// <summary>A value the serializer writes as one token, by a converter that holds no other value.</summary>
    private static bool IsScalar(Type type) =>
        type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime)
        || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly) || type == typeof(TimeSpan)
        || type == typeof(Guid) || type == typeof(Uri);

    private static (Type Key, Type Value)? Entries(Type type) =>
        type.IsGenericType && Dictionaries.Contains(type.GetGenericTypeDefinition())
            ? (type.GetGenericArguments()[0], type.GetGenericArguments()[1])
            : null;

    private static bool IsSequence(Type type) => typeof(System.Collections.IEnumerable).IsAssignableFrom(type);

    /// <summary>What a sequence holds, where it holds one thing and the serializer writes it as an array of them: null for a
    /// rectangular array, and for a type that enumerates two.</summary>
    private static Type? Element(Type type)
    {
        if (type.IsArray) return type.GetArrayRank() == 1 ? type.GetElementType() : null;
        var elements = type.GetInterfaces().Append(type)
            .Where(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(face => face.GetGenericArguments()[0]).Distinct().ToList();
        return elements is [var element] && Contract(type)?.Kind == JsonTypeInfoKind.Enumerable ? element : null;
    }

    /// <summary>
    /// Whether the browser rebuilds a <paramref name="type"/> on its twin from what the serializer writes of it by its
    /// members alone. One that writes itself another way crosses whole: by a converter of its own or of a member's, by the
    /// type it is at run time (<c>[JsonDerivedType]</c>) or with its numbers as text. So does a constructed generic that
    /// comes back to itself, whose inner one eqc describes by the twin alone, which does not know what <c>T</c> is.
    /// </summary>
    private bool IsRebuilt(Type type) =>
        _twins.ContainsKey(Name(type))
        && Contract(type) is { Kind: JsonTypeInfoKind.Object, PolymorphismOptions: null, NumberHandling: null } contract
        && contract.Properties.All(property => property is { CustomConverter: null, NumberHandling: null, ObjectCreationHandling: null })
        && !ComesBack(type, []);

    /// <summary>Whether a constructed generic twin reaches itself through the members of such twins, on the path eqc's
    /// description of it takes (<c>HydrationSpec.Enter</c>).</summary>
    private bool ComesBack(Type type, IReadOnlyList<Type> path)
    {
        if (!type.IsGenericType || !_twins.ContainsKey(Name(type))) return false;
        if (path.Contains(type) || path.Count(one => one.GetGenericTypeDefinition() == type.GetGenericTypeDefinition()) >= Deepest) return true;
        var here = path.Append(type).ToList();
        return Contract(type)?.Properties.Any(property => Inside(property.PropertyType, 0).Any(held => ComesBack(held, here))) ?? true;
    }

    /// <summary>The types a member of this type holds a value of, through what wraps them.</summary>
    private static IEnumerable<Type> Inside(Type type, int depth)
    {
        if (depth > Deepest) return [];
        if (Nullable.GetUnderlyingType(type) is { } underlying) return Inside(underlying, depth);
        if (IsScalar(type)) return [];
        if (Entries(type) is var (key, value)) return Inside(key, depth + 1).Concat(Inside(value, depth + 1));
        if (EqJson.Positions(type) is { } places) return places.SelectMany(place => Inside(place.Type, depth + 1));
        if (IsSequence(type)) return Element(type) is { } element ? Inside(element, depth + 1) : [];
        return [type];
    }

    /// <summary>Whether a value of type <paramref name="held"/> holds what <paramref name="declared"/> says, type for type,
    /// whatever class holds it: a <c>List&lt;Row&gt;</c> in an <c>IReadOnlyList&lt;Row&gt;</c>, and no <c>List&lt;Circle&gt;</c>
    /// in an <c>IEnumerable&lt;Shape&gt;</c>.</summary>
    private bool HoldsTheSame(Type declared, Type held)
    {
        declared = Nullable.GetUnderlyingType(declared) ?? declared;
        held = Nullable.GetUnderlyingType(held) ?? held;
        if (declared == held) return true;
        if (CrossingOf(held) == Crossing.Whole) return false;
        if (Entries(declared) is var (key, value))
            return Entries(held) is var (heldKey, heldValue) && HoldsTheSame(key, heldKey) && HoldsTheSame(value, heldValue);
        return IsSequence(declared) && Entries(held) is null && IsSequence(held)
            && Element(declared) is { } element && Element(held) is { } heldElement && HoldsTheSame(element, heldElement);
    }

    /// <summary>What the serializer writes of a type under the wire as it is, or null for one it refuses, which then fails as
    /// it did.</summary>
    private static JsonTypeInfo? Contract(Type type)
    {
        // The state the options take on their first use, which asking for a contract does not bring them to.
        EqJson.Options.MakeReadOnly(populateMissingResolver: true);
        try
        {
            return EqJson.Options.GetTypeInfo(type);
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>What a type is listed by: its assembly's name and its definition's full name, as eqc writes them.</summary>
    private static (string Assembly, string Type) Name(Type type) =>
        (type.Assembly.GetName().Name ?? "", (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName ?? "");

    private static TwinWire Parse(JsonElement root)
    {
        var twins = new Dictionary<(string, string), IReadOnlySet<string>>();
        foreach (var assembly in root.EnumerateObject())
            foreach (var type in assembly.Value.EnumerateObject())
                twins[(assembly.Name, type.Name)] = type.Value.EnumerateArray().Select(member => member.GetString()!).ToHashSet(StringComparer.Ordinal);
        return new TwinWire(twins);
    }

    /// <summary>A member written by the wire as it is, its own members and what they hold included.</summary>
    private sealed class WholeConverter<T> : JsonConverter<T>
    {
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, EqJson.Options);

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("What a twin derives is left out of what the server writes, and nothing is read by it.");
    }

    /// <summary>A value of a page's state that the browser rebuilds, with the contract it is written by, whoever writes the
    /// state.</summary>
    [JsonConverter(typeof(RebuiltValueConverter))]
    private sealed record RebuiltValue(object Value, JsonSerializerOptions Contract);

    private sealed class RebuiltValueConverter : JsonConverter<RebuiltValue>
    {
        public override void Write(Utf8JsonWriter writer, RebuiltValue value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Value, value.Value.GetType(), value.Contract);

        public override RebuiltValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("A page's state is written by the server and never read back by it.");
    }
}
