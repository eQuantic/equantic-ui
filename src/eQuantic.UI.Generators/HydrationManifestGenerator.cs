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
/// What a component carries, and what in its code would be lost on the way, is one rule
/// (<see cref="ComponentDescription"/>), and this writes its answer for each component the compilation declares: what
/// would be lost fails the build with EQ2114 or EQ2117. A PAGE is a type with <c>[Page]</c>, or one an app routes with
/// <c>MapPage&lt;T&gt;</c>. A type is named by its metadata name, so a private nested component is described too.
/// </para>
/// <para>
/// A base that another project declares reaches this compilation as an assembly, whose private members are not in it.
/// What it holds is described by eqc, which reads that project's source and asks the same rule (#2958), and the server
/// joins the two.
/// </para>
/// <para>
/// Beside what crosses, one <c>[assembly: HandedMember(...)]</c> per member the component's parent hands it, by the rule
/// eqc writes them on the twin with (<see cref="HandedMembers"/>): what a component test knows a component by (#2726).
/// </para>
/// </summary>
[Generator]
public sealed class HydrationManifestGenerator : IIncrementalGenerator
{
    private const string RouteExtensions = "eQuantic.UI.Server.UIExtensions";
    private const string Attribute = "global::eQuantic.UI.Primitives.HydratedMember";
    private const string Kind = "global::eQuantic.UI.Primitives.HydratedMemberKind";
    private const string HandedAttribute = "global::eQuantic.UI.Primitives.HandedMember";

    internal static readonly DiagnosticDescriptor ServerValueEscapes = Descriptor(BoundaryRule.ServerValueEscapes);
    internal static readonly DiagnosticDescriptor HostHandFilledIn = Descriptor(BoundaryRule.HostHandFilledIn);

    private static DiagnosticDescriptor Descriptor(BoundaryRule rule) =>
        new(rule.Code, rule.Title, rule.Message, "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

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

    /// <summary>One crossing value: the type declaring the member, the member, its kind, its projection.</summary>
    private sealed class Entry(CarriedMember carried)
    {
        public string DeclaringType { get; } = carried.DeclaringType;
        public string Member { get; } = carried.Name;
        public string Kind { get; } = carried.Kind;
        /// <summary>Null when the value crosses whole.</summary>
        public string? Projection { get; } = carried.Projection;
    }

    /// <summary>What one class carries and is handed, and where its code breaks the boundary, in one of its two roles.</summary>
    private sealed class Side(ComponentDescription description, bool isPage)
    {
        public IReadOnlyList<Entry> Entries { get; } = description.Carried(isPage).Select(carried => new Entry(carried))
            .OrderBy(entry => entry.DeclaringType, System.StringComparer.Ordinal)
            .ThenBy(entry => entry.Member, System.StringComparer.Ordinal)
            .ToList();

        public IReadOnlyList<(string Declaring, string Member)> Handed { get; } = description.Handed(isPage)
            .Select(member => (Declaring: member.ContainingType.MetadataFullName(), Member: member.Name))
            .Distinct()
            .OrderBy(handed => handed.Declaring, System.StringComparer.Ordinal)
            .ThenBy(handed => handed.Member, System.StringComparer.Ordinal)
            .ToList();

        public IReadOnlyList<(DiagnosticDescriptor Rule, BoundaryStop Stop)> Broken { get; } = description.Filled(isPage)
            .Select(filled => (HostHandFilledIn, filled.Stop))
            .Concat(description.Escapes(isPage).Select(stop => (ServerValueEscapes, stop)))
            .ToList();
    }

    /// <summary>
    /// One class, as any component and as a page. Whether it IS a page is known only once
    /// every <c>MapPage&lt;T&gt;</c> of the app has been read, so both answers are kept until then.
    /// </summary>
    private sealed class Described(ComponentDescription description)
    {
        public string Component { get; } = description.Component.MetadataFullName();
        public bool IsPage { get; } = FactorySurface.IsPage(description.Component);
        public bool Prefetches { get; } = description.Prefetches;
        /// <summary>Whether it loads and a base of another project may keep what it loaded, where this cannot see it.</summary>
        public bool LoadsInAnother { get; } = description.Prefetches && StandsOnAnother(description.Component);
        public Side AsComponent { get; } = new(description, isPage: false);
        public Side AsPage { get; } = new(description, isPage: true);
    }

    private static bool StandsOnAnother(INamedTypeSymbol component)
    {
        for (var type = component.BaseType; type is not null && type.ContainingAssembly?.Name != "eQuantic.UI.Primitives"; type = type.BaseType)
            if (!SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, component.ContainingAssembly))
                return true;
        return false;
    }

