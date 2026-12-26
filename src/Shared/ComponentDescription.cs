using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI;

/// <summary>
/// What one component carries from its server render to the browser, what its parent hands it, and where its code breaks
/// the boundary between the two sides. The hydration manifest says it: the source generator writes it of the components
/// it reads, and eqc of what other projects declare of them, whose source it holds and the generator does not (#2958).
/// <para>
/// A component is described when its state can cross: when it prefetches, whatever it derives from (a
/// write-once component or an escape-hatch page alike). Every member it and the bases that can be read hold
/// crosses, except a delegate (the browser builds its own handlers), a dependency the browser
/// resolves for itself (<see cref="CapabilityRule"/>, the rule the factory surface and eqc already
/// share) and a hand of the host, which each side makes for itself (<see cref="HostHandRule"/>), as the
/// navigator is. What the server's code writes into one of those would be lost
/// (<see cref="HostHandUse"/>).
/// </para>
/// <para>
/// A PAGE is described as well when the server's container hands it a value the browser cannot build
/// (<see cref="ServerValueAnalysis"/>): that value crosses as its projection, what the browser-side code
/// reads of it, whether the page prefetches or not. Whether a component IS a page may be said far from it, by a
/// <c>MapPage&lt;T&gt;</c>, so each answer takes it.
/// </para>
/// </summary>
internal sealed class ComponentDescription
{
    private const string PrefetchInterface = "eQuantic.UI.Primitives.IServerPrefetch";
    private const string WebComponent = "eQuantic.UI.Web.IComponent";

    /// <summary>What crosses whole, when it prefetches.</summary>
    private readonly IReadOnlyList<CarriedMember> _whole;
    private readonly IReadOnlyList<(ISymbol Hand, BoundaryStop Stop)> _filled;
    private readonly IReadOnlyList<ISymbol> _handed;

    /// <summary>As a page: each server value the browser reads, the members holding one, which never cross whole, the uses
    /// the projection cannot follow, and what a parent hands it but a server value the browser never reads, which its twin
    /// does not hold.</summary>
    private readonly IReadOnlyList<CarriedMember> _projected = [];
    private readonly HashSet<ISymbol> _server = new(SymbolEqualityComparer.Default);
    private readonly IReadOnlyList<BoundaryStop> _stops = [];
    private readonly IReadOnlyList<ISymbol> _handedAsPage;

    private ComponentDescription(INamedTypeSymbol component, ServerValueAnalysis? servers, ComponentSource source, CancellationToken token)
    {
        Component = component;
        Prefetches = PrefetchesOnTheServer(component);
        var hands = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        _whole = Prefetches ? Crossing(component, hands, source, token) : [];
        _filled = HostHandUse.StopsOf(component, hands, source, token);
        _handed = _handedAsPage = Handed(component, [], source, token);
        if (servers is null) return;

        foreach (var member in servers.Storage) _server.Add(member.OriginalDefinition);
        _projected = servers.Projections.Select(read => new CarriedMember(read.Key, KindOf(read.Key, source), read.Value.ToString())).ToList();
        _stops = servers.Stops;
        _handedAsPage = Handed(component, servers.Storage.Where(value => !servers.Projections.ContainsKey(value)).ToList(), source, token);
    }

    public INamedTypeSymbol Component { get; }

    public bool Prefetches { get; }

    /// <summary>
    /// The description of <paramref name="component"/>, or null when nothing of it crosses: it is abstract or static, it
    /// loads nothing and no container hands it a value.
    /// </summary>
    /// <param name="component">The component.</param>
    /// <param name="mayBePage">Whether it is a page, or may be one the caller learns of later. One that is not is never
    /// read as a page.</param>
    /// <param name="source">The source that can be read of it and of its bases. A base with none ends what is described.</param>
    /// <param name="token">Cancels the read.</param>
    public static ComponentDescription? Of(INamedTypeSymbol component, bool mayBePage, ComponentSource source, CancellationToken token)
    {
        if (component.IsAbstract || component.IsStatic) return null;
        // Read only where it can matter: a type that can be a page, whose constructor takes a value the
        // browser cannot build. A service that takes one is no page, and reading it would be work thrown away.
        var servers = mayBePage && CanBePage(component) && component.InstanceConstructors
            .Any(constructor => !constructor.IsImplicitlyDeclared && constructor.Parameters.Any(parameter => ServerValueAnalysis.IsServerValue(parameter.Type)))
            ? ServerValueAnalysis.Of(component, source, token)
            : null;
        return servers is null && !PrefetchesOnTheServer(component) ? null : new ComponentDescription(component, servers, source, token);
    }

