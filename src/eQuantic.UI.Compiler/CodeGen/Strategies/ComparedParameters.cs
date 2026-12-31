using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The type parameters whose values generic code compares with each other, by <c>IComparable&lt;T&gt;.CompareTo</c> (#3290) or in a
/// sorted collection it makes of them (#3314), and the types that may stand for one.
/// <para>
/// JavaScript is handed no type argument, so the runtime orders two such values by what each shows it is (<c>comparedTo</c>,
/// <c>utils/ordering.ts</c>): a number, a text, a date, an object by its own <c>compareTo</c>. A <c>char</c> and a <c>Guid</c> are
/// texts here, and so is an enum's member, in a tuple: inside the generic code nothing tells them from a <c>string</c>, whose order is
/// the culture's. So the code that closes the parameter over one, which does know it, is refused there, and the generic code builds for
/// every other type. <see cref="GenericCode"/> reads what the code does, and this says which types it may do it with.
/// </para>
/// </summary>
internal static class ComparedParameters
{
    /// <summary>Whether <paramref name="method"/> is <c>IComparable&lt;T&gt;</c>'s <c>CompareTo</c>.</summary>
    internal static bool IsCompareTo(IMethodSymbol method) =>
        method is { Name: nameof(IComparable.CompareTo), ContainingType: { MetadataName: "IComparable`1", ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true } } };

    /// <summary>
    /// The order handed to the browser with two values of <paramref name="compared"/>, as the JavaScript that names it: a <c>char</c>'s
    /// and a <c>Guid</c>'s, which no value shows, and one for each item of a tuple that holds such an item, a value held as an
    /// <c>object</c> or one that does not compare. Null where the values show it.
    /// </summary>
    internal static string? OrderOf(ITypeSymbol compared) =>
        IsAText(compared) ? "'value'" : compared is INamedTypeSymbol { IsTupleType: true } ? OrderOfAnItem(compared) : null;

    private static string? OrderOfAnItem(ITypeSymbol type)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is INamedTypeSymbol { IsTupleType: true } tuple)
        {
            var items = tuple.TupleElements.Select(item => OrderOfAnItem(item.Type)).ToList();
            return items.All(item => item is null) ? null : $"[{string.Join(", ", items.Select(item => item ?? "undefined"))}]";
        }
        // What stands for a type parameter is asked where it is closed.
        return IsOrdered(value) ? null : ValueOrdering.OfACollection(value);
    }

    /// <summary>Why two values of <paramref name="compared"/> cannot be compared through <c>IComparable&lt;T&gt;</c>, or null where they
    /// can: one of .NET's types the browser has no order for (a <c>Half</c>, a <c>Version</c>), alone or in a tuple. A type of the app's
    /// own is compared with by code of the app's, which is handed it as it is.</summary>
    internal static string? WhyUnordered(ITypeSymbol compared) => WithNoOrder(compared) is not { } part ? null
        : $"Two '{compared.ToDisplayString()}' are compared here, and the browser has no order for a '{part.ToDisplayString()}'. "
            + "Compare what the page reads of each, or compare them in a [ServerAction].";

    private static ITypeSymbol? WithNoOrder(ITypeSymbol type)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is INamedTypeSymbol { IsTupleType: true } tuple) return tuple.TupleElements.Select(item => WithNoOrder(item.Type)).FirstOrDefault(part => part is not null);
        return value is ITypeParameterSymbol || ValueOrdering.OfACollection(value) is not null ? null : value;
    }

    /// <summary>Why <paramref name="closed"/> cannot be closed as <paramref name="handed"/> says, or null where it can: a <c>Comparison&lt;T&gt;</c>
    /// it is handed beside the type is what compares them where the code asks whether it has one.</summary>
    internal static string? Unordered(ISymbol closed, IEnumerable<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)> handed, ISymbol code, string functions, Compilation compilation)
    {
        foreach (var (parameter, argument) in handed)
        {
            var (isOrdered, comparesItself) = (IsOrdered(argument), argument is ITypeParameterSymbol || ComparesItself(argument));
            if (isOrdered && comparesItself) continue;
            var how = GenericCode.With(parameter, code, functions, compilation) & Does.Compares;
            var (by, name) = (closed.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat), GenericCode.Named(argument));
            if (how.HasFlag(Does.ComparesAlone) && !comparesItself)
                return $"'{by}' compares two '{name}' by a cast to 'IComparable<{name}>', which a '{name}' is not: .NET throws there, and the browser, "
                    + $"which carries no type arguments at run time, would compare them. Take a 'Comparison<{parameter.Name}>' beside the values and call that.";
            if (isOrdered || how == Does.Nothing || how == Does.ComparesByDefault && IsAskedWhatItIs(argument)) continue;
            return $"'{by}' compares two '{name}' through its type parameter "
                + $"'{parameter.Name}', and the browser carries no type arguments at run time: nothing there tells {Held(argument)}. "
                + (how == Does.ComparesByDefault
                    ? $"Keep the values in a 'List<{parameter.Name}>' and sort it by a 'Comparison<{parameter.Name}>' taken beside them"
                    : $"Take a 'Comparison<{parameter.Name}>' beside the values and call that") + ", or hand it a type of your own that writes its CompareTo.";
        }

        return null;
    }

    /// <summary>Why a value of the type is not known for what it is.</summary>
    private static string Held(ITypeSymbol argument) => (argument.UnwrapNullable() ?? argument) switch
    {
        { SpecialType: SpecialType.System_Char } => "a char, held as a text, from a string, which orders in the current culture",
        INamedTypeSymbol { IsTupleType: true } => "what each of its items is",
        { TypeKind: TypeKind.Enum } => "an enum's member, held as its name, from a string, whose order is no order of its values",
        var value when value.IsNamed("System.Guid") => "a Guid, held as its text, from a string, which orders in the current culture",
        _ => $"how a '{GenericCode.Named(argument)}' orders",
    };

    /// <summary>Whether two values of the type order inside generic code as they do in .NET, by what each is.</summary>
    private static bool IsOrdered(ITypeSymbol type)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is ITypeParameterSymbol) return true;
        if (value is INamedTypeSymbol { IsTupleType: true } tuple) return tuple.TupleElements.All(item => IsOrdered(item.Type));
        return (value.TypeKind != TypeKind.Enum || value.IsFlagsEnum()) && !IsAText(value)
            && ValueOrdering.OfAKey(value) is "'value'" or "'real'" or "'text'" or "'comparable'";
    }

    /// <summary>Whether .NET's default comparer asks each value of the type what it is, or throws for two of them, which the browser does too.</summary>
    private static bool IsAskedWhatItIs(ITypeSymbol type) => ValueOrdering.OfACollection(type) is "'boxed'" or "'reference'" or "'uncomparable'";

    /// <summary>Whether the browser holds the value as a text that orders by its code units, not in the culture.</summary>
    private static bool IsAText(ITypeSymbol type) => type.SpecialType == SpecialType.System_Char || type.IsNamed("System.Guid");

    private static bool ComparesItself(ITypeSymbol type) =>
        type.AllInterfaces.Any(contract => contract.MetadataName == "IComparable`1" && ValueOrdering.IsAskedOf(contract, type));

    /// <summary>The type of what a sorted collection made here keeps in order, by its default comparer: any other is refused where the
    /// collection is made (EQ2007). Null for any other node.</summary>
    internal static ITypeSymbol? KeptInOrder(SyntaxNode node, SemanticModel model)
    {
        if (node is not (BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax)) return null;
        return model.GetOperation(node)?.Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "SortedSet`1" or "SortedDictionary`2" or "SortedList`2" } made
            && made.ContainingNamespace.ToDisplayString() == "System.Collections.Generic" ? made.TypeArguments[0] : null;
    }
}
