using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The members an interface keeps for itself: a <c>sealed</c> method, property, indexer or event, which no type implements, so
/// every call of it runs the interface's own body, whatever the type has under that name (#3292). The twin of each type that
/// takes the interface carries it, as it carries a default (<see cref="DefaultInterfaceMembers"/>), and under a name of its own,
/// the interface's whole name and the member's (<c>App$IT$help</c>, which no C# name can be): under the member's alone it would meet the type's own
/// member of that name, which C# keeps apart. Nothing wrote it, so <c>t.Help()</c> threw and <c>t.Seven</c> was undefined.
/// </summary>
internal static class InterfacesOwnMemberExtensions
{
    /// <summary>Whether <paramref name="member"/> is a member of an interface of the source that the interface keeps for itself. A
    /// private one is a helper, which goes with the member that calls it and holds the name it is written with, and one of an
    /// interface the runtime provides is the runtime's to carry.</summary>
    internal static bool IsAnInterfacesOwn(this ISymbol member) =>
        member is { IsStatic: false, IsAbstract: false, IsVirtual: false, IsImplicitlyDeclared: false,
            DeclaredAccessibility: not Accessibility.Private, ContainingType: { TypeKind: TypeKind.Interface } face }
        && member is IPropertySymbol { ExplicitInterfaceImplementations.IsEmpty: true }
            or IEventSymbol { ExplicitInterfaceImplementations.IsEmpty: true }
            or IMethodSymbol { MethodKind: MethodKind.Ordinary }
        && member.Locations.Any(location => location.IsInSource) && !face.IsRuntimeProvided();

    /// <summary>The name <paramref name="written"/> has on the twins that carry <paramref name="member"/>: after the interface, where
    /// the interface keeps it for itself, and as it is otherwise.</summary>
    internal static string OnATwin(this ISymbol member, string written) =>
        member.IsAnInterfacesOwn() ? $"{string.Concat(NameOf(member.ContainingType).Select(AsWritten))}${written}" : written;

    /// <summary>The interface's name with its namespace's, its owners' and the arity of each generic one, so <c>IT</c> and
    /// <c>IT&lt;T&gt;</c> are two, and so are two of one name in two namespaces, which one class may take.</summary>
    private static string NameOf(INamedTypeSymbol face) => face switch
    {
        { ContainingType: { } owner } => NameOf(owner) + "$",
        { ContainingNamespace: { IsGlobalNamespace: false } space } => space.ToDisplayString() + "$",
        _ => "",
    } + face.MetadataName;

    /// <summary>A character of a .NET name as JavaScript writes one: the dots, the arity's mark, and the file's name a
    /// <c>file</c> interface has in its own (<c>&lt;Screen&gt;F0…__IT</c>).</summary>
    private static char AsWritten(char one) => char.IsLetterOrDigit(one) || one == '_' ? one : '$';
}
