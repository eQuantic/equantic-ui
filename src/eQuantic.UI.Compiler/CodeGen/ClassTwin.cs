using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// How the browser makes a value of a plain class from what the server wrote of it, as <c>System.Text.Json</c> does: a
/// constructor called with the members it takes, then each member given its value (#2902, #2922).
/// <para>
/// A property that answers with a field leaves the field holding what arrived, whatever its setter did first: that is
/// what the server's field held, and a setter that works on what it is given would work on it twice.
/// </para>
/// </summary>
internal static class ClassTwin
{
    /// <summary>
    /// The constructor the browser calls: the one <c>[JsonConstructor]</c> names, else the one that takes nothing, else
    /// the widest whose parameters are all members the wire carries. Its accessibility does not count, since JavaScript
    /// has none, and an aggregate's parameterless one is often private. Null where there is none.
    /// </summary>
    public static IMethodSymbol? ConstructorOf(INamedTypeSymbol type)
    {
        if (type.IsAbstract) return null;
        var callable = type.InstanceConstructors.Where(constructor => constructor.Parameters.All(parameter =>
            MemberOf(parameter, type) is not null)).ToList();
        return callable.FirstOrDefault(constructor => constructor.GetAttributes()
                .Any(attribute => attribute.AttributeClass?.Name == "JsonConstructorAttribute"))
            ?? callable.OrderBy(constructor => constructor.Parameters.Length == 0 ? 0 : 1)
                .ThenByDescending(constructor => constructor.Parameters.Length).FirstOrDefault();
    }

    /// <summary>The member of <paramref name="type"/> a constructor's parameter takes the value of, by its name in any case.</summary>
    public static IPropertySymbol? MemberOf(IParameterSymbol parameter, INamedTypeSymbol type) =>
        OwnState.Shown(type).FirstOrDefault(property => string.Equals(property.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)
            && (SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type)
                || parameter.Type.AllInterfaces.Contains(property.Type, SymbolEqualityComparer.Default)));

    /// <summary>
    /// The members the wire carries of <paramref name="type"/> that .NET gives nothing back to: an override with a getter
    /// alone, whose twin forwards the setter it inherits to the base's store. A record's twin gives one of them nothing, as
    /// .NET does. A class's object is given what the server's held, so one that answers with a field gives it to the field
    /// (<see cref="StoreOf(IPropertySymbol)"/>).
    /// </summary>
    public static IReadOnlyList<IPropertySymbol> AnsweredAlone(INamedTypeSymbol type) =>
        OwnState.Shown(type).Where(property => property.SetMethod is null && Overridden(property).Any(known => known.SetMethod is not null)).ToList();

    /// <summary>The properties <paramref name="property"/> overrides, the nearest first.</summary>
    private static IEnumerable<IPropertySymbol> Overridden(IPropertySymbol property)
    {
        for (var at = property.OverriddenProperty; at is not null; at = at.OverriddenProperty) yield return at;
    }

    /// <summary>
    /// The slot of the twin that holds what <paramref name="property"/> answers with, and the type it holds, or null for
    /// a property the twin keeps under its own name and for one that works its answer out.
    /// </summary>
    public static (string Slot, ITypeSymbol Type)? StoreOf(IPropertySymbol property) => OwnState.FieldBehind(property)?.Field switch
    {
        IFieldSymbol field => (field.TwinSlot(), field.Type),
        IParameterSymbol parameter => (parameter.HeldSlot(), parameter.Type),
        IPropertySymbol own when HandedMembers.StoreOf(own.OriginalDefinition) is { } slot && slot != property.Name.ToCamelCase() => (slot, own.Type),
        _ => null,
    };

    /// <summary>The same of a field the wire carries (<c>[JsonInclude]</c>), whose twin may hold it under another name.</summary>
    public static (string Slot, ITypeSymbol Type)? StoreOf(IFieldSymbol field) =>
        field.TwinSlot() is var slot && slot != field.Name.ToCamelCase() ? (slot, field.Type) : null;
}
