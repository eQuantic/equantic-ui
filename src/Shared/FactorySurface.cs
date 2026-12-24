using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Generators;

/// <summary>
/// Which of the app's components the declarative surface reaches, and which constructor each factory
/// mirrors.
/// <para>
/// Two generators need the answer. One writes the surface; the hydration manifest's follows a value a
/// page hands to a component through a factory call. Generators do not see each other's output, so
/// where the manifest is written that call binds to nothing, and the parameter the value lands in is
/// found here, by the rule that wrote the factory, rather than by a second copy of it.
/// </para>
/// </summary>
internal static class FactorySurface
{
    private const string FactoryAttribute = "UiFactoryAttribute";
    private const string PageAttribute = "PageAttribute";

    /// <summary>
    /// Whether the surface writes a factory for <paramref name="symbol"/>: a concrete, non-generic
    /// component in a namespace that the generated file reaches and the browser receives. A PAGE is
    /// reached by its route, never composed by hand, so a factory for one would be an offer to do the
    /// wrong thing. A component whose constructor a factory cannot call is composed with <c>new</c>.
    /// </summary>
    public static bool HasFactory(INamedTypeSymbol symbol) =>
        !symbol.IsAbstract
        && !symbol.IsGenericType
        && Crosses(symbol)
        && !symbol.ContainingNamespace.IsGlobalNamespace
        && IsComponent(symbol)
        && !IsPage(symbol)
        && AFactoryCanCall(symbol);

    /// <summary>
    /// Whether the component and every type it is declared in are public, and the build writes it a
    /// module. A public component inside a private or an internal owner got a public factory naming a
    /// type the generated file cannot reach, CS0122 or CS0050 in a file the developer never wrote
    /// (#703), and one inside an owner that never crosses has no module in the browser to build (#584).
    /// <para>
    /// A NESTED component marked <c>[ServerOnly]</c>, itself or through a class it derives from, is kept
    /// out as eqc keeps it out: no module may import its twin. A top-level component always ships, as
    /// the attribute's contract says, so it keeps its factory whatever it derives from (found in
    /// Copilot's reviews of #931).
    /// </para>
    /// </summary>
    private static bool Crosses(INamedTypeSymbol symbol)
    {
        if (symbol.DeclaredAccessibility != Accessibility.Public) return false;
        if (symbol.ContainingType is null) return true;
        if (ServerOnlyAlongChain(symbol)) return false;
        for (var owner = symbol.ContainingType; owner is not null; owner = owner.ContainingType)
            if (owner.DeclaredAccessibility != Accessibility.Public || KeepsOut(owner)) return false;
        return true;
    }

    /// <summary>
    /// Whether what <paramref name="owner"/> declares never crosses, by the rule eqc writes modules by
    /// and the server maps pages by (<c>TwinName.OwnersCross</c>): the owner is marked
    /// <c>[RuntimeProvided]</c>, which no class inherits, or <c>[ServerOnly]</c>, itself or through a
    /// class it derives from, or it is an attribute, which has no twin.
    /// </summary>
    private static bool KeepsOut(INamedTypeSymbol owner)
    {
        if (Marked(owner, "RuntimeProvided")) return true;
        for (var at = owner; at is not null; at = at.BaseType)
            if (IsAttributeRoot(at)) return true;
        return ServerOnlyAlongChain(owner);
    }

    /// <summary>
    /// Whether <paramref name="type"/>, or a type it derives from, is marked <c>[ServerOnly]</c>: the
    /// attribute is inherited, and eqc keeps a type under it out as it keeps out one marked itself.
    /// </summary>
    private static bool ServerOnlyAlongChain(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (Marked(at, "ServerOnly")) return true;
        return false;
    }

    /// <summary>Marked with the attribute named <paramref name="name"/>: by the name as written too,
    /// where the attribute binds to an error type, as eqc reads it.</summary>
    private static bool Marked(INamedTypeSymbol type, string name) =>
        type.GetAttributes().Any(a => a.AttributeClass?.Name is { } written && (written == name || written == name + "Attribute"));

