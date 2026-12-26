using System.Reflection;
using System.Text.Json.Serialization.Metadata;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// What a value of the SDK's works out from its own members (a drawing's <c>Aspect</c>, a paint's
/// <c>IsGradient</c>, an inset's <c>Horizontal</c>) is not written on the wire: its browser twin works it out from the
/// members that arrive. Written, one the twin answers with a method lay over that method, and a drawing in a page's
/// state came back with a flag where its paints had a question (#2891). A type of the app's writes what
/// System.Text.Json writes, and so does one of the server's own, which no browser has a twin of: an answer's
/// <c>success</c> is one.
/// </summary>
internal static class DerivedMembers
{
    private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>Takes them out of what <paramref name="type"/> writes and reads.</summary>
    public static void LeaveOut(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object) return;
        for (var at = type.Properties.Count - 1; at >= 0; at--)
            if (type.Properties[at].AttributeProvider is PropertyInfo property && IsDerived(property))
                type.Properties.RemoveAt(at);
    }

    /// <summary>Whether <paramref name="property"/> is one: a property of the SDK's with no store and no setter, on a type
    /// that shows all it holds.</summary>
    public static bool IsDerived(PropertyInfo property) =>
        property is { DeclaringType: { IsInterface: false } declaring, SetMethod: null, GetMethod: { IsAbstract: false } read }
        && IsTheSdks(declaring.Assembly)
        && !declaring.IsDefined(typeof(TwinIsDataAttribute), inherit: false)
        && !Array.Exists(declaring.GetFields(Own), field => field.Name.StartsWith($"<{property.Name}>", StringComparison.Ordinal))
        && !NamesAKind(property.PropertyType, read)
        && ShowsAllItHolds(declaring);

    /// <summary>Whether it says which of a closed hierarchy's kinds the value is, which nothing else on the wire does
    /// (<c>Pattern.PatternKind</c>).</summary>
    private static bool NamesAKind(Type type, MethodInfo read) => type.IsEnum && read.GetBaseDefinition().IsAbstract;

    /// <summary>Whether each field of <paramref name="type"/> and its bases is the store of a property a reader can set:
    /// one that is not (a gradient's stops, which <c>Stops</c> answers) crosses by the property that shows it.</summary>
    private static bool ShowsAllItHolds(Type type)
    {
        for (var at = type; at is not null && at != typeof(object) && at != typeof(ValueType); at = at.BaseType)
            foreach (var field in at.GetFields(Own))
                if (!field.Name.StartsWith('<') && at.GetProperty(PropertyOf(field), Own)?.SetMethod is null)
                    return false;
        return true;
    }

    private static string PropertyOf(FieldInfo field) =>
        field.Name.TrimStart('_') is { Length: > 0 } name ? char.ToUpperInvariant(name[0]) + name[1..] : field.Name;

    private static bool IsTheSdks(Assembly assembly) =>
        assembly != typeof(DerivedMembers).Assembly && assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(mark => mark.Key == "eQuantic.Surface");
}
