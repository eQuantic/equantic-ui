using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// What stays on the server: what is marked <c>[ServerOnly]</c>, and by its contract what implements an interface's method
/// that is, or overrides a class's.
/// <para>
/// A contract the SERVER calls says it once, and whoever implements it stays there. A page's
/// <c>ConfigureMetadata(SeoBuilder)</c> and <c>ConfigureAssets(AssetBuilder)</c> run while the server writes the
/// document, and each crossed with everything its body named, code no browser calls, until the build asked the builders
/// for a twin the runtime does not have and refused every page that states its title (#2552).
/// </para>
/// <para>
/// The class that writes the method need not be the one that names the contract: a base with a
/// <c>ConfigureMetadata</c> of its own fulfils it for the page that says <c>IHandleMetadata</c>, and an interface may
/// fulfil it by default. A method marked <c>[ServerAction]</c> says itself what it is, and its mark stands.
/// </para>
/// <para>
/// The contract is a method in every form C# writes one an interface can ask for: a static one, an operator, a conversion
/// and an event's accessors with the rest. The accessors were left out, so a class that wrote the event of an interface that
/// keeps them on the server was given to the browser with their code, and so was the override of a marked method (#3277).
/// An accessor of a property is in no contract here: nothing can leave one out and keep the other, and the build refuses it
/// (EQ2019).
/// </para>
/// <para>
/// Two assemblies that cannot reference each other have to answer this identically. eqc leaves such a method out of the
/// twin, and the source generator decides what of a server's value the browser reads: one that read the method's body
/// refused a page whose <c>PrefetchAsync</c> hands the value to a service.
/// </para>
/// </summary>
internal static class ServerContract
{
    /// <summary>Whether <paramref name="symbol"/> is marked <c>[ServerOnly]</c> itself.</summary>
    public static bool IsMarked(ISymbol symbol) => symbol.GetAttributes().Any(IsTheMark);

    /// <summary>Whether <paramref name="attribute"/> is <c>[ServerOnly]</c>, by an alias too: any attribute of that name. One a
    /// project that does not reference the framework declares for itself keeps its code on the server like the framework's, and
    /// one the compilation does not bind is read by its name as well.</summary>
    public static bool IsTheMark(AttributeData attribute) => attribute.AttributeClass?.Name is "ServerOnly" or "ServerOnlyAttribute";

    /// <summary>Whether <paramref name="symbol"/> stays on the server: marked itself, or a method that is handed the mark.
    /// The one answer everything that asks it of a symbol reads, for what a twin holds as for what a call reaches.</summary>
    public static bool Keeps(ISymbol symbol) => MarkedBy(symbol) is not null;

    /// <summary>What marks <paramref name="symbol"/>, for a message that says where to take the mark off: itself, or the method
    /// that hands it the mark. Null for one that crosses.</summary>
    public static ISymbol? MarkedBy(ISymbol symbol) => IsMarked(symbol) ? symbol : symbol is IMethodSymbol method ? HandedBy(method) : null;

    /// <summary>
    /// The marked method that <paramref name="method"/> overrides, or that it or one it overrides implements of an
    /// interface, for the type that declares it or, in source, for one that inherits it, or that one that has overridden its
    /// body does. Null where there is none.
    /// <para>
    /// The walk is not a convenience. A call binds to the method of the RECEIVER's type, so <c>node.Accept(…)</c> on a
    /// <c>Text</c> is <c>Text.Accept</c> and never sees the mark on <c>VisualNode.Accept</c>. One declaration says it, and the
    /// overrides inherit it. It starts from the original definition: at a call site a generic method is the constructed one
    /// (<c>Accept&lt;int, int&gt;</c>), which overrides nothing.
    /// </para>
    /// </summary>
    private static IMethodSymbol? HandedBy(IMethodSymbol method)
    {
        if (method.MethodKind is not (MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation or MethodKind.UserDefinedOperator
                or MethodKind.Conversion or MethodKind.EventAdd or MethodKind.EventRemove)
            || ServerActionMark.IsOn(method)) return null;
        if (method.ExplicitInterfaceImplementations.FirstOrDefault(IsMarked) is { } contract) return contract;
        for (var at = method.OriginalDefinition; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
        {
            if (IsMarked(at)) return at;
            if (at.ContainingType is { TypeKind: TypeKind.Class or TypeKind.Struct } type && at.GetDocumentationCommentId() is { } id
                && Implementations.GetValue(ReadWith(type), ImplementationsIn).TryGetValue(id, out var answered))
                return answered;
        }
        return null;
    }

    /// <summary>What is read to know who implements a method of <paramref name="type"/>: every type its project declares,
    /// where it is source, since a page of it may name the contract its base fulfils, and the type itself in a library,
    /// whose own build read the rest.</summary>
    private static object ReadWith(INamedTypeSymbol type) =>
        type.ContainingAssembly is ISourceAssemblySymbol source ? source.Compilation : type;

    /// <summary>The methods that implement a <c>[ServerOnly]</c> one of an interface, each with the first it does, by what was
    /// read (<see cref="ReadWith"/>), once each. By their documentation ids, which are one in every compilation of the same
    /// source and for both halves of a partial method, where the symbols are not.</summary>
    private static readonly ConditionalWeakTable<object, Dictionary<string, IMethodSymbol>> Implementations = new();

    private static Dictionary<string, IMethodSymbol> ImplementationsIn(object read)
    {
        var implementations = new Dictionary<string, IMethodSymbol>(System.StringComparer.Ordinal);
        var marked = new Dictionary<INamedTypeSymbol, List<IMethodSymbol>>(SymbolEqualityComparer.Default);
        foreach (var type in read is Compilation build ? TypesOf(build.Assembly.GlobalNamespace) : [(INamedTypeSymbol)read])
        {
            if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct)) continue;
            foreach (var contract in type.AllInterfaces)
            {
                if (!marked.TryGetValue(contract, out var members))
                    marked[contract] = members = BoundaryShape.IsPlatform(contract)
                        ? []
                        : contract.GetMembers().OfType<IMethodSymbol>().Where(IsMarked).ToList();
                foreach (var member in members)
                    if (type.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation)
                        Add(implementation.OriginalDefinition, member, implementations);
            }
        }
        return implementations;
    }

    /// <summary>An implementation, and each method it overrides that has a body: a base's <c>virtual</c> one runs there
    /// too, by <c>base.</c> from the override, and nothing else calls it. An <c>abstract</c> one has nothing to keep, and
    /// marking it would take the overrides beside this one, which fulfil no contract.</summary>
    private static void Add(IMethodSymbol implementation, IMethodSymbol contract, Dictionary<string, IMethodSymbol> implementations)
    {
        for (var at = implementation; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
            if ((!at.IsAbstract || ReferenceEquals(at, implementation)) && at.GetDocumentationCommentId() is { } id
                && !implementations.ContainsKey(id))
                implementations.Add(id, contract);
    }

    private static IEnumerable<INamedTypeSymbol> TypesOf(INamespaceOrTypeSymbol container)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamedTypeSymbol type) yield return type;
            if (member is not INamespaceOrTypeSymbol inner) continue;
            foreach (var nested in TypesOf(inner)) yield return nested;
        }
    }
}
