using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The <c>Equals</c> a comparison runs on the value it compares, where the code names none (#3278): <c>==</c> over two records, the
/// call a collection finds a value by, a record's own <c>Equals</c> named by a method group. The type compared is asked alone, its own
/// <c>Equals</c> and the ones it inherits. What its parts are compared by is not read here.
/// </summary>
internal static class UnnamedEquality
{
    /// <summary>
    /// Refuses, at <paramref name="at"/>, a comparison of values of <paramref name="compared"/> that runs an <c>Equals</c> which stays on
    /// the server, and answers whether it did. A tuple is asked of each of its elements. A type's <c>IEquatable&lt;T&gt;</c> is asked first
    /// where <paramref name="equatable"/>, as the default comparer does. With <paramref name="ofAnyValue"/>, a value typed <c>object</c>, or
    /// by a type parameter constrained to nothing, is asked for each type it may be.
    /// </summary>
    internal static bool Refuses(ITypeSymbol? compared, bool equatable, SyntaxNode at, ConversionContext context, bool ofAnyValue = false)
    {
        var value = compared.UnwrapNullable() ?? compared;
        return value switch
        {
            null or IArrayTypeSymbol => false,
            INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.Any(element => Refuses(element.Type, equatable: true, at, context, ofAnyValue)),
            _ => (ofAnyValue || value.TypesItSays().Count > 0)
                && RunOn(value, equatable, context.SemanticModel?.Compilation ?? context.ProjectCompilation).Any(asked => asked.ReportIfHostOnly(at, context, value)),
        };
    }

    /// <summary>
    /// The typed <c>Equals</c> of the app's own that a comparison of two values of <paramref name="type"/> runs: the type's, and for a
    /// record that writes none the nearest one a base of it writes, which the <c>Equals</c> C# writes for each record calls. Null where
    /// C# wrote every one of them.
    /// </summary>
    internal static IMethodSymbol? WrittenFor(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType is { IsRecord: true } over ? over : null)
            if (ElementEquality.SelfMethod(at) is { } written) return written;
        return null;
    }

    /// <summary>The members the comparison binds, through which the fence finds the one a value behind the type answers with.</summary>
    private static IEnumerable<ISymbol> RunOn(ITypeSymbol value, bool equatable, Compilation? build)
    {
        // A type parameter is compared as the record it says it is, whichever of its heirs that is.
        var named = value as INamedTypeSymbol ?? value.TypesItSays().FirstOrDefault(said => said.IsRecord);
        if (named is not null && (equatable || named.IsRecord) && WrittenFor(named) is { } written) return [written];
        var ofObject = build?.GetSpecialType(SpecialType.System_Object).GetMembers(nameof(Equals)).Where(member => !member.IsStatic) ?? [];
        IMethodSymbol? overriding = null;
        for (var at = named; at is not null && overriding is null; at = at.BaseType)
            overriding = at.GetMembers(nameof(Equals)).OfType<IMethodSymbol>()
                .FirstOrDefault(method => method is { IsOverride: true, Parameters: [{ Type.SpecialType: SpecialType.System_Object }] });
        // The comparer of a type parameter is the type argument's, which asks its IEquatable<T>.
        var typed = equatable && value is ITypeParameterSymbol
            ? build?.GetTypeByMetadataName("System.IEquatable`1")?.Construct(value).GetMembers(nameof(Equals)) ?? [] : [];
        return (overriding is null ? ofObject : [overriding]).Concat(typed);
    }

    /// <summary>
    /// The type whose values a call of .NET's finds by their default equality, or null for a call that finds none so: what a list, an
    /// array, a queue, a stack and a linked list are searched for, what a set is made of and takes, a dictionary's key, what an operator of
    /// LINQ finds alike or keys by, a tuple's own <c>Equals</c>, and what the two guards over equality compare. A sorted collection finds
    /// by order (<see cref="ValueOrdering.OrderedBy"/>). The strategy of a call may have asked the type's own <c>Equals</c> first (<see
    /// cref="ElementEquality"/>), and what is refused there is not told again.
    /// </summary>
    internal static ITypeSymbol? ComparedBy(ISymbol called)
    {
        if (called.ContainingType is not { } home || called.Locations.Any(location => location.IsInSource)) return null;
        var kind = home.OriginalDefinition;
        if (home.IsTupleType && called.Name == nameof(Equals)) return home;
        switch ($"{kind.ContainingNamespace?.ToDisplayString()}.{kind.MetadataName}")
        {
            case "System.ArgumentOutOfRangeException" when called is IMethodSymbol { Name: "ThrowIfEqual" or "ThrowIfNotEqual", TypeArguments: [var guarded] }:
                return guarded;
            case "System.Collections.Generic.CollectionExtensions" when called is IMethodSymbol { Name: "GetValueOrDefault" or "TryAdd" or "Remove", TypeArguments: [var key, _] }:
                return key;
            case "System.Linq.Enumerable" when called is IMethodSymbol { Name: "Contains" or "Distinct" or "Union" or "Except" or "Intersect" or "SequenceEqual" or "ToHashSet"
                or "DistinctBy" or "UnionBy" or "ExceptBy" or "IntersectBy" or "GroupBy" or "ToDictionary" or "ToLookup"
                or "Join" or "GroupJoin" } finding:
                return finding.TypeArguments[finding.OriginalDefinition.TypeParameters.FirstOrDefault(parameter => parameter.Name == "TKey")?.Ordinal ?? 0];
            case "System.Array" or "System.MemoryExtensions" when called is IMethodSymbol { Name: "Contains" or "IndexOf" or "LastIndexOf" or "SequenceEqual", TypeArguments: [var sought] }:
                return sought;
            case "System.Collections.Generic.Dictionary`2" when called.Name == "ContainsValue":
                return home.TypeArguments[1];
            case "System.Collections.Generic.HashSet`1" or "System.Collections.Generic.Dictionary`2" when called is IMethodSymbol { MethodKind: MethodKind.Constructor }:
                return home.TypeArguments[0];
            case "System.Collections.Generic.HashSet`1" or "System.Collections.Generic.ISet`1" or "System.Collections.Generic.IReadOnlySet`1"
                or "System.Collections.Generic.Dictionary`2" or "System.Collections.Generic.IDictionary`2" or "System.Collections.Generic.IReadOnlyDictionary`2"
                when Takes(called, kind.TypeParameters[0]):
            case "System.Collections.Generic.List`1" or "System.Collections.Generic.IList`1" or "System.Collections.Generic.ICollection`1"
                or "System.Collections.Generic.Queue`1" or "System.Collections.Generic.Stack`1" or "System.Collections.Generic.LinkedList`1"
                when called.Name is "Contains" or "Find" or "FindLast" or "IndexOf" or "LastIndexOf" or "Remove" && Takes(called, kind.TypeParameters[0]):
                return home.TypeArguments[0];
            default:
                return null;
        }
    }

    /// <summary>Whether a member of a collection is given one of its elements, or its keys, or a sequence of them.</summary>
    internal static bool Takes(ISymbol called, ITypeParameterSymbol element) =>
        (called switch { IMethodSymbol method => method.OriginalDefinition.Parameters, IPropertySymbol property => property.OriginalDefinition.Parameters, _ => [] })
        .Any(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, element)
            || parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface, TypeArguments: [var one] } && SymbolEqualityComparer.Default.Equals(one, element));
}
