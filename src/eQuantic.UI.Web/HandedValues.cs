using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What a component was handed by its parent: its type, its key and its arguments, each told by what it holds
/// (<see cref="ContentText"/>). It is what says whose the server's data is once a page changes
/// (<see cref="LoadedData"/>).
/// <para>
/// eqc reads which members those are from the component's source (<c>HandedMembers</c>) and writes them on its
/// twin. A test's component is an object, and its source is not there, so they are read off its type: a captured
/// parameter, what other code can set, and a private field where a constructor takes something, since it may be
/// made from it. A private field no constructor can have filled is the component's own: every one of a type whose
/// constructors take nothing, a time or a <see cref="Guid"/> none of them takes, and an object only its instance
/// tells (a focus node) that none of them takes. What the type cannot say is a private field that starts from a
/// number drawn at random beside a constructor that takes one: it counts as handed.
/// </para>
/// <para>
/// A delegate is left out, since a parent makes a new one on every build, and so is a service a constructor
/// takes: an interface that is not .NET's own, as in <c>CapabilityRule</c>.
/// </para>
/// </summary>
internal sealed class HandedValues
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<HandedField>> Known = new();

    private readonly Type _type;
    private readonly string? _key;
    private readonly Dictionary<FieldInfo, object?> _values = [];

    private HandedValues(UiComponent component)
    {
        _type = component.GetType();
        _key = component.Key;
        foreach (var candidate in Known.GetOrAdd(_type, FieldsOf))
        {
            var held = candidate.Field.GetValue(component);
            var told = IsDependency(candidate.Field.FieldType) ? held : ContentText.Of(held);
            if (candidate is { IsSettable: false, IsCaptured: false, TakesOne: false } && held is not null && told is not string) continue;
            _values.Add(candidate.Field, told);
        }
    }

    /// <summary>What <paramref name="component"/> was handed, read before anything lands on it.</summary>
    public static HandedValues Of(UiComponent component) => new(component);

    /// <summary>Whether <paramref name="other"/> is a component of the same type, handed the same key and the same
    /// arguments, but for the fields in <paramref name="own"/>.</summary>
    public bool IsSame(HandedValues other, IReadOnlySet<FieldInfo> own) =>
        _type == other._type && _key == other._key && _values.Keys.All(field => own.Contains(field) || IsSame(other, field));

    /// <summary>Whether <paramref name="field"/> is no argument, or is the one <paramref name="other"/> was handed.</summary>
    public bool IsSame(HandedValues other, FieldInfo field) =>
        !_values.TryGetValue(field, out var here) || (other._values.TryGetValue(field, out var there) && Equals(here, there));

    /// <summary>An interface from anywhere but .NET is a service, and the data a component takes arrives in .NET's.</summary>
    public static bool IsDependency(Type type) =>
        type.IsInterface && type.Namespace?.StartsWith("System", StringComparison.Ordinal) != true;

    /// <summary>The fields of <paramref name="type"/> its parent may fill, whatever each one holds.</summary>
    private static IReadOnlyList<HandedField> FieldsOf(Type type)
    {
        var fields = ComponentExpansionScope.FieldsOf(type)
            .Where(field => !typeof(Delegate).IsAssignableFrom(field.FieldType)).ToList();
        var taken = fields.Select(field => field.DeclaringType!).Append(type).Distinct()
            .SelectMany(declaring => declaring.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .ToList();
        return fields.Select(Describe).Where(MayBeHanded).ToList();

        HandedField Describe(FieldInfo field) => new(
            field,
            IsSettable(field),
            field.Name is ['<', .., '>', 'P'] && field.IsDefined(typeof(CompilerGeneratedAttribute)),
            IsTime(field.FieldType),
            taken.Any(parameter => field.FieldType.IsAssignableFrom(Bare(parameter)) || Bare(parameter) == Bare(field.FieldType)));

        bool MayBeHanded(HandedField field) => field.IsSettable
            || (!IsDependency(field.Field.FieldType) && (field.IsCaptured || (taken.Count > 0 && (!field.IsTime || field.TakesOne))));
    }

    /// <summary>Whether a field starts anew on every build where nothing hands it a value: what a clock or a new
    /// <see cref="Guid"/> gives.</summary>
    public static bool IsTime(Type type) => Bare(type) is var bare
        && (bare == typeof(DateTime) || bare == typeof(DateTimeOffset) || bare == typeof(DateOnly)
            || bare == typeof(TimeOnly) || bare == typeof(TimeSpan) || bare == typeof(Guid));

    /// <summary>Whether code outside the component can set <paramref name="field"/>, in an initializer included.</summary>
    public static bool IsSettable(FieldInfo field)
    {
        // The C# compiler's name for a property's store.
        const string store = ">k__BackingField";
        if (!field.Name.EndsWith(store, StringComparison.Ordinal))
            return !field.IsInitOnly && (field.IsPublic || field.IsAssembly || field.IsFamilyOrAssembly);
        return field.DeclaringType!.GetProperty(field.Name[1..^store.Length],
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            ?.SetMethod is { } setter && (setter.IsPublic || setter.IsAssembly || setter.IsFamilyOrAssembly);
    }

    private static Type Bare(Type type) => Nullable.GetUnderlyingType(type) ?? type;
}
