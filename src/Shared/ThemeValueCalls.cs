using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// The calls that hand a theme a record or read one back, as the compilation binds them (#2464): the reads,
/// <c>AppThemeExtensions.Value&lt;T&gt;</c> and <c>ThemeValues.Get&lt;T&gt;</c>, whose type argument is the record,
/// and the calls that take records, <c>ThemeValues.Of</c>, <c>ThemeValues.With</c> and
/// <c>AppThemeExtensions.With</c>, whose parameter of objects holds them. Matched by symbol, so a method of
/// another type that shares a name is never one of them.
/// </summary>
/// <param name="values">The compilation's <c>ThemeValues</c>.</param>
/// <param name="extensions">The compilation's <c>AppThemeExtensions</c>.</param>
internal sealed class ThemeValueCalls(INamedTypeSymbol values, INamedTypeSymbol extensions)
{
    private readonly IMethodSymbol[] _reads =
    [
        .. extensions.GetMembers("Value").OfType<IMethodSymbol>().Where(method => method.Arity == 1),
        .. values.GetMembers("Get").OfType<IMethodSymbol>().Where(method => method.Arity == 1),
    ];

    private readonly IMethodSymbol[] _takes =
    [
        .. values.GetMembers("Of").OfType<IMethodSymbol>(),
        .. values.GetMembers("With").OfType<IMethodSymbol>(),
        .. extensions.GetMembers("With").OfType<IMethodSymbol>(),
    ];

    /// <summary>Whether <paramref name="method"/> reads a record by its type argument.</summary>
    public bool Reads(IMethodSymbol method) => Among(_reads, method);

    /// <summary>Whether <paramref name="method"/> takes records.</summary>
    public bool Takes(IMethodSymbol method) => Among(_takes, method);

    /// <summary>Whether <paramref name="parameter"/>, of a method that takes records, is the one that holds them: its
    /// type is a sequence of objects, an array or a list, which a record of any type converts to.</summary>
    public bool TakesRecords(IParameterSymbol? parameter) => parameter?.Type switch
    {
        IArrayTypeSymbol array => array.ElementType.SpecialType == SpecialType.System_Object,
        INamedTypeSymbol { TypeArguments.Length: 1 } list => list.TypeArguments[0].SpecialType == SpecialType.System_Object,
        _ => false,
    };

    private static bool Among(IMethodSymbol[] methods, IMethodSymbol method)
    {
        var definition = (method.ReducedFrom ?? method).OriginalDefinition;
        return methods.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, definition));
    }
}
