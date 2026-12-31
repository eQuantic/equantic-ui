using eQuantic.UI.Compiler.CodeGen.Ir;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// A collection C# hands on as a sequence of a base of what it holds, a <c>SortedSet&lt;Card&gt;</c> as an <c>IEnumerable&lt;object&gt;</c>.
/// .NET's <c>ICollection&lt;T&gt;</c> is of one type alone, so LINQ's <c>Contains</c>, which asks a source that is one of the type asked,
/// walks such a collection. Its value says nothing of what it holds in the browser, unless its class declares it
/// (<see cref="InterfaceTests.DeclaredBy"/>), so it keeps the name where its static type stops saying it (#3315).
/// </summary>
internal static class SequenceOfABase
{
    /// <summary>
    /// The type of what a value of <paramref name="from"/> holds, where <paramref name="to"/> is a sequence of a base of it, or null
    /// for any other conversion. An array and a list are walked either way.
    /// </summary>
    internal static ITypeSymbol? ItemNoLongerSaid(ITypeSymbol? from, ITypeSymbol? to) =>
        to is INamedTypeSymbol { TypeKind: TypeKind.Interface, IsGenericType: true } && Boxing.IsCollection(to) && !ContainsStrategy.IsArray(from)
        && to.GetEnumerableElementType() is { } asked && from.GetEnumerableElementType() is { } item
        && !SymbolEqualityComparer.Default.Equals(item, asked) ? item : null;

    /// <summary><c>$eq.sequenceOf(value, 'App.Card')</c>: the value, which keeps the name of what it is a collection of.</summary>
    internal static JsExpr Kept(ITypeSymbol item, JsExpr sequence, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.SequenceOf), sequence, JsExpr.Literal(JsStringLiteral.Quote(ReflectionName.Of(item))));
    }
}