    /// <summary>Whether <paramref name="type"/> is <c>System.Attribute</c> itself.</summary>
    private static bool IsAttributeRoot(INamedTypeSymbol type) =>
        type is { Name: "Attribute", ContainingType: null, Arity: 0 }
        && type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };

    public static bool IsComponent(INamedTypeSymbol symbol)
    {
        for (var b = symbol.BaseType; b is not null; b = b.BaseType)
            if (b.Name is "StatelessComponent" or "StatefulComponent" or "UiComponent")
                return true;
        return false;
    }

    public static bool IsPage(INamedTypeSymbol symbol) =>
        symbol.GetAttributes().Any(a => a.AttributeClass?.Name == PageAttribute);

    /// <summary>
    /// Whether a factory can call the constructor it would mirror. It takes the constructor's parameters by value and
    /// nothing else, so there are two it cannot call, each of which stopped the app in a file the developer never wrote
    /// (#2744). One takes a variable of its caller's, by <c>ref</c> or <c>out</c>, or a pointer (CS1620, CS0214). The other
    /// leaves the caller a <c>required</c> member to set, the component's own or a base's, and a factory's <c>new Tile()</c>
    /// has its title missing (CS9035). A constructor that says it sets them, with <c>[SetsRequiredMembers]</c>, leaves
    /// nothing to the caller.
    /// </summary>
    private static bool AFactoryCanCall(INamedTypeSymbol symbol)
    {
        // Two elected constructors are the surface's error to report (EQ3101), so the component stays in it.
        if (Elect(symbol, out var elected) is not { } chosen || elected > 1) return true;
        if (chosen.Parameters.Any(p => p.RefKind is RefKind.Ref or RefKind.Out
                || p.Type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer))
            return false;
        if (chosen.GetAttributes().Any(a => a.AttributeClass?.Name == "SetsRequiredMembersAttribute")) return true;
        for (var at = symbol; at is not null; at = at.BaseType)
            if (at.GetMembers().Any(member => member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }))
                return false;
        return true;
    }

    /// <summary>
    /// The constructor the factory mirrors: the WIDEST public one, the rule the emitter applies when it
    /// collapses overloads, unless exactly one is elected with <c>[UiFactory]</c>. <paramref name="elected"/>
    /// counts the elected ones, since more than one is an error the surface reports (EQ3101).
    /// </summary>
    public static IMethodSymbol? Elect(INamedTypeSymbol symbol, out int elected)
    {
        var constructors = symbol.InstanceConstructors
            .Where(c => c.DeclaredAccessibility == Accessibility.Public && !c.IsStatic)
            .ToList();
        var marked = constructors
            .Where(c => c.GetAttributes().Any(a => a.AttributeClass?.Name == FactoryAttribute))
            .ToList();
        elected = marked.Count;
        if (constructors.Count == 0) return null;
        return marked.Count == 1 ? marked[0] : constructors.OrderByDescending(c => c.Parameters.Length).First();
    }

    /// <summary>
    /// The factory's own parameters, in order: the constructor's, minus the dependencies the factory
    /// fills from the scope instead of asking its caller for.
    /// </summary>
    public static IReadOnlyList<IParameterSymbol> Parameters(IMethodSymbol constructor) =>
        constructor.Parameters.Where(p => !CapabilityRule.IsDependency(p.Type)).ToList();

    /// <summary>
    /// Where the factory's <c>key</c> sits among <see cref="Parameters"/> (#2500): the node's
    /// <c>VisualNode.Key</c>, every factory's last tail, as the SDK's own factories take it. It comes before a
    /// trailing <c>children</c> that has a default, which stays last, and after every other parameter otherwise, a
    /// <c>params</c> array included, so a call that writes the constructor's arguments in order reads the same. -1 where the constructor takes a <c>key</c> of its own,
    /// which is the one the factory mirrors. One rule for the factory the surface writes and for the analysis that
    /// reads a call to it.
    /// </summary>
    public static int KeyAt(IMethodSymbol constructor)
    {
        var parameters = Parameters(constructor);
        if (parameters.Any(p => p.Name == "key")) return -1;
        if (parameters.Count > 0 && parameters[parameters.Count - 1] is { Name: "children", HasExplicitDefaultValue: true })
            return parameters.Count - 1;
        return parameters.Count;
    }

    /// <summary>
    /// The component a factory call named <paramref name="name"/> builds, as the surface resolves it:
    /// among the components it writes a factory for, the first by full name, which is the one that wins
    /// a name the surface reports as shared (EQ3102).
    /// </summary>
    public static INamedTypeSymbol? Resolve(Compilation compilation, string name) =>
        compilation.GetSymbolsWithName(name, SymbolFilter.Type)
            .OfType<INamedTypeSymbol>()
            .Where(type => type.Name == name && HasFactory(type))
            .OrderBy(type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), System.StringComparer.Ordinal)
            .FirstOrDefault();
}
