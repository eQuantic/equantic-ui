using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// Semantic classifier of RUNTIME-PROVIDED type references — the single implementation behind every
/// emission path (components, state classes, static helpers). A referenced type routes to
/// <c>@equantic/runtime</c> when it lives in the shared vocabulary (<c>eQuantic.UI.Primitives</c>),
/// the shared component libraries (<c>eQuantic.UI.Components</c> and <c>eQuantic.UI.Charts</c>, whose
/// transpiled modules ship embedded in the runtime — this is also what disambiguates the deliberate name reuse against the
/// standard web components: the file's usings decide which type a name binds to), or carries
/// <c>[RuntimeProvided]</c>. Enums are tracked separately: they lower to camelCase member-name string
/// literals and must never be imported.
/// </summary>
public static class RuntimeProvidedTypeScanner
{
    /// <summary>Component-model base names — the emitter owns the emitted base class (e.g. the shared
    /// stateful shape swaps to <c>StatefulComponent</c>), so the sweep must not import them.</summary>
    private static readonly HashSet<string> ComponentModelBaseNames =
        new() { "UiComponent", "StatelessComponent", "StatefulComponent" };

    /// <summary>
    /// Members the COMPONENT MODEL gives every component, inherited from a base the standalone
    /// parse cannot see. They read exactly like an unqualified factory call — Capitalized, no
    /// receiver, not declared by the enclosing type — so without this fence `SetState(…)` was
    /// emitted as `UI.setState(…)`: the page mounted and no press ever changed anything.
    /// </summary>
    public static readonly HashSet<string> ComponentModelMemberNames = new() { "SetState" };

    /// <summary>
    /// The namespaces eqc treats as the SHARED VOCABULARY: the runtime mirrors their types one for
    /// one, their enums cross as string unions (<c>MainAlignValue</c>), and their records are built
    /// and copied the vocabulary's way. The visual vocabulary itself, and the three engines in assemblies
    /// of their own, the code editor's (docs/CODE-EDITOR-PLAN.md), the spreadsheet's (#185) and the mask's
    /// (#1966) — a component is written against all of them, and a page reaches them as the runtime's own
    /// classes.
    /// <para>
    /// ONE list, asked by every emission path. The question used to be spelled as a string compare
    /// against <c>"eQuantic.UI.Primitives"</c> in five places, and moving a single type out of that
    /// namespace would have changed what four of them emitted for it without any of them failing.
    /// </para>
    /// </summary>
    public static readonly IReadOnlyList<string> VocabularyNamespaces =
        ["eQuantic.UI.Primitives", "eQuantic.UI.Code", "eQuantic.UI.Sheet", "eQuantic.UI.Masking"];

    /// <summary>
    /// The assemblies whose types the runtime provides: the visual vocabulary, the three engines, the
    /// component library, the charts and the spreadsheet family. A namespace says where a type is declared, and any assembly
    /// can declare a type in one of these; what the runtime HAS is these assemblies' types, so a
    /// question about what it carries asks the assembly too (found in review, #418).
    /// <c>VocabularyInterfaceDefaultsTests</c> holds this list to the assemblies it reads.
    /// </summary>
    public static readonly IReadOnlyList<string> RuntimeAssemblies =
        ["eQuantic.UI.Primitives", "eQuantic.UI.Code", "eQuantic.UI.Sheet", "eQuantic.UI.Masking", "eQuantic.UI.Components",
            "eQuantic.UI.Charts", "eQuantic.UI.Spreadsheets"];

