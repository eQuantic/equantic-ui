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
    public static ISymbol? MarkedBy(ISymbol symbol) => IsMarked(symbol) ? symbol : MarksHandedTo(symbol).FirstOrDefault();

    /// <summary>
    /// The marked methods that keep <paramref name="symbol"/> on the server where it carries no mark: the one it overrides, or
    /// each one of an interface it answers, for the type that declares it or, in source, for one that inherits it. None for
    /// one that crosses, and for what is no method.
    /// <para>
    /// The walk over what it overrides is not a convenience. A call binds to the method of the RECEIVER's type, so
    /// <c>node.Accept(…)</c> on a <c>Text</c> is <c>Text.Accept</c> and never sees the mark on <c>VisualNode.Accept</c>. One
    /// declaration says it, and the overrides inherit it. It starts from the original definition: at a call site a generic
    /// method is the constructed one (<c>Accept&lt;int, int&gt;</c>), which overrides nothing.
    /// </para>
    /// <para>
    /// What an interface asks is read from each type that takes it, and never from the base's method an override answers: a
    /// base that says nothing of the interface has heirs that take it and heirs that do not, and an override of one of these was
    /// kept for the others'. Read from the base, it was also asked of the base's project, which knows none of the app's
    /// interfaces, and the code crossed (#3277).
    /// </para>
    /// </summary>
    public static IReadOnlyList<IMethodSymbol> MarksHandedTo(ISymbol symbol)
    {
        if (symbol is not IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation or MethodKind.UserDefinedOperator
                or MethodKind.Conversion or MethodKind.EventAdd or MethodKind.EventRemove } method
            || ServerActionMark.IsOn(method)) return [];
        var own = method.OriginalDefinition;
        if (own.ExplicitInterfaceImplementations.Where(IsMarked).ToList() is { Count: > 0 } contracts) return contracts;
        for (var at = own.OverriddenMethod?.OriginalDefinition; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
            if (IsMarked(at)) return [at];
        return own.ContainingType is { TypeKind: TypeKind.Class or TypeKind.Struct } type && KeyOf(own) is { } key
            && Implementations.GetValue(ReadWith(type), ImplementationsIn).TryGetValue(key, out var answered) ? answered : [];
    }

    /// <summary>The method a call of <paramref name="implementation"/> runs on a <paramref name="type"/>: the last of the overrides
    /// of it from there up, or itself. The implementation of an interface's member is the base's own where a type below
    /// overrides it, by what Roslyn answers.</summary>
    public static IMethodSymbol RunOn(INamedTypeSymbol type, IMethodSymbol implementation)
    {
        for (var at = type; at is not null && !SymbolEqualityComparer.Default.Equals(at.OriginalDefinition, implementation.ContainingType.OriginalDefinition); at = at.BaseType)
            foreach (var method in at.GetMembers(implementation.Name).OfType<IMethodSymbol>())
                if (Overrides(method.OriginalDefinition, implementation.OriginalDefinition))
                    return method.OriginalDefinition;
        return implementation.OriginalDefinition;
    }

    private static bool Overrides(IMethodSymbol method, IMethodSymbol above)
    {
        for (var at = method.OverriddenMethod?.OriginalDefinition; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
            if (SymbolEqualityComparer.Default.Equals(at, above)) return true;
        return false;
    }

    /// <summary>What is read to know who implements a method of <paramref name="type"/>: every type its project declares,
    /// where it is source, since a page of it may name the contract its base fulfils, and the type itself in a library,
    /// whose own build read the rest.</summary>
    private static object ReadWith(INamedTypeSymbol type) =>
        type.ContainingAssembly is ISourceAssemblySymbol source ? source.Compilation : type;

    /// <summary>What a method is in every compilation of the same source, and for both halves of a partial one, where the symbols
    /// are not one: its assembly and its documentation id. Null for one with no id.</summary>
    private static string? KeyOf(IMethodSymbol method) => method.GetDocumentationCommentId() is { } id ? $"{method.ContainingAssembly?.Name}:{id}" : null;

    /// <summary>The methods that implement a <c>[ServerOnly]</c> one of an interface, each with those it does, by what was
    /// read (<see cref="ReadWith"/>), once each, and by <see cref="KeyOf"/>.</summary>
    private static readonly ConditionalWeakTable<object, Dictionary<string, List<IMethodSymbol>>> Implementations = new();

    private static Dictionary<string, List<IMethodSymbol>> ImplementationsIn(object read)
    {
        var implementations = new Dictionary<string, List<IMethodSymbol>>(System.StringComparer.Ordinal);
        var marked = new Dictionary<INamedTypeSymbol, List<IMethodSymbol>>(SymbolEqualityComparer.Default);
        foreach (var type in read is Compilation build ? TypesOf(build.Assembly.GlobalNamespace) : [(INamedTypeSymbol)read])
            foreach (var (contract, run) in AnsweredBy(type, marked))
                Add(run, contract, implementations);
        return implementations;
    }

    /// <summary>The marked methods of the interfaces <paramref name="type"/> takes, each with the one it runs for it. None for what is
    /// no class and no struct: an interface's own answer says itself whose it is.</summary>
    public static IEnumerable<(IMethodSymbol Contract, IMethodSymbol Run)> AnsweredBy(INamedTypeSymbol type) =>
        AnsweredBy(type, new Dictionary<INamedTypeSymbol, List<IMethodSymbol>>(SymbolEqualityComparer.Default));

    /// <summary>As above, over what is <paramref name="marked"/> in each interface met so far.</summary>
    private static IEnumerable<(IMethodSymbol Contract, IMethodSymbol Run)> AnsweredBy(INamedTypeSymbol type, Dictionary<INamedTypeSymbol, List<IMethodSymbol>> marked)
    {
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct)) yield break;
        foreach (var contract in type.AllInterfaces)
        {
            if (!marked.TryGetValue(contract, out var members))
                marked[contract] = members = BoundaryShape.IsPlatform(contract)
                    ? []
                    : contract.GetMembers().OfType<IMethodSymbol>().Where(IsMarked).ToList();
            foreach (var member in members)
                if (type.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation)
                    yield return (member, RunOn(type, implementation));
        }
    }

    /// <summary>What a type runs for a contract, and each method it overrides that has a body: a base's <c>virtual</c> one runs
    /// there too, by <c>base.</c> from the override. An <c>abstract</c> one has nothing to keep. It is the contract's all the same
    /// where its own type takes the interface, and where a type below does, the overrides beside that one's fulfil no
    /// contract.</summary>
    private static void Add(IMethodSymbol run, IMethodSymbol contract, Dictionary<string, List<IMethodSymbol>> implementations)
    {
        for (var at = run; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
        {
            if (at.IsAbstract && !at.ContainingType.AllInterfaces.Any(taken => SymbolEqualityComparer.Default.Equals(taken.OriginalDefinition, contract.ContainingType.OriginalDefinition))
                || KeyOf(at) is not { } key) continue;
            if (!implementations.TryGetValue(key, out var answered)) implementations[key] = answered = [];
            if (!answered.Any(known => SymbolEqualityComparer.Default.Equals(known.OriginalDefinition, contract.OriginalDefinition))) answered.Add(contract);
        }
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
