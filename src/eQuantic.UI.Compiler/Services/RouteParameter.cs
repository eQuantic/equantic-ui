using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A type parameter whose type is routed as a page (<see cref="PageRoutes"/>): <c>MapPage</c>'s own, and each one of the
/// app's that is handed to it, whether a method declares it or a type does.
/// </summary>
internal sealed class RouteParameter
{
    private const string RouteExtensions = "eQuantic.UI.Server.UIExtensions";

    /// <summary><c>MapPage</c>'s own, which every route ends in.</summary>
    public static readonly RouteParameter OfMapPage = new("MapPage", ["MapPage"], [], null, 0);

    /// <summary>The method that declares it and every one that method overrides: a call through any of them runs it. Empty
    /// where a type declares it.</summary>
    private readonly HashSet<string> _methods;

    /// <summary>The type that declares it, or null where a method does.</summary>
    private readonly string? _type;
    private readonly int _ordinal;

    private RouteParameter(string declaring, IReadOnlyCollection<string> names, HashSet<string> methods, string? type, int ordinal)
    {
        Key = $"{declaring}|{ordinal}";
        Names = names;
        _methods = methods;
        _type = type;
        _ordinal = ordinal;
    }

    /// <summary>The names a place that gives it a type is written with.</summary>
    public IReadOnlyCollection<string> Names { get; }

    /// <summary>What tells it from every other.</summary>
    public string Key { get; }

    /// <summary><paramref name="parameter"/>, or null for one the build has no declaration of.</summary>
    public static RouteParameter? Of(ITypeParameterSymbol parameter)
    {
        if (parameter.DeclaringMethod is { } method)
        {
            var overridden = new HashSet<string>(StringComparer.Ordinal);
            for (var each = method; each is not null; each = each.OverriddenMethod) overridden.Add(PageRoutes.IdentityOf(each));
            // `void IRouter.Route<T>(…)` is called by the interface's name for it.
            return new RouteParameter(PageRoutes.IdentityOf(method), [method.ExplicitInterfaceImplementations.FirstOrDefault()?.Name ?? method.Name],
                overridden, null, parameter.Ordinal);
        }
        if (parameter.DeclaringType is not { } type) return null;
        // An extension block has no name to be written with: its members are what a caller writes.
        var names = type.IsExtension ? type.GetMembers().Select(member => member.Name).ToHashSet(StringComparer.Ordinal) : [type.Name];
        var declaring = PageRoutes.IdentityOf(type);
        return new RouteParameter(declaring, names, [], declaring, parameter.Ordinal);
    }

    /// <summary>The type <paramref name="named"/>, a method or a type a source names, gives this parameter, or null where it
    /// gives it none.</summary>
    public ITypeSymbol? GivenBy(ISymbol named, InterfaceImplementations implementations)
    {
        if (named is IMethodSymbol method && _type is null) return Runs(method, implementations) ? method.TypeArguments.ElementAtOrDefault(_ordinal) : null;
        for (var type = named as INamedTypeSymbol ?? named.ContainingType; type is not null; type = type.ContainingType)
            if (_type is not null && PageRoutes.IdentityOf(type) == _type)
                return type.TypeArguments.ElementAtOrDefault(_ordinal);
        return null;
    }

    /// <summary>Whether a call of <paramref name="method"/> may run the method that declares this parameter.</summary>
    private bool Runs(IMethodSymbol method, InterfaceImplementations implementations) =>
        ReferenceEquals(this, OfMapPage)
            ? method.ContainingType?.ToDisplayString() == RouteExtensions
            : _methods.Contains(PageRoutes.IdentityOf(method)) || _methods.Overlaps(implementations.Of(method));
}
