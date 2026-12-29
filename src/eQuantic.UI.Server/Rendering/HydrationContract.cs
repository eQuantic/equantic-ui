using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Rendering;

/// <summary>
/// What one component type carries from its server render to the browser, read from the hydration
/// manifest the source generator wrote into the component's own assembly, and from what eqc wrote beside the bundle
/// of the members a base of another project declares (<see cref="BundleHydration"/>, #2958).
/// <para>
/// It replaces a guess. The server walked a component's fields and named each one after the field the
/// C# compiler synthesized, while eqc named the twin's members by its own rule, so an auto-property
/// crossed as <c>Downloads</c> into a twin that declares <c>downloads</c>, and so did a public field
/// spelled in Pascal case. The manifest says which members cross, and every value goes out under the
/// twin's name for it (<see cref="TwinName"/>, the rule eqc and the generator share).
/// </para>
/// <para>
/// Each entry is resolved once per type to a reader. A property is read through its getter, so no
/// synthesized name is guessed; a captured primary-constructor parameter is read from the field the
/// compiler synthesizes for it, the one convention this side keeps.
/// </para>
/// </summary>
internal sealed class HydrationContract
{
    private const BindingFlags Declared =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>What the generator marks an assembly it read with (<c>eQuantic.UI.ManifestMark</c>).</summary>
    private const string ManifestMark = "eQuantic.HydrationManifest";

    /// <summary>What every assembly of the SDK's says its surface with. A base of one keeps nothing the app loads.</summary>
    private const string SurfaceMark = "eQuantic.Surface";

    private static readonly ConcurrentDictionary<Assembly, ILookup<string, HydratedMemberAttribute>> Manifests = new();
    private static readonly ConcurrentDictionary<Type, HydrationContract?> Contracts = new();
    private static readonly ConcurrentDictionary<Type, bool> Whole = new();

    private HydrationContract(IReadOnlyList<HydratedValue> values, IReadOnlyList<string> unresolved, Type? undescribed)
    {
        Values = values;
        Unresolved = unresolved;
        Undescribed = undescribed;
    }

    /// <summary>The values that cross, each under the twin's name for it.</summary>
    public IReadOnlyList<HydratedValue> Values { get; }

    /// <summary>Whether one of them is a server value crossing as its projection.</summary>
    public bool HasProjection => Values.Any(value => value.Projection is not null);

    /// <summary>
    /// Entries the type no longer declares as the manifest says, which only a manifest out of step with
    /// the assembly that carries it can produce. They are left out and reported.
    /// </summary>
    public IReadOnlyList<string> Unresolved { get; }

    /// <summary>
    /// The base another project declares, holding state of its own, of which the bundle says nothing for this component; null
    /// when there is none. Only a bundle that is not in the web root, or is another build's, leaves one.
    /// </summary>
    public Type? Undescribed { get; }

    /// <summary>
    /// The contract of <paramref name="component"/>, or <c>null</c> when nothing describes it,
    /// in which case it carries no state.
    /// </summary>
    /// <param name="component">The type of component.</param>
    /// <param name="bundle">What the app's bundle says, asked only of a component whose assembly does not say all of it.</param>
    public static HydrationContract? For(Type component, BundleHydration bundle) =>
        Whole.GetOrAdd(component, IsDescribedByItsAssembly)
            ? Contracts.GetOrAdd(component, static type => Resolve(type, null))
            : bundle.Contracts.GetOrAdd(component, static (type, read) => Resolve(type, read), bundle);

    /// <summary>Whether the manifest of the component's assembly says all it carries: the generator read it, and every base
    /// the component stands on is the assembly's own or the vocabulary's.</summary>
    private static bool IsDescribedByItsAssembly(Type component) =>
        Says(component.Assembly, ManifestMark) && !BasesElsewhere(component).Any();

    /// <summary>The bases that another assembly declares, but the vocabulary's own.</summary>
    private static IEnumerable<Type> BasesElsewhere(Type component)
    {
        for (var type = component.BaseType; type is not null && type != typeof(object); type = type.BaseType)
            if (type.Assembly != component.Assembly && type.Assembly != typeof(UiComponent).Assembly && type.Assembly != typeof(Web.HtmlElement).Assembly)
                yield return type;
    }

    private static bool Says(Assembly assembly, string key) =>
        assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(entry => entry.Key == key);

    private static HydrationContract? Resolve(Type component, BundleHydration? bundle)
    {
        // The manifest names a type by its definition's metadata name, which describes every closing of
        // a generic one.
        var key = Definition(component).FullName;
        var manifest = Manifests.GetOrAdd(component.Assembly, assembly =>
            assembly.GetCustomAttributes<HydratedMemberAttribute>().ToLookup(entry => entry.Component, StringComparer.Ordinal));
        var described = bundle?.MembersOf(Definition(component));
        // Both can name one member: a library's property that holds a server value, of which the assembly knows what the page
        // reads and the bundle what the library's own code reads too. The bundle's is the whole of it.
        var said = manifest[key ?? ""].Where(entry => described?.Any(member =>
            member.DeclaringType == entry.DeclaringType && member.Member == entry.Member) != true);
        var undescribed = bundle is not null && described is null
            ? BasesElsewhere(component).FirstOrDefault(type => !Says(type.Assembly, SurfaceMark) && type.GetFields(Declared).Length > 0)
            : null;
        if (key is null || !manifest.Contains(key) && described is null && undescribed is null) return null;

        var values = new List<HydratedValue>();
        var unresolved = new List<string>();
        foreach (var entry in said.Concat(described ?? []))
        {
            if (Reader(component, entry) is var (read, declared) && read is not null)
                values.Add(new HydratedValue(NameOf(component, entry), read, entry.Projection, declared!,
                    Open: Reader(Definition(component), entry).Declared is { ContainsGenericParameters: true } open ? open : null));
            else
                unresolved.Add($"{entry.DeclaringType}.{entry.Member} ({entry.Kind})");
        }

        return new HydrationContract(values, unresolved, undescribed);
    }

