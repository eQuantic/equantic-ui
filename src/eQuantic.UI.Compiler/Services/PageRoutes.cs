using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The pages the app routes with <c>app.MapPage&lt;T&gt;(…)</c>, read from its source (#2070). Nothing on such a class says it
/// is a page, and its constructor is the container's to call, as that of a <c>[Page]</c> is.
/// <para>
/// A route may be written through a method of the app's own, <c>static void Map&lt;T&gt;(…) =&gt; app.MapPage&lt;T&gt;(route)</c>, where
/// the page is what that method is called with: each such method is followed to its calls, and through any other that hands
/// it a type parameter in turn. Read at <c>MapPage</c> alone, the page it routes was built with nothing in the browser, and
/// no diagnostic said so.
/// </para>
/// </summary>
internal static class PageRoutes
{
    private const string RouteExtensions = "eQuantic.UI.Server.UIExtensions";
    private const string MapPage = "MapPage";

    /// <summary>The pages <paramref name="sources"/> route, each as <see cref="IdentityOf(INamedTypeSymbol)"/> names it.</summary>
    public static HashSet<string> Read(IReadOnlyList<(Compilation Compilation, SyntaxTree Tree)> sources)
    {
        var pages = new HashSet<string>(StringComparer.Ordinal);
        var routers = new HashSet<(string Method, int Parameter)>();
        var pending = new Queue<(string Name, string? Method, int Parameter)>([(MapPage, null, 0)]);
        while (pending.TryDequeue(out var router))
            foreach (var (compilation, tree) in sources)
            {
                SemanticModel? model = null;
                foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    // The name first, which costs nothing: a model is asked only about a call that could be a route.
                    if (NameOf(invocation) != router.Name) continue;
                    model ??= compilation.GetSemanticModel(tree);
                    if (model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol called) continue;
                    var method = called.ReducedFrom ?? called;
                    if (router.Method is null ? method.ContainingType?.ToDisplayString() != RouteExtensions : IdentityOf(method) != router.Method)
                        continue;
                    switch (called.TypeArguments.ElementAtOrDefault(router.Parameter))
                    {
                        case INamedTypeSymbol page:
                            pages.Add(IdentityOf(page));
                            break;
                        case ITypeParameterSymbol { DeclaringMethod: { } declaring } handed
                            when routers.Add((IdentityOf(declaring), handed.Ordinal)):
                            pending.Enqueue((declaring.Name, IdentityOf(declaring), handed.Ordinal));
                            break;
                    }
                }
            }
        return pages;
    }

    /// <summary>A type by its assembly and its name: the page a route names and the class compiled may be symbols of
    /// two compilations, the app's and a referenced project's.</summary>
    public static string IdentityOf(INamedTypeSymbol type) =>
        $"{type.ContainingAssembly?.Name}|{type.OriginalDefinition.ToDisplayString()}";

    private static string IdentityOf(IMethodSymbol method) =>
        $"{method.ContainingAssembly?.Name}|{method.OriginalDefinition.ToDisplayString()}";

    /// <summary>The method a call names, as written: <c>MapPage</c> in <c>app.MapPage&lt;T&gt;(…)</c> and in
    /// <c>app?.MapPage&lt;T&gt;(…)</c>.</summary>
    public static string? NameOf(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        SimpleNameSyntax name => name.Identifier.ValueText,
        _ => null,
    };
}
