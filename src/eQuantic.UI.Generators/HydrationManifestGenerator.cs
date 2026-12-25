using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Generators;

/// <summary>
/// Writes the hydration manifest: one <c>[assembly: HydratedMember(...)]</c> per value a component
/// carries from its server render to the browser.
/// <para>
/// The server used to decide this for itself, by reflection, at run time. It named a value after the
/// field the C# compiler synthesized and kept whatever was not an interface, while eqc named the twin's
/// members by its own rule, so an auto-property crossed as <c>Downloads</c> into a twin that declares
/// <c>downloads</c> and never landed, and a captured primary-constructor parameter crossed as
/// <c>&lt;identity&gt;P</c>. The build knows every member's symbol, so the description is written here,
/// once, and the server and eqc both read it.
/// </para>
/// <para>
/// A type is described when its state can cross: when it prefetches, whatever it derives from (a
/// write-once component or an escape-hatch page alike). Every member it and its app-declared bases hold
/// crosses, except a delegate (the browser builds its own handlers), a dependency the browser
/// resolves for itself (<see cref="CapabilityRule"/>, the rule the factory surface and eqc already
/// share) and a hand of the host, which each side makes for itself (<see cref="HostHandRule"/>), as the
/// navigator is. What the server's code writes into one of those would be lost, so it fails the build
/// with EQ2117 (<see cref="HostHandUse"/>). A type is named by its metadata name, so a private nested
/// component is described too.
/// </para>
/// <para>
/// A PAGE is described as well when the server's container hands it a value the browser cannot build
/// (<see cref="ServerValueAnalysis"/>): that value crosses as its projection, what the browser-side code
/// reads of it, whether the page prefetches or not, and a use the projection cannot follow fails the
/// build with EQ2114. A page is a type with <c>[Page]</c>, or one an app routes with <c>MapPage&lt;T&gt;</c>.
/// </para>
/// <para>
/// Beside what crosses, one <c>[assembly: HandedMember(...)]</c> per member the component's parent hands it, by the rule
/// eqc writes them on the twin with (<see cref="HandedMembers"/>): what a component test knows a component by (#2726).
/// </para>
/// </summary>
[Generator]
public sealed class HydrationManifestGenerator : IIncrementalGenerator
{
    private const string PrefetchInterface = "eQuantic.UI.Primitives.IServerPrefetch";
    private const string RouteExtensions = "eQuantic.UI.Server.UIExtensions";
    private const string WebComponent = "eQuantic.UI.Web.IComponent";
    private const string Attribute = "global::eQuantic.UI.Primitives.HydratedMember";
    private const string Kind = "global::eQuantic.UI.Primitives.HydratedMemberKind";
    private const string HandedAttribute = "global::eQuantic.UI.Primitives.HandedMember";
    /// <summary>What says the generator read this assembly's components, whether it named anything of them or not.</summary>
    private const string Mark = "eQuantic.HydrationManifest";

    internal static readonly DiagnosticDescriptor ServerValueEscapes = new(
        "EQ2114", "A server value is used in a way the browser cannot follow",
        "'{0}' uses '{1}', which only the server has, at '{2}': {3}. The browser builds the page without "
        + "it, and the build sends only what it can see the browser read of it. Decide on the server, in "
        + "PrefetchAsync or a [ServerOnly] member, and keep the result in a field; or call a [ServerAction] "
        + "when the browser's state is an input.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor HostHandFilledIn = new(
        "EQ2117", "The server fills in an object that stays with it",
        "'{0}' fills in '{1}' on the server, at '{2}'. A {3} does not cross to the browser, which starts with one of "
        + "its own, so what is written there would be drawn by the server and then be gone. Keep what was loaded in a "
        + "field of its own, which crosses, and use it in Build.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var components = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                transform: static (ctx, token) => Describe(ctx, token))
            .Where(static component => component is not null)
            .Collect();

        // A page routed with `app.MapPage<T>(…)` carries no attribute, and the container builds it all
        // the same.
        var routed = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => node is GenericNameSyntax
                {
                    Identifier.ValueText: "MapPage", TypeArgumentList.Arguments.Count: 1,
                },
                transform: static (ctx, token) => Routed(ctx, token))
            .Where(static page => page is not null)
            .Collect();

