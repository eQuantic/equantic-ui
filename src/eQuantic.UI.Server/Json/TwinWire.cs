using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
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
/// <c>List&lt;Row&gt;</c> field is rebuilt, and the same <c>Row</c> in a package's type is read as the JSON it arrived as, where a
/// member left out is a member lost. One that says nothing of what it holds, an <c>object</c>, is rebuilt by the type the server writes
/// beside the value (<see cref="HeldValueConverter"/>). Nor does this say what a plain class does with what it is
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
    private readonly ConditionalWeakTable<HeldNames, Contracts> _contracts = new();

    private TwinWire(IReadOnlyDictionary<(string Assembly, string Type), IReadOnlySet<string>> twins) => _twins = twins;

    /// <summary>
    /// The two contracts a component's values are written by, which differ in what a held value may be named
    /// (<see cref="HeldValueConverter"/>): every member, or less what its twin derives.
    /// </summary>
    private sealed class Contracts
    {
        private readonly ConcurrentDictionary<(Type Open, Type Closed), JsonSerializerOptions> _erased = new();

        public JsonSerializerOptions Whole { get; }

        public JsonSerializerOptions Lean { get; }

        public HeldValueConverter Held { get; }

        public Contracts(TwinWire wire, HeldNames names)
        {
            // Over the resolver the wire has, whose modifiers may hide a member of the app's: with one of its own, the
            // lean contract sent it.
            var resolver = EqJson.Options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver();
            Held = new HeldValueConverter(names, type => wire.CrossingOf(type) == Crossing.Rebuilt ? Lean! : Whole!);
            Whole = new JsonSerializerOptions(EqJson.Options) { TypeInfoResolver = resolver.WithAddedModifier(LeaveUndescribed) };
            Whole.Converters.Insert(0, Held);
            Whole.Converters.Insert(0, new UndescribedConverter());
            Lean = new JsonSerializerOptions(Whole)
            {
                TypeInfoResolver = resolver.WithAddedModifier(LeaveUndescribed).WithAddedModifier(type => wire.Trim(type, Whole)),
            };
        }

        /// <summary>The whole contract of a <paramref name="closed"/> that a generic component declares as <paramref name="open"/>: what
        /// its members declare as a type parameter is a held value there too, the <c>Item</c> of a <c>PageOf&lt;T&gt;</c>.</summary>
        public JsonSerializerOptions Erased(Type open, Type closed) => _erased.GetOrAdd((open, closed), one => new JsonSerializerOptions(Whole)
        {
            TypeInfoResolver = Whole.TypeInfoResolver!.WithAddedModifier(type =>
            {
                if (type.Type != one.Closed || type.Kind != JsonTypeInfoKind.Object) return;
                foreach (var property in type.Properties)
                    if (property is { Get: not null, CustomConverter: null, AttributeProvider: MemberInfo member } && OpenTypeOf(member, one.Open) is { } held)
                        property.CustomConverter = (JsonConverter)Activator.CreateInstance(typeof(ErasedConverter<>).MakeGenericType(property.PropertyType), held, this)!;
            }),
        });
    }

    private Contracts By(HeldNames? names) => _contracts.GetValue(names ?? HeldNames.None, named => new Contracts(this, named));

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
    /// writes one, by the type it declares: a Server Action's result, a topic's payload, a record of a theme's.</summary>
    /// <param name="declared">The type it is declared as.</param>
    /// <param name="names">The types the reader's code can build where a value is held as an <c>object</c>: .NET's own scalars alone
    /// where no component is known to read it.</param>
    public JsonSerializerOptions For(Type declared, HeldNames? names = null) => CrossingOf(declared) switch
    {
        Crossing.Alike => EqJson.Options,
        Crossing.Rebuilt => By(names).Lean,
        _ => By(names).Whole,
    };

    /// <summary>Writes what a Server Action answered, as <paramref name="declared"/>.</summary>
    /// <param name="writer">Where it goes.</param>
    /// <param name="answer">The answer.</param>
    /// <param name="declared">The type the action says it answers.</param>
    /// <param name="names">The types the code of the action's component can build.</param>
    /// <param name="open">The type the definition of a generic component says, where that names a type parameter of its own.</param>
    public void Answer(Utf8JsonWriter writer, object answer, Type declared, HeldNames names, Type? open)
    {
        if (open is not null) Erased(writer, answer, open, declared, By(names));
        else JsonSerializer.Serialize(writer, answer, declared, For(declared, names));
    }

    /// <summary>
    /// <paramref name="value"/> as a page's state holds it in a member declared <paramref name="declared"/>: itself, or, where
    /// the browser rebuilds it, what writes it with what its twin derives left out. A page's state is written by the type
    /// each value is and rebuilt by the type its member declares, so a value that is not what the member says, a
    /// <c>Circle</c> held as a <c>Shape</c>, crosses whole: the twin the browser builds it on derives nothing of the circle's.
    /// <para>
    /// One held as an <c>object</c>, itself or in a list, a dictionary or a tuple of them, is written by what the member declares:
    /// a <c>List&lt;Row&gt;</c> in an <c>IEnumerable&lt;object&gt;</c> is read there as objects, each with what it is beside it.
    /// </para>
    /// </summary>
    /// <param name="declared">The type the member is declared as.</param>
    /// <param name="value">What it holds.</param>
    /// <param name="names">The types the component's code can build where a value is held as an <c>object</c>.</param>
    /// <param name="open">The type its definition declares it as, where that names a type parameter of its own.</param>
    public object Held(Type declared, object value, HeldNames names, Type? open = null)
    {
        if (open is not null) return Erased(value, open, declared, names);
        if (CrossingOf(declared) == Crossing.Alike) return value;
        var contracts = By(names);
        var type = WrittenAs(declared, value);
        return By(type, value, CrossingOf(declared) == Crossing.Rebuilt && HoldsTheSame(declared, type) ? contracts.Lean : contracts.Whole);
    }

    /// <summary><paramref name="value"/> as a page's state holds it where the browser reads it out of a server value's projection:
    /// every member of it, which a projection describes with no twin (<see cref="Rendering.HydrationProjection"/>).</summary>
    /// <param name="declared">The type the member read is declared as.</param>
    /// <param name="value">What it holds.</param>
    /// <param name="names">The types the component's code can build where a value is held as an <c>object</c>.</param>
    /// <param name="open">The type the member's definition says, where that names a type parameter of the component's.</param>
    public object Read(Type declared, object value, HeldNames names, Type? open = null) =>
        open is not null ? Erased(value, open, declared, names)
        : CrossingOf(declared) == Crossing.Alike ? value : By(WrittenAs(declared, value), value, By(names).Whole);

    private static WrittenValue By(Type type, object value, JsonSerializerOptions contract) =>
        new((writer, held) => JsonSerializer.Serialize(writer, held, type, contract), value);

    /// <summary>The type a value is written as: its own, or the declared one where that says nothing of what it holds.</summary>
    private static Type WrittenAs(Type declared, object value) => SaysNothing(declared, 0) ? declared : value.GetType();

    /// <summary>Whether a value of this type is, or holds in a list, a dictionary or a tuple, one its type says nothing of.</summary>
    private static bool SaysNothing(Type type, int depth)
    {
        if (depth > Deepest) return false;
        if (HeldPositions.Holds(Definition(type).FullName)) return true;
        if (IsScalar(type)) return false;
        if (Entries(type) is var (key, value)) return SaysNothing(key, depth + 1) || SaysNothing(value, depth + 1);
        if (EqJson.Positions(type) is { } places) return places.Any(place => SaysNothing(place.Type, depth + 1));
        return IsSequence(type) && (HoldsObjects(type) || Element(type) is { } element && SaysNothing(element, depth + 1));
    }

    private static Type Definition(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;

    /// <summary>Whether a type enumerates and says nothing of what: an <c>IEnumerable</c>, an <c>ArrayList</c>.</summary>
    private static bool HoldsObjects(Type type) => IsSequence(type) && !typeof(System.Collections.IDictionary).IsAssignableFrom(type)
        && !type.GetInterfaces().Append(type).Any(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IEnumerable<>));

    /// <summary>A value of a page's state is written as the type it is, which may show more than the one declared.</summary>
    private WrittenValue Erased(object value, Type open, Type declared, HeldNames names)
    {
        var closed = open.IsGenericParameter || Entries(open) is not null || EqJson.Positions(open) is not null || IsSequence(open)
            || Nullable.GetUnderlyingType(open) is not null ? declared : value.GetType();
        return new((writer, held) => Erased(writer, held, open, closed, By(names)), value);
    }

    /// <summary>
    /// A value of a generic component's, by the type its definition declares: a <c>T</c> is a held value wherever a list, a
    /// dictionary, a tuple or a member of an object holds it.
    /// </summary>
    private static void Erased(Utf8JsonWriter writer, object? value, Type open, Type closed, Contracts contracts)
    {
        if (value is null)
        {
            writer.WriteNullValue();
        }
        else if (open.IsGenericParameter || Nullable.GetUnderlyingType(open) is { IsGenericParameter: true })
        {
            contracts.Held.Write(writer, value, isErased: true);
        }
        else if (!open.ContainsGenericParameters)
        {
            JsonSerializer.Serialize(writer, value, closed, contracts.Whole);
        }
        else if (Entries(open) is not null && Entries(closed) is not null || EqJson.Positions(open) is not null)
        {
            var isDictionary = Entries(open) is not null;
            writer.WriteStartArray();
            foreach (var part in isDictionary ? ((System.Collections.IEnumerable)value).Cast<object>() : [value])
            {
                if (isDictionary) writer.WriteStartArray();
                var (opens, closes) = isDictionary ? (open.GetGenericArguments(), closed.GetGenericArguments())
                    : ([.. EqJson.Positions(open)!.Select(place => place.Type)], [.. EqJson.Positions(closed)!.Select(place => place.Type)]);
                foreach (var (held, at) in EqJson.PlacedIn(part).Select((held, at) => (held, at)))
                    Erased(writer, held, opens[at], closes[at], contracts);
                if (isDictionary) writer.WriteEndArray();
            }
            writer.WriteEndArray();
        }
        else if (IsSequence(open) && Element(closed) is { } element && OpenElement(open) is { } openElement)
        {
            writer.WriteStartArray();
            foreach (var item in (System.Collections.IEnumerable)value) Erased(writer, item, openElement, element, contracts);
            writer.WriteEndArray();
        }
        else
        {
            JsonSerializer.Serialize(writer, value, closed, contracts.Erased(Nullable.GetUnderlyingType(open) ?? open, Nullable.GetUnderlyingType(closed) ?? closed));
        }
    }

    /// <summary>
    /// The type <paramref name="open"/> declares <paramref name="member"/> as, a member of a type that closes it, where that names a
    /// type parameter, and null where it names none. One <paramref name="open"/> does not declare, a member a class adds to it, is
    /// asked of the definition of the class that does.
    /// </summary>
    internal static Type? OpenTypeOf(MemberInfo member, Type open)
    {
        const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        IEnumerable<Type> chain = open.IsInterface ? open.GetInterfaces().Prepend(open)
            : open.IsGenericParameter ? open.GetGenericParameterConstraints().SelectMany(Chain) : Chain(open);
        var declared = chain.SelectMany(type => type.GetMember(member.Name, MemberTypes.Property | MemberTypes.Field, own)).FirstOrDefault()
            ?? (member.DeclaringType is { IsGenericType: true } closed ? closed.GetGenericTypeDefinition().GetMemberWithSameMetadataDefinitionAs(member) : null);
        var type = declared switch { PropertyInfo property => property.PropertyType, FieldInfo field => field.FieldType, _ => null };
        return type is { ContainsGenericParameters: true } ? type : null;

        static IEnumerable<Type> Chain(Type of)
        {
            for (var type = of; type is not null; type = type.BaseType) yield return type;
            foreach (var face in of.IsInterface ? of.GetInterfaces() : []) yield return face;
        }
    }

    private static Type? OpenElement(Type open) => open.IsArray
        ? open.GetArrayRank() == 1 ? open.GetElementType() : null
        : open.GetInterfaces().Append(open).FirstOrDefault(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];

    /// <summary>
    /// What eqc says nothing of is the data it always was: the members of one of .NET's own types, and one <c>[JsonInclude]</c> adds.
    /// Each reader of a held value is told of it, and one that is not told would show what stands beside the value.
    /// <para>
    /// So is what a converter of the app's writes of a member, where a <c>[JsonConverter]</c> on it says so to eqc too. One given to the
    /// options in code is seen by the server alone: the browser would look in what it wrote for the types of the values, and find
    /// whatever a visitor typed.
    /// </para>
    /// </summary>
    private static void LeaveUndescribed(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object || Nullable.GetUnderlyingType(type.Type) is not null || IsAnonymous(type.Type)) return;
        foreach (var property in type.Properties)
        {
            if (property.Get is not { } read) continue;
            if (IsOfThePlatform(type.Type) || !IsDescribed(property)) property.CustomConverter ??= WholeOf(property.PropertyType, EqJson.Options);
            else if (property.CustomConverter is not null && SaysNothing(property.PropertyType, 0)
                && property.AttributeProvider?.IsDefined(typeof(JsonConverterAttribute), inherit: true) != true)
                property.Get = value => read(value) is null ? null : throw new InvalidOperationException(
                    $"{type.Type}.{((MemberInfo)property.AttributeProvider!).Name} holds a value its type says nothing of, and a converter given to "
                    + "the JSON options in code writes it, which the build does not see. Put a [JsonConverter] on the member.");
        }
    }

    private static bool IsAnonymous(Type type) => type.Namespace is null && type.Name.Contains("AnonymousType", StringComparison.Ordinal);

    private static bool IsOfThePlatform(Type type) =>
        type.Namespace is { } space && (space is "System" or "Microsoft" || space.StartsWith("System.", StringComparison.Ordinal)
            || space.StartsWith("Microsoft.", StringComparison.Ordinal));

    private static JsonConverter WholeOf(Type type, JsonSerializerOptions contract) =>
        (JsonConverter)Activator.CreateInstance(typeof(WholeConverter<>).MakeGenericType(type), contract)!;

    /// <summary>A dictionary the browser has no class for is read as the data it is (<see cref="Dictionaries"/>), and so is what it
    /// holds.</summary>
    private sealed class UndescribedConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => IsADictionary(typeToConvert) && Entries(typeToConvert) is null;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            WholeOf(typeToConvert, EqJson.Options);

        private static bool IsADictionary(Type type) => typeof(System.Collections.IDictionary).IsAssignableFrom(type)
            || type.GetInterfaces().Append(type).Any(face => face.IsGenericType
                && face.GetGenericTypeDefinition() is var definition && (definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>)));
    }

    /// <summary>What both contracts are told apart by, a type at a time: a listed type's derived members leave, and a
    /// member the browser does not rebuild is written by the wire as it is.</summary>
    private void Trim(JsonTypeInfo type, JsonSerializerOptions whole)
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
                property.CustomConverter ??= WholeOf(property.PropertyType, whole);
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
    internal static JsonTypeInfo? Contract(Type type)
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

    /// <summary>A member written by a contract that leaves nothing out, its own members and what they hold included.</summary>
    private sealed class WholeConverter<T>(JsonSerializerOptions contract) : JsonConverter<T>
    {
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, contract);

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("What a twin derives is left out of what the server writes, and nothing is read by it.");
    }

    /// <summary>A member of an object a generic component holds, whose definition declares it as <paramref name="open"/>.</summary>
    private sealed class ErasedConverter<T>(Type open, Contracts contracts) : JsonConverter<T>
    {
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => Erased(writer, value, open, typeof(T), contracts);

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("What a generic component holds goes from the server to the browser alone, and is never read here.");
    }

    /// <summary>A value of a page's state, with what writes it, whoever writes the state.</summary>
    [JsonConverter(typeof(WrittenValueConverter))]
    private sealed record WrittenValue(Action<Utf8JsonWriter, object> Write, object Value);

    private sealed class WrittenValueConverter : JsonConverter<WrittenValue>
    {
        public override void Write(Utf8JsonWriter writer, WrittenValue value, JsonSerializerOptions options) => value.Write(writer, value.Value);

        public override WrittenValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("A page's state is written by the server and never read back by it.");
    }
}