    /// <summary>What crosses.</summary>
    public IEnumerable<CarriedMember> Carried(bool isPage) =>
        isPage ? _whole.Where(carried => !IsOfTheServer(carried.Member)).Concat(_projected) : _whole;

    /// <summary>The members its parent hands it.</summary>
    public IReadOnlyList<ISymbol> Handed(bool isPage) => isPage ? _handedAsPage : _handed;

    /// <summary>Where its server's code fills in a hand of the host, with the member that holds it
    /// (<see cref="BoundaryRule.HostHandFilledIn"/>). A service the container hands a page is the server's to use, and what
    /// the browser reads of it crosses as its projection.</summary>
    public IEnumerable<(ISymbol Hand, BoundaryStop Stop)> Filled(bool isPage) =>
        _filled.Where(filled => !isPage || !IsOfTheServer(filled.Hand));

    /// <summary>As a page, the uses of a server value the projection cannot follow
    /// (<see cref="BoundaryRule.ServerValueEscapes"/>).</summary>
    public IReadOnlyList<BoundaryStop> Escapes(bool isPage) => isPage ? _stops : [];

    private bool IsOfTheServer(ISymbol member) => _server.Contains(member.OriginalDefinition);

    private static bool PrefetchesOnTheServer(INamedTypeSymbol component) =>
        component.AllInterfaces.Any(contract => contract.ToDisplayString() == PrefetchInterface);

    /// <summary>What <c>MapPage&lt;T&gt;</c> accepts, and what carries <c>[Page]</c>: a component of either kind.</summary>
    private static bool CanBePage(INamedTypeSymbol symbol) =>
        FactorySurface.IsPage(symbol)
        || FactorySurface.IsComponent(symbol)
        || symbol.AllInterfaces.Any(contract => contract.ToDisplayString() == WebComponent);

    /// <summary>The members the component's parent hands it. The twin holds no parameter in <paramref name="unread"/>, the
    /// server values the browser never reads.</summary>
    private static List<ISymbol> Handed(INamedTypeSymbol component, IReadOnlyCollection<ISymbol> unread, ComponentSource source, CancellationToken token)
    {
        var kept = new HashSet<ISymbol>(unread.Select(member => member.OriginalDefinition), SymbolEqualityComparer.Default);
        var captured = new HashSet<string>(StringComparer.Ordinal);
        for (var type = component; type is not null && source.Holds(type); type = type.BaseType)
            foreach (var parameter in CapturedParameters(type, source, token))
                if (!StaysBehind(parameter.Type) && !kept.Contains(parameter.OriginalDefinition)) captured.Add(TwinName.Of(parameter.Name));

        return HandedMembers.Of(component, captured, source).SelectMany(handed => handed.Members).ToList();
    }

    private static string KindOf(ISymbol storage, ComponentSource source) => storage switch
    {
        IParameterSymbol => "CapturedParameter",
        IPropertySymbol property when ComponentChain.KeepsAStore(property)
            && ComponentChain.IsReadThroughField(source.DeclarationsOf(property)) => "BackingField",
        IPropertySymbol => "Property",
        _ => "Field",
    };