    private static string? Routed(GeneratorSyntaxContext ctx, System.Threading.CancellationToken token) =>
        ctx.SemanticModel.GetSymbolInfo(ctx.Node, token).Symbol is IMethodSymbol { TypeArguments.Length: 1 } route
        && route.ContainingType?.ToDisplayString() == RouteExtensions
        && route.TypeArguments[0] is INamedTypeSymbol page
            ? page.MetadataFullName()
            : null;

    private static Described? Describe(GeneratorSyntaxContext ctx, System.Threading.CancellationToken token) =>
        ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, token) is INamedTypeSymbol symbol
        && ComponentDescription.Of(symbol, mayBePage: true, new CompilationSource(ctx.SemanticModel.Compilation), token) is { } description
            ? new Described(description)
            : null;

    private static void Emit(SourceProductionContext spc, ImmutableArray<Described?> all, ImmutableArray<string?> routed)
    {
        var pages = new HashSet<string>(routed.Where(name => name is not null)!, System.StringComparer.Ordinal);
        // A partial class is met once per declaration, and each says the same.
        var described = all.Where(component => component is not null).Select(component => component!)
            .GroupBy(component => component.Component, System.StringComparer.Ordinal)
            .Select(declarations => declarations.First())
            .OrderBy(component => component.Component, System.StringComparer.Ordinal)
            .Select(component => (component.Component, component.Prefetches, component.LoadsInAnother,
                Side: component.IsPage || pages.Contains(component.Component) ? component.AsPage : component.AsComponent))
            .ToList();

        // The components that derive from one base each met the stops in it.
        var reported = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (var (rule, stop) in described.SelectMany(component => component.Side.Broken))
            if (reported.Add($"{stop.Location.SourceTree?.FilePath}:{stop.Location.SourceSpan}:{stop.Value}:{stop.Reason}"))
                spc.ReportDiagnostic(Diagnostic.Create(rule, stop.Location, stop.Page, stop.Value, stop.Expression, stop.Reason));

        if (!described.Any(component => component.Prefetches || component.Side.Entries.Count > 0)) return;

        var source = new StringBuilder();
        source.AppendLine("// <auto-generated/>");
        source.AppendLine("// What each component carries from its server render to the browser. The server writes a page's");
        source.AppendLine("// state from these entries, and eqc writes each twin's adoption from them. A HandedMember is");
        source.AppendLine("// what a component's parent hands it, which a component test knows it by. The mark says the components");
        source.AppendLine("// were read, so one with no entry has nothing that crosses.");
        source.AppendLine($"[assembly: global::System.Reflection.AssemblyMetadataAttribute(\"{ManifestMark.Key}\", \"written\")]");
        foreach (var component in described)
            foreach (var entry in component.Side.Entries)
                source.AppendLine(
                    $"[assembly: {Attribute}(\"{component.Component}\", \"{entry.DeclaringType}\", "
                    + $"\"{entry.Member}\", {Kind}.{entry.Kind}"
                    + (entry.Projection is null ? "" : $", Projection = \"{entry.Projection}\"")
                    + ")]");
        // Said of what something crosses to, as eqc writes it on a twin that adopts something.
        foreach (var component in described.Where(component => component.LoadsInAnother || component.Side.Entries.Count > 0))
            foreach (var (declaring, member) in component.Side.Handed)
                source.AppendLine($"[assembly: {HandedAttribute}(\"{component.Component}\", \"{declaring}\", \"{member}\")]");

        spc.AddSource("HydrationManifest.g.cs", source.ToString());
    }
}
