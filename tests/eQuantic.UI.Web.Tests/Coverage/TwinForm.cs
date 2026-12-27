using System.Collections;
using System.Reflection;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// What of a style value does not reach the browser (#2527). The wire writes a value as its DECLARED type, so a member
/// that holds a kind of an abstract record crosses as the abstract record's members alone, unless the wire is told to
/// write the kind held, as it is for the vocabulary's closed hierarchies (#2528): the twin then has no form of the value
/// to lower, which is a defect of the web, and each such probe stands in the web's baseline with its issue.
/// </summary>
internal static class TwinForm
{
    /// <summary>Where <paramref name="value"/>, written as <paramref name="declared"/>, loses members on the wire, each as
    /// the declared type and the kind whose members it drops; empty when it crosses whole.</summary>
    public static IReadOnlyList<string> Losses(object? value, Type declared)
    {
        var losses = new List<string>();
        Walk(value, declared, losses, 0);
        return losses.Distinct(StringComparer.Ordinal).ToList();
    }

    private static void Walk(object? value, Type declared, List<string> losses, int depth)
    {
        if (value is null || depth > 8 || value is string) return;
        var core = Nullable.GetUnderlyingType(declared) ?? declared;
        if (value is IEnumerable items && Element(core) is { } element)
        {
            foreach (var item in items) Walk(item, element, losses, depth + 1);
            return;
        }
        var actual = value.GetType();
        if (actual.Assembly != typeof(BoxStyle).Assembly) return;
        if (actual != core && core.IsAbstract)
        {
            // What the wire writes the kind held as is its own to say (EqJson), so it is asked, not repeated here.
            if (EqJson.Options.GetTypeInfo(core).PolymorphismOptions?.DerivedTypes.Any(kind => kind.DerivedType == actual) == true)
                core = actual;
            else losses.Add($"{core.Name} written without the members of {actual.Name}");
        }
        foreach (var property in core.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => property.GetIndexParameters().Length == 0))
            Walk(property.GetValue(value), property.PropertyType, losses, depth + 1);
    }

    private static Type? Element(Type type) =>
        type.IsArray ? type.GetElementType()
        : type.IsGenericType && type.GetGenericArguments().Length == 1 && typeof(IEnumerable).IsAssignableFrom(type)
            ? type.GetGenericArguments()[0]
            : null;
}