    /// <summary>Whether <paramref name="ns"/> is one of the <see cref="VocabularyNamespaces"/> or
    /// nested inside one — never merely a longer name that starts the same way.</summary>
    public static bool IsVocabularyNamespace(string ns)
    {
        foreach (var root in VocabularyNamespaces)
        {
            if (ns == root || ns.StartsWith(root + ".", StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>
    /// Whether <paramref name="ns"/> is one whose twins this compiler WRITES: every runtime-provided
    /// namespace but the visual vocabulary's own. The two engines, the component library and the
    /// charts are transpiled whole, so each class and struct in them is a real JavaScript class built
    /// by this compiler's rules (a struct zero-constructs, a class answers <c>instanceof</c>). The
    /// visual vocabulary is not: many of its twins are written by hand, and a rule that holds for an
    /// emitted twin is a guess about a hand-written one.
    /// </summary>
    public static bool IsTranspiledNamespace(string ns) =>
        IsRuntimeProvidedNamespace(ns)
        && ns != "eQuantic.UI.Primitives"
        && !ns.StartsWith("eQuantic.UI.Primitives.", StringComparison.Ordinal);

    public static bool IsRuntimeProvidedNamespace(string ns) =>
        IsVocabularyNamespace(ns)
        || ns == "eQuantic.UI.Components"
        || ns.StartsWith("eQuantic.UI.Components.")
        // The chart library: a second shared component library, embedded in the runtime the same way
        // (docs/CHARTS-PLAN.md) — a page that names BarChart imports it from the runtime.
        || ns == "eQuantic.UI.Charts"
        || ns.StartsWith("eQuantic.UI.Charts.")
        // The spreadsheet family: a third, embedded the same way (docs/SPREADSHEET-PLAN.md).
        || ns == "eQuantic.UI.Spreadsheets"
        || ns.StartsWith("eQuantic.UI.Spreadsheets.");

    /// <summary>
    /// The name the runtime exports <paramref name="type"/> under for the way a module uses it, which is what the
    /// module imports. One vocabulary type crosses under two names: the context a component builds with is
    /// <c>ComponentContext</c> in C#, and the runtime exports an interface for it, <c>BuildContext</c>, which
    /// every ANNOTATION of it is written with, and the class itself, <c>ComponentContext</c>, which a VALUE use
    /// is written with: a construction or a static member. Imported by its C# name alone, a helper that took the
    /// context imported nothing its annotation named, and a seed that imported <c>BuildContext</c> into every
    /// module clashed with an app's own class of that name (found by Copilot reviewing #653). Imported by its
    /// annotation's name alone, a module that constructed one named nothing its construction wrote, and the
    /// element engine's first build threw a <c>ReferenceError</c> (#1475).
    /// </summary>
    /// <param name="type">The type a module names.</param>
    /// <param name="asValue">Whether the module uses it as a value (<see cref="IsValueUse"/>) rather than as an
    /// annotation.</param>
    internal static string ExportedName(INamedTypeSymbol type, bool asValue) =>
        !asValue && type is { Name: "ComponentContext", ContainingNamespace: { } ns }
        && ns.ToDisplayString() == "eQuantic.UI.Primitives"
            ? "BuildContext"
            // A nested type crosses as its twin, named by its owner (#584): `CodeBlock$CodeMetrics`.
            : type.TwinReference();

    /// <summary>
    /// Whether <paramref name="name"/>, bound to <paramref name="symbol"/>, uses its type as a VALUE, which a module
    /// writes under the type's class rather than under an annotation's name, as the bound tree says: the type of a
    /// construction (an <see cref="IObjectCreationOperation"/>, or an <see cref="IInvalidOperation"/> where the
    /// constructor is out of the compilation's reach), the name of a constructor or of a static method
    /// called through <c>using static</c>, which binds to the method, and the receiver of a static member read or
    /// called through the type's name, whose member is static.
    /// </summary>
    private static bool IsValueUse(SimpleNameSyntax name, ISymbol? symbol, SemanticModel model)
    {
        if (symbol is IMethodSymbol) return true;
        // The name as written, qualified or not: `ComponentContext`, `Primitives.ComponentContext`, which is a
        // qualified name in a type's place and a member access in an expression's.
        SyntaxNode written = name;
        while (written.Parent is QualifiedNameSyntax qualified && qualified.Right == written
               || written.Parent is MemberAccessExpressionSyntax qualifying && qualifying.Name == written)
            written = written.Parent;
        try
        {
            return written.Parent switch
            {
                // A construction binds an IObjectCreationOperation, or an IInvalidOperation where the constructor is
                // one the compilation cannot reach: the element engine builds its context through ComponentContext's
                // internal constructor, which a compilation outside the vocabulary's assembly sees as inaccessible.
                // Either way the twin writes `new ComponentContext(…)`.
                ObjectCreationExpressionSyntax creation when creation.Type == written =>
                    model.GetOperation(creation) is IObjectCreationOperation or IInvalidOperation,
                // A member the access binds, or every candidate of an overload it could not settle alone.
                MemberAccessExpressionSyntax access when access.Expression == written => StaticMember(model.GetSymbolInfo(access)),
                _ => false,
            };
        }
        catch (ArgumentException)
        {
            return false;
        }

        static bool StaticMember(SymbolInfo bound) =>
            bound.Symbol is { } member ? member.IsStatic : bound.CandidateSymbols is [_, ..] candidates && candidates.All(candidate => candidate.IsStatic);
    }

    /// <summary>Walks every identifier under <paramref name="root"/>, resolving symbols through
    /// <paramref name="model"/>, and buckets runtime-provided type names, enum type names, and —
    /// when <paramref name="appTypes"/> is supplied — APP-LEVEL types declared in this compilation's
    /// own source.
    ///
    /// That third bucket exists for the same reason the runtime-provided one does (see
    /// TypeScriptEmitter's "SOURCE, not just a filter" note): a type reached only through a STATIC
    /// MEMBER (<c>Brand.Violet</c>, <c>Copy.Title</c>) is invisible to the syntactic collectors, so
    /// without it the emitted module references a name it never imports and throws
    /// "&lt;Type&gt; is not defined" in the browser — with NO build error. Instantiated types
    /// (<c>new View()</c>) were already covered; static access was the hole.
    /// </summary>
    /// <param name="root">The tree to scan.</param>
    /// <param name="model">The semantic model that binds the names in it.</param>
    /// <param name="asComponent">Whether <paramref name="root"/> is a component's declaration. The scan
    /// reads what crosses and nothing else (<see cref="Parser.ComponentParser.StaysOnTheServer"/>): a
    /// <c>[ServerOnly]</c> member names nothing a module imports or refuses, nor does a component's
    /// <c>[ServerAction]</c> body, whose twin is a stub. A host-only type a Server Action read was
    /// refused as a type position of the page (EQ2010), though no browser ever runs that code (#816).</param>
    /// <param name="runtimeProvided">Collects the types the runtime exports, which the module imports.</param>
    /// <param name="enumTypes">Collects the enums seen, whose members lower differently.</param>
    /// <param name="appTypes">Collects the app's OWN types, which get a sibling module each.</param>
    /// <param name="hostOnly">
    /// Where a HOST-ONLY runtime-provided type was named, when the caller can report it. Those
    /// types are kept OUT of <paramref name="runtimeProvided"/>: the runtime ships no export for
    /// them, so importing the name is the hydration failure the fence exists to prevent.
    /// <para>
    /// A type POSITION is the eighth way to name a symbol, and the one no expression strategy can
    /// see — `public Matrix2D Placement { get; init; }` on a component compiled, emitted
    /// `import { Matrix2D } from "@equantic/runtime"`, and took the page down. Measured. The other
    /// seven are counted in <c>HostOnlySymbolExtensions</c>.
    /// </para>
    /// </param>
    public static void Collect(SyntaxNode root, SemanticModel model, bool asComponent,
        ISet<string> runtimeProvided, ISet<string> enumTypes, ISet<string>? appTypes = null,
        IDictionary<string, SyntaxNode>? hostOnly = null)
    {
        var crossing = root.DescendantNodes(node => !Parser.ComponentParser.StaysOnTheServer(node, asComponent, model)
            && !(node is InvocationExpressionSyntax invocation && invocation.IsNameOf(model))).ToList();

        // A type the vocabulary declares [ServerOnly] ships no runtime export, so its NAME must not
        // reach the import list — and where it was written is what the caller needs to report it.
        static bool IsFenced(INamedTypeSymbol type) => type.IsHostOnly();

        void Fence(INamedTypeSymbol type, SyntaxNode at)
        {
            if (hostOnly is not null && !hostOnly.ContainsKey(type.ToDisplayString()))
                hostOnly[type.ToDisplayString()] = at;
        }


        // A `with` on a vocabulary record REBUILDS through the constructor —
        // `theme.Type(role) with { Size = 15 }` emits `new TypeStyle({ … })` — and the name it
        // constructs appears NOWHERE in the source, so no identifier sweep can find it. Same hole
        // the target-typed `new(...)` had, and the same symptom: "TypeStyle is not defined", with
        // no build error.
        foreach (var with in crossing.OfType<WithExpressionSyntax>())
        {
            ITypeSymbol? rebuilt;
            try { rebuilt = model.GetTypeInfo(with).Type; }
            catch { continue; }
            if (rebuilt is not INamedTypeSymbol { Name.Length: > 0 } named) continue;

            var rebuiltNamespace = named.ContainingNamespace?.ToDisplayString() ?? string.Empty;
            if (IsRuntimeProvidedNamespace(rebuiltNamespace))
            {
                // A rebuild is a construction.
                if (IsFenced(named)) Fence(named, with);
                else runtimeProvided.Add(ExportedName(named, asValue: true));
            }
            else if (appTypes is not null && named.Locations.Any(l => l.IsInSource))
                appTypes.Add(named.TwinReference());
        }

        // A SIMPLE name, generic ones included: `ServerTopic<Quote>` is a GenericNameSyntax, and a generic
        // vocabulary type walked past as an identifier was imported from a sibling module nothing writes.
        foreach (var identifier in crossing.OfType<SimpleNameSyntax>())
        {
            ISymbol? symbol;
            try { symbol = model.GetSymbolInfo(identifier).Symbol; }
            catch { continue; }

            // `new Text(...)` resolves the identifier to the CONSTRUCTOR — take its containing type.
            // An UNQUALIFIED static call (`Column(...)` through `using static UI`) resolves to the
            // METHOD — the class the emission introduces (`UI.column(...)`) appears nowhere in the
            // source, so the method symbol is the only trail back to it. Reduced EXTENSION calls
            // stay excluded: they emit as instance calls (`node.centered()`), and importing their
            // C#-side static home would name an export the runtime never ships.
            var type = symbol as INamedTypeSymbol
                       ?? (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } ctorSymbol
                           ? ctorSymbol.ContainingType
                           : null)
                       ?? (symbol is IMethodSymbol
                           {
                               IsStatic: true, MethodKind: MethodKind.Ordinary, IsExtensionMethod: false,
                           } staticMethod
                           ? staticMethod.ContainingType
                           : null);
            if (type is null) continue;

            if (type.TypeKind == TypeKind.Enum)
            {
                enumTypes.Add(type.Name);
                continue;
            }

            // Interfaces exist only in the C# type system — they produce no JS value to import.
            if (type.TypeKind == TypeKind.Interface) continue;

            // A RESOURCE class is rewritten away (Track L D2): `SdkResources.Checked` leaves as
            // `$eq.str("SdkResources", "Checked")`, so the class ships no module to import — and
            // the name survives only INSIDE that string literal, which is exactly where the
            // emitters' "does the text name it?" filter cannot tell it from a real reference.
            if (ResourceClasses.IsResourceClass(type)) continue;

            if (ComponentModelBaseNames.Contains(type.Name))
            {
                // Only the BASE-LIST position is emitter-owned (the authoring bases are swapped at
                // emission). `UiComponent` legitimately surfaces in member signatures — the
                // reconciler's `AdoptConfig(UiComponent next)` — and the runtime exports it.
                var isBaseListUse = identifier.Ancestors().Any(a => a is BaseListSyntax);
                if (type.Name != "UiComponent" || isBaseListUse) continue;
            }

            var ns = type.ContainingNamespace?.ToDisplayString() ?? string.Empty;
            var isRuntimeProvided = IsRuntimeProvidedNamespace(ns)
                || type.GetAttributes().Any(a => a.AttributeClass?.Name == "RuntimeProvidedAttribute");
            if (isRuntimeProvided)
            {
                if (IsFenced(type)) Fence(type, identifier);
                else runtimeProvided.Add(ExportedName(type, IsValueUse(identifier, symbol, model)));
                continue;
            }

            // App-level types are the ones DECLARED IN SOURCE (framework and BCL types arrive as
            // metadata from referenced assemblies) — a semantic distinction, never a name list.
            // The emitter decides which of these actually became modules before importing them.
            if (appTypes is not null && type.Locations.Any(l => l.IsInSource))
                appTypes.Add(type is INamedTypeSymbol named ? named.TwinReference() : type.Name);
        }
    }
}