    /// <summary>Every member a prefetching component holds, which crosses whole, but the ones that stay:
    /// <paramref name="hands"/> gains each member that holds a hand of the host.</summary>
    private static List<CarriedMember> Crossing(INamedTypeSymbol component, ISet<ISymbol> hands, ComponentSource source, CancellationToken token)
    {
        var carried = new List<CarriedMember>();
        // The types whose source is there are described; a framework base's fields belong to the framework, and a
        // referenced assembly's private members are not even visible to the compilation it is handed to.
        for (var type = component; type is not null && source.Holds(type); type = type.BaseType)
        {
            foreach (var member in type.GetMembers())
            {
                token.ThrowIfCancellationRequested();
                if (member is not IFieldSymbol { IsStatic: false, IsConst: false } field) continue;
                if (StaysBehind(field.Type)) continue;
                if (HostHandRule.IsHand(field.Type))
                {
                    hands.Add((field.AssociatedSymbol ?? field).OriginalDefinition);
                    continue;
                }

                // An auto-property's storage is a field the compiler declares for it: the property is
                // what crosses, read through its getter. One whose accessors guard that store through
                // `field` crosses as the store, since its setter need not give back what its getter read.
                if (field.IsImplicitlyDeclared)
                {
                    if (field.AssociatedSymbol is IPropertySymbol { IsStatic: false } property)
                        carried.Add(new CarriedMember(property, KindOf(property, source)));
                    continue;
                }

                carried.Add(new CarriedMember(field, "Field"));
            }

            foreach (var parameter in CapturedParameters(type, source, token))
            {
                if (StaysBehind(parameter.Type)) continue;
                if (HostHandRule.IsHand(parameter.Type)) hands.Add(parameter.OriginalDefinition);
                else carried.Add(new CarriedMember(parameter, "CapturedParameter"));
            }
        }

        return carried;
    }

    /// <summary>A delegate never crosses, and neither does the value of an interface, which is behaviour: a service the
    /// browser resolves itself, or a rule the page's own code makes there again.</summary>
    private static bool StaysBehind(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Delegate || CapabilityRule.IsCapability(type);

    /// <summary>
    /// The primary-constructor parameters the class captures, as <paramref name="type"/> constructs them, which is what
    /// makes the C# compiler give one a field: a reference from a member's body. A reference from a field or property
    /// initializer, or from the base type's arguments, runs during construction and is not a capture.
    /// </summary>
    private static IEnumerable<IParameterSymbol> CapturedParameters(INamedTypeSymbol type, ComponentSource source, CancellationToken token)
    {
        var declarations = source.DeclarationsOf(type)
            .Select(reference => reference.GetSyntax(token))
            .OfType<TypeDeclarationSyntax>()
            .ToList();
        if (declarations.FirstOrDefault(declaration => declaration.ParameterList is not null) is not { } primary
            || source.ModelOf(primary.SyntaxTree) is not { } model) return [];

        var declared = primary.ParameterList!.Parameters
            .Select(parameter => model.GetDeclaredSymbol(parameter, token))
            .OfType<IParameterSymbol>()
            .ToList();
        if (declared.Count == 0) return [];

        var captured = new HashSet<IParameterSymbol>(SymbolEqualityComparer.Default);
        foreach (var declaration in declarations)
        {
            if (source.ModelOf(declaration.SyntaxTree) is not { } declarationModel) continue;
            foreach (var identifier in declaration.DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                if (!declared.Any(parameter => parameter.Name == identifier.Identifier.ValueText)) continue;
                if (declarationModel.GetSymbolInfo(identifier, token).Symbol is not IParameterSymbol bound) continue;
                if (!declared.Contains(bound, SymbolEqualityComparer.Default)) continue;
                if (RunsDuringConstruction(identifier)) continue;
                captured.Add(bound);
            }
        }

        return type.InstanceConstructors.SelectMany(constructor => constructor.Parameters)
            .Where(parameter => captured.Contains(parameter.OriginalDefinition)).ToList();
    }

    /// <summary>Whether a reference sits where the constructor evaluates it: an initializer, or the base's arguments.</summary>
    private static bool RunsDuringConstruction(SyntaxNode reference)
    {
        foreach (var ancestor in reference.Ancestors())
        {
            switch (ancestor)
            {
                case BaseListSyntax:
                case FieldDeclarationSyntax:
                    return true;
                case PropertyDeclarationSyntax property:
                    return property.Initializer is { } initializer && initializer.Span.Contains(reference.Span);
                case MemberDeclarationSyntax:
                    return false;
            }
        }
        return false;
    }
}
