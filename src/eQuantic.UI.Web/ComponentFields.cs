using System.Collections.Concurrent;
using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What a type of component is to the data a page loaded: the fields that cross from the server to the browser, and the
/// ones its parent fills. Both are read from the hydration manifest, where the build wrote them from the component's
/// source (<see cref="HydratedMemberAttribute"/>, <see cref="HandedMemberAttribute"/>): the browser's twin is written by
/// the same rules, so a test and a browser know a component by the same members.
/// <para>
/// A component of an assembly the SDK's generator does not run in, a stand-in declared in a test project, has no
/// manifest, and all it holds crosses then, but a delegate and a service. One the generator read, which the assembly
/// says, and named nothing of has nothing that crosses. What a base from another project declares is described by none
/// either: the build says it beside the app's bundle (#2958), which a component test does not read, and it crosses by the
/// same measure. What no manifest describes counts as handed, as eqc counts what it cannot read: what a parent hands wins
/// over what was loaded, never the reverse. One exception is certain: an object that only its instance tells, a focus
/// node, that no code outside can set and no constructor takes, was made by the component.
/// </para>
/// </summary>
internal sealed class ComponentFields
{
    private const BindingFlags Declared =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly ConcurrentDictionary<Type, ComponentFields> Known = new();
    private static readonly ConcurrentDictionary<Assembly, (Members Crossing, Members Handed, bool IsWritten)> Manifests = new();

    private readonly HashSet<FieldInfo> _crossing;
    /// <summary>The fields no manifest describes.</summary>
    private readonly HashSet<FieldInfo> _undescribed;
    /// <summary>What the constructors take, which says what may be made of it where no manifest does.</summary>
    private readonly IReadOnlyList<Type> _taken;

    private ComponentFields(
        IReadOnlyList<FieldInfo> crossing, IReadOnlyList<FieldInfo> handed, HashSet<FieldInfo> undescribed, IReadOnlyList<Type> taken)
    {
        Crossing = crossing;
        Handed = handed;
        _crossing = [.. crossing];
        _undescribed = undescribed;
        _taken = taken;
    }

    /// <summary>The fields whose values the server sends to the browser.</summary>
    public IReadOnlyList<FieldInfo> Crossing { get; }

    /// <summary>The fields the component's parent fills.</summary>
    public IReadOnlyList<FieldInfo> Handed { get; }

    /// <summary>The fields of <paramref name="component"/>, a type of component.</summary>
    public static ComponentFields Of(Type component) => Known.GetOrAdd(component, Read);

    /// <summary>Whether <paramref name="field"/> is one of <see cref="Crossing"/>.</summary>
    public bool Crosses(FieldInfo field) => _crossing.Contains(field);

    /// <summary>Whether <paramref name="held"/>, which only its instance tells, is an object the component made for
    /// itself, where no manifest says it.</summary>
    public bool IsMadeInside(FieldInfo field, object? held) =>
        held is not null && _undescribed.Contains(field)
        && !IsSettable(field) && !_taken.Any(parameter => parameter.IsInstanceOfType(held));

    private static ComponentFields Read(Type component)
    {
        var fields = ComponentExpansionScope.FieldsOf(component)
            .Where(field => !typeof(Delegate).IsAssignableFrom(field.FieldType)).ToList();
        var manifest = Manifests.GetOrAdd(component.Assembly, static assembly => (
            new Members(assembly.GetCustomAttributes<HydratedMemberAttribute>().Select(entry => (entry.Component, entry.DeclaringType, entry.Member))),
            new Members(assembly.GetCustomAttributes<HandedMemberAttribute>().Select(entry => (entry.Component, entry.DeclaringType, entry.Member))),
            assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(entry => entry.Key == "eQuantic.HydrationManifest")));
        var isDescribed = manifest.IsWritten || manifest.Crossing.Describes(component);
        var undescribed = fields.Where(field => !isDescribed || field.DeclaringType!.Assembly != component.Assembly).ToHashSet();
        var taken = ConstructorsOf(component).SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType).Distinct().ToList();
        // A library's property a page keeps a server value in is named by the page's own manifest too, with what the page reads.
        return new(
            [.. manifest.Crossing.Among(fields, component).Union(undescribed.Where(field => !IsCapability(field.FieldType)))],
            [.. manifest.Handed.Among(fields, component).Union(undescribed.Where(field => !IsCapability(field.FieldType) || IsSettable(field)))],
            undescribed, taken);
    }

    /// <summary>An interface from anywhere but .NET is behaviour, which no payload carries, and the data a component takes
    /// arrives in .NET's. A member of one that a parent can set is handed all the same (<c>CapabilityRule</c>,
    /// <c>HandedMembers</c>).</summary>
    private static bool IsCapability(Type type) => type.IsInterface && !ContentShape.IsSystem(type);

    private static IEnumerable<ConstructorInfo> ConstructorsOf(Type component)
    {
        for (var type = component; type is not null && type.Assembly != typeof(UiComponent).Assembly; type = type.BaseType)
            foreach (var constructor in type.GetConstructors(Declared)) yield return constructor;
    }

    /// <summary>Whether code outside the component can set <paramref name="field"/>, in an initializer included.</summary>
    private static bool IsSettable(FieldInfo field)
    {
        if (MemberOf(field) is var member && member == field.Name)
            return !field.IsInitOnly && (field.IsPublic || field.IsAssembly || field.IsFamilyOrAssembly);
        return field.DeclaringType!.GetProperty(member, Declared)?.SetMethod is { } setter
            && (setter.IsPublic || setter.IsAssembly || setter.IsFamilyOrAssembly);
    }

    /// <summary>The member <paramref name="field"/> holds, as C# declares it: the property a store is of
    /// (<c>&lt;Downloads&gt;k__BackingField</c>), the parameter a class captures (<c>&lt;symbol&gt;P</c>), or the field.</summary>
    private static string MemberOf(FieldInfo field) =>
        field.Name[0] == '<' && field.Name.LastIndexOf('>') is var end and > 0 ? field.Name[1..end] : field.Name;

    /// <summary>The members a manifest names, by component.</summary>
    private sealed class Members(IEnumerable<(string Component, string Declaring, string Member)> entries)
    {
        private readonly ILookup<string, (string Declaring, string Member)> _of =
            entries.ToLookup(entry => entry.Component, entry => (entry.Declaring, entry.Member), StringComparer.Ordinal);

        public bool Describes(Type component) => _of.Contains(NameOf(component));

        public List<FieldInfo> Among(List<FieldInfo> fields, Type component)
        {
            var named = _of[NameOf(component)].ToHashSet();
            return fields.Where(field => named.Contains((NameOf(field.DeclaringType!), MemberOf(field)))).ToList();
        }

        /// <summary>The name of a type's definition, which describes every closing of a generic one.</summary>
        private static string NameOf(Type type) => (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName ?? type.Name;
    }
}
