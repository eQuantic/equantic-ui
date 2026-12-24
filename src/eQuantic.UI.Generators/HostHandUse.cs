using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Generators;

/// <summary>
/// Where a component's server-only code fills in a hand of the host the component holds (<see cref="HostHandRule"/>).
///
/// <para>
/// A hand stays with the side that made it, so what <c>PrefetchAsync</c> writes into the server's (the text of an
/// editor's controller, a form's values, a node of the tree) would be drawn by the server and then be gone in the
/// browser, with a build that said nothing. Each such place is a stop, and a stop is EQ2117.
/// </para>
/// <para>
/// A read of what a hand answers fills in nothing: the page the navigator stands at, the text of an editor, how many
/// nodes a list holds.
/// </para>
/// <para>
/// It follows a hand by the names the code gives it (a local, a pattern's, a loop's, a query's lambda's) and into the private
/// methods only server-only code calls. It does not follow one that a method of the component's hands back, one under a name
/// that is given something else too, nor into a method the browser may call too, whose twin does the same there.
/// </para>
/// </summary>
internal static class HostHandUse
{
    /// <summary>The stops of <paramref name="component"/>, whose members <paramref name="hands"/> each hold one, and the
    /// member each concerns.</summary>
    public static IReadOnlyList<(ISymbol Hand, BoundaryStop Stop)> StopsOf(INamedTypeSymbol component, ISet<ISymbol> hands,
        Compilation compilation, CancellationToken token)
    {
        var stops = new List<(ISymbol, BoundaryStop)>();
        if (hands.Count == 0) return stops;
        foreach (var body in new ServerOnlyCode(component, compilation, token).Bodies())
        {
            var names = NamesOf(hands, body);
            foreach (var operation in body)
                if (TrailOf(operation, hands, names) is ({ } hand, { Fills: { } at }))
                    stops.Add((hand, new BoundaryStop(at.Syntax.GetLocation(), component.Name, hand.Name,
                        BoundaryStop.Quote(at.Syntax), Named(hand))));
        }
        return stops;
    }

    /// <summary>The names <paramref name="body"/> gives a hand the component holds, and the member each names, with a name given
    /// to a name. One that is given something else too may be that at any line, and is left alone.</summary>
    private static Dictionary<ISymbol, (ISymbol Hand, bool IsApart)> NamesOf(ISet<ISymbol> hands, IReadOnlyList<IOperation> body)
    {
        var writes = body.Select(Written).OfType<ILocalSymbol>().GroupBy(local => local, SymbolEqualityComparer.Default)
            .ToDictionary(local => local.Key!, local => local.Count(), SymbolEqualityComparer.Default);
        var names = new Dictionary<ISymbol, (ISymbol, bool)>(SymbolEqualityComparer.Default);
        for (var known = -1; known < names.Count;)
        {
            known = names.Count;
            foreach (var operation in body)
                if (TrailOf(operation, hands, names) is ({ } hand, var trail))
                    foreach (var name in trail.Names)
                        if (!names.ContainsKey(name.Symbol) && (writes.TryGetValue(name.Symbol, out var written) ? written : 0) == name.Writes)
                            names.Add(name.Symbol, (hand, name.IsApart));
        }
        return names;
    }

    /// <summary>The local <paramref name="operation"/> gives something, or null: one given nothing is given it by another
    /// line.</summary>
    private static ILocalSymbol? Written(IOperation operation) => operation switch
    {
        IVariableDeclaratorOperation { Initializer.Value: { } value } declared when !HandWrite.IsNothing(value) => declared.Symbol,
        ILocalReferenceOperation local when HandWrite.Of(local) is { } write
            && !(write is ISimpleAssignmentOperation given && HandWrite.IsNothing(given.Value)) => local.Local,
        _ => null,
    };

    /// <summary>The member of the component <paramref name="operation"/> reads or writes, by its own name or by one the code gave
    /// it, when it holds a hand, and what becomes of it there.</summary>
    private static (ISymbol Hand, HandTrail Trail)? TrailOf(IOperation operation, ISet<ISymbol> hands, Dictionary<ISymbol, (ISymbol Hand, bool IsApart)> names)
    {
        var symbol = operation switch
        {
            ILocalReferenceOperation local => local.Local,
            IParameterReferenceOperation parameter => parameter.Parameter,
            // Of the component itself, where an object's initializer writes that object's.
            IFieldReferenceOperation { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } } field => field.Field,
            IPropertyReferenceOperation { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } } property => property.Property,
            _ => (ISymbol?)null,
        };
        if (symbol is null) return null;
        if (names.TryGetValue(symbol, out var named)) return (named.Hand, HandTrail.From(operation, isNamed: true, named.IsApart));
        return hands.Contains(symbol.OriginalDefinition) ? (symbol, HandTrail.From(operation, isNamed: false, apart: false)) : null;
    }

    /// <summary>The hand's type as the message names it: a <c>CodeEditorController</c>, or a <c>Row, which holds a
    /// VisualNode,</c>.</summary>
    private static string Named(ISymbol hand)
    {
        var type = hand switch
        {
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            IParameterSymbol parameter => parameter.Type,
            _ => null,
        };
        var held = HostHandRule.HandIn(type);
        return HostHandRule.NamesInItself(type, held) ? NameOf(type) : $"{NameOf(type)}, which holds a {NameOf(held)},";
    }

    private static string NameOf(ITypeSymbol? type) =>
        type?.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "";
}