    /// <summary>
    /// The name a value crosses under: the twin's name for the member, or for a property that keeps its
    /// store through <c>field</c>, the slot the twin keeps that store in, which an override has of its own,
    /// as a captured parameter has where a base has a member of its name.
    /// </summary>
    private static string NameOf(Type component, HydratedMemberAttribute entry)
    {
        if (entry.Kind is not (HydratedMemberKind.BackingField or HydratedMemberKind.CapturedParameter)) return TwinName.Of(entry.Member);
        var declaring = Declaring(component, entry.DeclaringType);
        if (entry.Kind == HydratedMemberKind.CapturedParameter)
            return TwinName.HeldSlot(entry.Member,
                declaring is not null && !typeof(Web.HtmlElement).IsAssignableFrom(declaring) && Inherits(declaring, TwinName.Of(entry.Member))
                    ? TwinName.OfType(declaring)
                    : null);
        var property = declaring?.GetProperty(entry.Member, Declared);
        var accessor = property?.GetMethod ?? property?.SetMethod;
        return TwinName.BackingSlot(entry.Member, accessor is not null && Overrides(accessor) ? TwinName.OfType(declaring!) : null);
    }

    /// <summary>
    /// Whether an accessor is an override's, as C# declared it. One whose type is narrower than the property's it
    /// overrides (a covariant return) takes a slot of its own in the CLR, so its base definition is itself, and the
    /// C# compiler marks it for the runtime to join the two.
    /// </summary>
    private static bool Overrides(MethodInfo accessor) =>
        accessor.GetBaseDefinition() != accessor || accessor.IsDefined(typeof(PreserveBaseOverridesAttribute), inherit: false);

    /// <summary>
    /// Whether a base of <paramref name="type"/> has an instance member of the twin name <paramref name="name"/>, as
    /// eqc asks it (<c>HeldParameterExtensions</c>): a field, a property, an event, a method, an indexer by the methods
    /// its twin carries, or a parameter the base captured. eqc reads a base the runtime provides from its assembly, where
    /// a private or an internal member is not read, so none of theirs counts here either.
    /// </summary>
    private static bool Inherits(Type type, string name)
    {
        for (var holder = type.BaseType; holder is not null && holder != typeof(object); holder = holder.BaseType)
        {
            var all = !RuntimeAssemblyNames.All.Contains(holder.Assembly.GetName().Name);
            if (holder.GetFields(Declared).Any(field => (all || !(field.IsPrivate || field.IsAssembly)) && Is(Captured(field.Name) ?? field.Name))
                || holder.GetProperties(Declared).Any(property => property.GetAccessors(nonPublic: true).Any(Read)
                    && (property.GetIndexParameters().Length > 0 ? name is "item" or "setItem" : Is(property.Name)))
                || holder.GetEvents(Declared).Any(raised => raised.AddMethod is { } add && Read(add) && Is(raised.Name))
                || holder.GetMethods(Declared).Any(method => !method.IsSpecialName && Read(method) && Is(method.Name)))
                return true;

            bool Read(MethodInfo method) => all || method.IsVirtual || !(method.IsPrivate || method.IsAssembly);
        }
        return false;

        bool Is(string member) => TwinName.Of(member) == name;
        static string? Captured(string field) => field.StartsWith('<') && field.EndsWith(">P", StringComparison.Ordinal) ? field[1..^2] : null;
    }

    /// <summary>How to read an entry off the live component, and the type the member is declared as.</summary>
    private static (Func<object, object?>? Read, Type? Declared) Reader(Type component, HydratedMemberAttribute entry)
    {
        if (Declaring(component, entry.DeclaringType) is not { } declaring) return (null, null);
        var field = entry.Kind switch
        {
            HydratedMemberKind.Property => null,
            // THE C# COMPILER'S NAMES for the storage it synthesizes: a captured primary-constructor
            // parameter's, and the store of a property whose accessors use `field`. They are the names the
            // server keeps, each pinned by a test over what the compiler built, so a compiler that names
            // them differently fails there rather than here.
            HydratedMemberKind.CapturedParameter => declaring.GetField($"<{entry.Member}>P", Declared),
            HydratedMemberKind.BackingField => declaring.GetField($"<{entry.Member}>k__BackingField", Declared),
            _ => declaring.GetField(entry.Member, Declared),
        };
        if (field is not null) return (field.GetValue, field.FieldType);
        return entry.Kind == HydratedMemberKind.Property
            && declaring.GetProperty(entry.Member, Declared) is { CanRead: true } property
            ? (property.GetValue, property.PropertyType)
            : (null, null);
    }

    /// <summary>The type on the component's chain the manifest names, closed as the component closes it.</summary>
    private static Type? Declaring(Type component, string declared)
    {
        for (var type = component; type is not null; type = type.BaseType)
            if (string.Equals(Definition(type).FullName, declared, StringComparison.Ordinal))
                return type;
        return null;
    }

    private static Type Definition(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;
}