        context.RegisterSourceOutput(components.Combine(routed),
            static (spc, pair) => Emit(spc, pair.Left, pair.Right));
    }

    /// <summary>One crossing value: the component, the type declaring the member, the member, its kind, its projection.</summary>
    private sealed class Entry
    {
        public Entry(string component, string declaringType, string member, string kind, string? projection = null)
        {
            Component = component; DeclaringType = declaringType; Member = member; Kind = kind; Projection = projection;
        }

        public string Component { get; }
        public string DeclaringType { get; }
        public string Member { get; }
        public string Kind { get; }
        /// <summary>Null when the value crosses whole.</summary>
        public string? Projection { get; }
    }

    /// <summary>
    /// What one class carries: as any component, and as a page. Whether it IS a page is known only once
    /// every <c>MapPage&lt;T&gt;</c> of the app has been read, so both answers are kept until then.
    /// </summary>
    private sealed class Described
    {
        public Described(string component, bool isPage, bool prefetches, IReadOnlyList<Entry> entries,
            IReadOnlyList<Entry> projected, IReadOnlyCollection<(string Declaring, string Member)> server,
            IReadOnlyList<BoundaryStop> stops, IReadOnlyList<(string Declaring, string Member, BoundaryStop Stop)> filled,
            IReadOnlyList<(string Declaring, string Member)> handed, IReadOnlyList<(string Declaring, string Member)> handedAsPage)
        {
            Component = component; IsPage = isPage; Prefetches = prefetches; Entries = entries;
            Projected = projected; Server = server; Stops = stops; Filled = filled; Handed = handed; HandedAsPage = handedAsPage;
        }

        public string Component { get; }
        public bool IsPage { get; }
        public bool Prefetches { get; }
        /// <summary>What crosses whole, when it prefetches.</summary>
        public IReadOnlyList<Entry> Entries { get; }
        /// <summary>As a page: each server value the browser reads, with its projection.</summary>
        public IReadOnlyList<Entry> Projected { get; }
        /// <summary>As a page: the members holding a server value, which never cross whole.</summary>
        public IReadOnlyCollection<(string Declaring, string Member)> Server { get; }
        /// <summary>As a page: the uses the projection cannot follow.</summary>
        public IReadOnlyList<BoundaryStop> Stops { get; }
        /// <summary>When it prefetches: where its server-only code fills in a hand of the host, and the member that holds
        /// it.</summary>
        public IReadOnlyList<(string Declaring, string Member, BoundaryStop Stop)> Filled { get; }
        /// <summary>What its parent hands it.</summary>
        public IReadOnlyList<(string Declaring, string Member)> Handed { get; }
        /// <summary>As a page: the same, but a parameter holding a server value the browser never reads, which its twin
        /// does not hold.</summary>
        public IReadOnlyList<(string Declaring, string Member)> HandedAsPage { get; }
    }

    private static string? Routed(GeneratorSyntaxContext ctx, System.Threading.CancellationToken token) =>
        ctx.SemanticModel.GetSymbolInfo(ctx.Node, token).Symbol is IMethodSymbol { TypeArguments.Length: 1 } route
        && route.ContainingType?.ToDisplayString() == RouteExtensions
        && route.TypeArguments[0] is INamedTypeSymbol page
            ? MetadataName(page)
            : null;

    private static void Emit(SourceProductionContext spc, ImmutableArray<Described?> all, ImmutableArray<string?> routed)
    {
        var pages = new HashSet<string>(routed.Where(name => name is not null)!, System.StringComparer.Ordinal);
        var reported = new HashSet<string>(System.StringComparer.Ordinal);
        var described = new List<Entry>();
        foreach (var component in all.Where(c => c is not null).Select(c => c!))
        {
            // A partial class is met once per declaration, and each met the same stops; and so are the components that
            // derive from one base. A service the container hands a page is the server's to use, and what the browser
            // reads of it crosses as its projection.
            var isPage = component.IsPage || pages.Contains(component.Component);
            foreach (var (declaring, member, stop) in component.Filled)
                if (!isPage || !component.Server.Contains((declaring, member))) Report(HostHandFilledIn, stop);

            if (!isPage)
            {
                described.AddRange(component.Entries);
                continue;
            }

            described.AddRange(component.Entries.Where(e => !component.Server.Contains((e.DeclaringType, e.Member))));
            described.AddRange(component.Projected);
            foreach (var stop in component.Stops) Report(ServerValueEscapes, stop);
        }

        void Report(DiagnosticDescriptor descriptor, BoundaryStop stop)
        {
            if (reported.Add($"{stop.Location.SourceTree?.FilePath}:{stop.Location.SourceSpan}:{stop.Reason}"))
                spc.ReportDiagnostic(Diagnostic.Create(descriptor, stop.Location,
                    stop.Page, stop.Value, stop.Expression, stop.Reason));
        }

        // A partial class is met once per declaration, so the same entries arrive more than once.
        var entries = described
            .GroupBy(e => (e.Component, e.DeclaringType, e.Member, e.Kind))
            .Select(g => g.First())
            .OrderBy(e => e.Component, System.StringComparer.Ordinal)
            .ThenBy(e => e.DeclaringType, System.StringComparer.Ordinal)
            .ThenBy(e => e.Member, System.StringComparer.Ordinal)
            .ToList();
        if (entries.Count == 0 && !all.Any(c => c is { Prefetches: true })) return;

        // Said of what crosses alone, as eqc writes it on a twin that adopts something.
        var crossing = new HashSet<string>(entries.Select(e => e.Component), System.StringComparer.Ordinal);
        var handed = all.Where(c => c is not null && crossing.Contains(c.Component))
            .SelectMany(c => (c!.IsPage || pages.Contains(c.Component) ? c.HandedAsPage : c.Handed).Select(member => (c.Component, member.Declaring, member.Member)))
            .Distinct()
            .OrderBy(e => e.Component, System.StringComparer.Ordinal)
            .ThenBy(e => e.Declaring, System.StringComparer.Ordinal)
            .ThenBy(e => e.Member, System.StringComparer.Ordinal);

        var source = new StringBuilder();
        source.AppendLine("// <auto-generated/>");
        source.AppendLine("// What each component carries from its server render to the browser. The server writes a page's");
        source.AppendLine("// state from these entries alone, and eqc writes each twin's adoption from them. A HandedMember is");
        source.AppendLine("// what a component's parent hands it, which a component test knows it by. The mark says the components");
        source.AppendLine("// were read, so one with no entry has nothing that crosses.");
        source.AppendLine($"[assembly: global::System.Reflection.AssemblyMetadataAttribute(\"{Mark}\", \"written\")]");
        foreach (var entry in entries)
            source.AppendLine(
                $"[assembly: {Attribute}(\"{entry.Component}\", \"{entry.DeclaringType}\", "
                + $"\"{entry.Member}\", {Kind}.{entry.Kind}"
                + (entry.Projection is null ? "" : $", Projection = \"{entry.Projection}\"")
                + ")]");
        foreach (var (component, declaring, member) in handed)
            source.AppendLine($"[assembly: {HandedAttribute}(\"{component}\", \"{declaring}\", \"{member}\")]");

        spc.AddSource("HydrationManifest.g.cs", source.ToString());
    }

    private static Described? Describe(GeneratorSyntaxContext ctx, System.Threading.CancellationToken token)
    {
        if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, token) is not INamedTypeSymbol symbol) return null;
        if (symbol.IsAbstract || symbol.IsStatic) return null;

        var prefetches = Prefetches(symbol);
        // Read only where it can matter: a type that can be a page, whose constructor takes a value the
        // browser cannot build. A service that takes one is no page, and reading it would be work thrown away.
        var servers = CanBePage(symbol) && symbol.InstanceConstructors
            .Any(c => !c.IsImplicitlyDeclared && c.Parameters.Any(p => ServerValueAnalysis.IsServerValue(p.Type)))
            ? ServerValueAnalysis.Of(symbol, ctx.SemanticModel.Compilation, token)
            : null;
        if (!prefetches && servers is null) return null;

        var component = MetadataName(symbol);
        var hands = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var entries = prefetches ? Crossing(symbol, component, hands, ctx.SemanticModel.Compilation, token) : new List<Entry>();
        var projected = new List<Entry>();
        var server = new HashSet<(string Declaring, string Member)>();
        if (servers is not null)
        {
            foreach (var member in servers.Storage)
                server.Add((DeclaringName(member), member.Name));
            foreach (var pair in servers.Projections)
                projected.Add(new Entry(component, DeclaringName(pair.Key), pair.Key.Name, KindOf(pair.Key), pair.Value.ToString()));
        }

        var handed = Handed(symbol, [], ctx.SemanticModel.Compilation, token);
        return new Described(component, FactorySurface.IsPage(symbol), prefetches, entries, projected, server,
            servers?.Stops ?? (IReadOnlyList<BoundaryStop>)new List<BoundaryStop>(),
            HostHandUse.StopsOf(symbol, hands, ctx.SemanticModel.Compilation, token)
                .Select(filled => (DeclaringName(filled.Hand), filled.Hand.Name, filled.Stop)).ToList(),
            handed,
            servers is null ? handed : Handed(symbol,
                servers.Storage.Where(value => !servers.Projections.ContainsKey(value)).ToList(), ctx.SemanticModel.Compilation, token));
    }

    /// <summary>The members the component's parent hands it, each with the type that declares it. The twin holds no parameter
    /// in <paramref name="unread"/>, the server values the browser never reads.</summary>
    private static List<(string Declaring, string Member)> Handed(
        INamedTypeSymbol symbol, IReadOnlyCollection<ISymbol> unread, Compilation compilation, System.Threading.CancellationToken token)
    {
        var captured = new HashSet<string>(System.StringComparer.Ordinal);
        for (var type = symbol; type is not null && type.IsDeclaredIn(compilation); type = type.BaseType)
            foreach (var parameter in CapturedParameters(type, compilation, token))
                if (!Excluded(parameter.Type) && !unread.Contains(parameter, SymbolEqualityComparer.Default)) captured.Add(TwinName.Of(parameter.Name));

        return HandedMembers.Of(symbol, captured, compilation, declared => declared.SourceIn(compilation))
            .SelectMany(handed => handed.Members)
            .Select(member => (DeclaringName(member), member.Name))
            .ToList();
    }

    /// <summary>The type that keeps a member, by the name the runtime gives it.</summary>
    private static string DeclaringName(ISymbol member) => MetadataName(member.ContainingType);

    /// <summary>What <c>MapPage&lt;T&gt;</c> accepts, and what carries <c>[Page]</c>: a component of either kind.</summary>
    private static bool CanBePage(INamedTypeSymbol symbol) =>
        FactorySurface.IsPage(symbol)
        || FactorySurface.IsComponent(symbol)
        || symbol.AllInterfaces.Any(i => i.ToDisplayString() == WebComponent);

    private static string KindOf(ISymbol storage) => storage switch
    {
        IParameterSymbol => "CapturedParameter",
        IPropertySymbol property when ComponentChain.KeepsAStore(property)
            && ComponentChain.IsReadThroughField(property.DeclaringSyntaxReferences) => "BackingField",
        IPropertySymbol => "Property",
        _ => "Field",
    };

    /// <summary>Every member a prefetching component holds, which crosses whole, but the ones that stay:
    /// <paramref name="hands"/> gains each member that holds a hand of the host.</summary>
    private static List<Entry> Crossing(INamedTypeSymbol symbol, string component, ISet<ISymbol> hands,
        Compilation compilation, System.Threading.CancellationToken token)
    {
        var entries = new List<Entry>();
        // The app's own types are described; a framework base's fields belong to the framework, and a
        // referenced assembly's private members are not even visible to this compilation.
        for (var type = symbol; type is not null && type.IsDeclaredIn(compilation); type = type.BaseType)
        {
            var declaring = MetadataName(type);
            foreach (var member in type.GetMembers())
            {
                token.ThrowIfCancellationRequested();
                if (member is not IFieldSymbol { IsStatic: false, IsConst: false } field) continue;
                if (Excluded(field.Type)) continue;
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
                        entries.Add(new Entry(component, declaring, property.Name, KindOf(property)));
                    continue;
                }

                entries.Add(new Entry(component, declaring, field.Name, "Field"));
            }

            foreach (var parameter in CapturedParameters(type, compilation, token))
            {
                if (Excluded(parameter.Type)) continue;
                if (HostHandRule.IsHand(parameter.Type)) hands.Add(parameter.OriginalDefinition);
                else entries.Add(new Entry(component, declaring, parameter.Name, "CapturedParameter"));
            }
        }

        return entries;
    }

    /// <summary>A delegate never crosses, and neither does the value of an interface, which is behaviour: a service the
    /// browser resolves itself, or a rule the page's own code makes there again.</summary>
    private static bool Excluded(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Delegate || CapabilityRule.IsCapability(type);

    /// <summary>
    /// The primary-constructor parameters the class captures, which is what makes the C# compiler give
    /// one a field: a reference from a member's body. A reference from a field or property initializer,
    /// or from the base type's arguments, runs during construction and is not a capture.
    /// </summary>
    private static IEnumerable<IParameterSymbol> CapturedParameters(
        INamedTypeSymbol type, Compilation compilation, System.Threading.CancellationToken token)
    {
        var declarations = type.SourceIn(compilation)
            .Select(reference => reference.GetSyntax(token))
            .OfType<TypeDeclarationSyntax>()
            .ToList();
        var primary = declarations.FirstOrDefault(d => d.ParameterList is not null);
        if (primary is null) return Enumerable.Empty<IParameterSymbol>();

        var model = compilation.GetSemanticModel(primary.SyntaxTree);
        var parameters = primary.ParameterList!.Parameters
            .Select(p => model.GetDeclaredSymbol(p, token))
            .OfType<IParameterSymbol>()
            .ToList();
        if (parameters.Count == 0) return Enumerable.Empty<IParameterSymbol>();

        var captured = new HashSet<IParameterSymbol>(SymbolEqualityComparer.Default);
        foreach (var declaration in declarations)
        {
            var declarationModel = compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var identifier in declaration.DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                if (!parameters.Any(p => p.Name == identifier.Identifier.ValueText)) continue;
                if (declarationModel.GetSymbolInfo(identifier, token).Symbol is not IParameterSymbol bound) continue;
                if (!parameters.Contains(bound, SymbolEqualityComparer.Default)) continue;
                if (RunsDuringConstruction(identifier)) continue;
                captured.Add(bound);
            }
        }

        return parameters.Where(p => captured.Contains(p));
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

    private static bool Prefetches(INamedTypeSymbol symbol) =>
        symbol.AllInterfaces.Any(i => i.ToDisplayString() == PrefetchInterface);

    /// <summary>
    /// The name the runtime gives the type's definition (<see cref="System.Type.FullName"/>): its
    /// namespace, its containing types joined by <c>+</c>, and the arity a generic one carries
    /// (<c>Shop.Grid`1</c>).
    /// </summary>
    private static string MetadataName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            name = outer.MetadataName + "+" + name;
        var space = type.ContainingNamespace;
        return space is null || space.IsGlobalNamespace ? name : space.ToDisplayString() + "." + name;
    }
}
