using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The pages the app routes with <c>app.MapPage&lt;T&gt;(…)</c>, read from its source (#2070). Nothing on such a class says it
/// is a page, and its constructor is the container's to call, as that of a <c>[Page]</c> is.
/// <para>
/// A route may be written through the app's own code, <c>static void Map&lt;T&gt;(…) =&gt; app.MapPage&lt;T&gt;(route)</c> or
/// <c>class Section&lt;T&gt;</c>, where the page is what that type parameter is given. So a type parameter that reaches
/// <c>MapPage</c> is followed (<see cref="RouteParameter"/>) to every place the sources give it a type, and through any other
/// type parameter found there in turn. The NAME of a method or a type is read, never its call: <c>Action&lt;…&gt; map =
/// Put&lt;Home&gt;;</c> routes <c>Home</c> too, and so does a base list that says <c>SectionBase&lt;Home&gt;</c>. A page the
/// build missed was built with nothing in the browser, and no diagnostic said so.
/// </para>
/// </summary>
internal static class PageRoutes
{
    /// <summary>The pages <paramref name="sources"/> route, each as <see cref="IdentityOf(INamedTypeSymbol)"/> names it.</summary>
    public static HashSet<string> Read(IReadOnlyList<(Compilation Compilation, SyntaxTree Tree)> sources)
    {
        var pages = new HashSet<string>(StringComparer.Ordinal);
        var models = new Dictionary<SyntaxTree, SemanticModel>();
        var implementations = new InterfaceImplementations(sources, ModelOf);
        var followed = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<RouteParameter>([RouteParameter.OfMapPage]);
        while (pending.TryDequeue(out var route))
            foreach (var (compilation, tree) in sources)
                foreach (var name in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>())
                {
                    // The name first, which costs nothing: a model is asked only about one that could be a route.
                    if (!route.Names.Contains(name.Identifier.ValueText)) continue;
                    switch (ModelOf(compilation, tree).GetSymbolInfo(name).Symbol is { } named ? route.GivenBy(named, implementations) : null)
                    {
                        case INamedTypeSymbol page:
                            pages.Add(IdentityOf(page));
                            break;
                        case ITypeParameterSymbol handed when RouteParameter.Of(handed) is { } further && followed.Add(further.Key):
                            pending.Enqueue(further);
                            break;
                    }
                }
        return pages;

        SemanticModel ModelOf(Compilation compilation, SyntaxTree tree) =>
            models.TryGetValue(tree, out var known) ? known : models[tree] = compilation.GetSemanticModel(tree);
    }

    /// <summary>A type by its assembly and its name: the page a route names and the class compiled may be symbols of
    /// two compilations, the app's and a referenced project's.</summary>
    public static string IdentityOf(INamedTypeSymbol type) =>
        $"{type.ContainingAssembly?.Name}|{type.OriginalDefinition.ToDisplayString()}";

    /// <summary>
    /// A method by where it is written, for the same reason, and by its assembly and its name where no source writes it.
    /// Two local functions of one name and signature read the same, so the name alone made one of them the other's router.
    /// </summary>
    public static string IdentityOf(IMethodSymbol method)
    {
        var definition = (method.ReducedFrom ?? method).OriginalDefinition;
        definition = definition.PartialDefinitionPart ?? definition;
        return definition.DeclaringSyntaxReferences.FirstOrDefault() is { } written
            ? $"{written.SyntaxTree.FilePath}|{written.Span.Start}"
            : $"{definition.ContainingAssembly?.Name}|{definition.ToDisplayString()}";
    }

    /// <summary>The method a call names, as written: <c>AddSingleton</c> in <c>services.AddSingleton&lt;T&gt;(…)</c> and in
    /// <c>services?.AddSingleton&lt;T&gt;(…)</c>.</summary>
    public static string? NameOf(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        SimpleNameSyntax name => name.Identifier.ValueText,
        _ => null,
    };
}
