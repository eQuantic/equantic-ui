using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
/// A read of what a hand answers fills in nothing: the page the navigator stands at, whether there is a form at all.
/// </para>
/// </summary>
internal static class HostHandUse
{
    private const string PrefetchInterface = "eQuantic.UI.Primitives.IServerPrefetch";

    /// <summary>The stops of <paramref name="component"/>, whose members <paramref name="hands"/> each hold one, and the
    /// member each concerns.</summary>
    public static IReadOnlyList<(ISymbol Hand, BoundaryStop Stop)> StopsOf(INamedTypeSymbol component, ISet<ISymbol> hands,
        Compilation compilation, CancellationToken token)
    {
        var stops = new List<(ISymbol, BoundaryStop)>();
        for (var type = component; type is not null && type.IsDeclaredIn(compilation); type = type.BaseType)
            foreach (var method in type.GetMembers().OfType<IMethodSymbol>().Where(method => RunsOnlyOnTheServer(method, component)))
                foreach (var declaration in method.SourceIn(compilation))
                {
                    if (declaration.GetSyntax(token) is not MethodDeclarationSyntax syntax) continue;
                    if (compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax, token) is not { } body) continue;
                    foreach (var operation in body.DescendantsAndSelf())
                        if (Held(operation, hands) is { } hand && Fills(operation) is { } at)
                            stops.Add((hand, new BoundaryStop(at.Syntax.GetLocation(), component.Name, hand.Name,
                                BoundaryStop.Quote(at.Syntax), Named(hand))));
                }
        return stops;
    }

    private static bool RunsOnlyOnTheServer(IMethodSymbol method, INamedTypeSymbol component) =>
        method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "ServerOnlyAttribute" or "ServerOnly")
        || component.AllInterfaces.FirstOrDefault(contract => contract.ToDisplayString() == PrefetchInterface) is { } prefetch
            && prefetch.GetMembers().Any(member => SymbolEqualityComparer.Default.Equals(
                component.FindImplementationForInterfaceMember(member)?.OriginalDefinition, method.OriginalDefinition));

    /// <summary>The member of the component <paramref name="operation"/> reads or writes, when it holds a hand.</summary>
    private static ISymbol? Held(IOperation operation, ISet<ISymbol> hands)
    {
        ISymbol? symbol = operation switch
        {
            IFieldReferenceOperation { Instance: IInstanceReferenceOperation } field => field.Field,
            IPropertyReferenceOperation { Instance: IInstanceReferenceOperation } property => property.Property,
            IParameterReferenceOperation parameter => parameter.Parameter,
            _ => null,
        };
        return symbol is not null && hands.Contains(symbol.OriginalDefinition) ? symbol : null;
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
        var (name, inside) = (NameOf(type), NameOf(held));
        return name.Contains(inside) ? name : $"{name}, which holds a {inside},";
    }

    private static string NameOf(ITypeSymbol? type) =>
        type?.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "";

    /// <summary>
    /// The place that fills in the hand <paramref name="operation"/> evaluates to: where it is written, where a method
    /// is called on it or it is handed to one, where one of its members is written, and where any of it happens to a
    /// hand it answers (<c>_editor.Document.Insert(…)</c>). Null for a read.
    /// </summary>
    private static IOperation? Fills(IOperation operation)
    {
        for (var at = operation; at.Parent is { } parent; at = parent)
            switch (parent)
            {
                case IConversionOperation or IParenthesizedOperation:
                    continue;
                case IConditionalAccessOperation access when access.Operation == at:
                    return FillsBeyond(access);
                case IAssignmentOperation assignment:
                    return assignment.Target == at ? assignment : null;
                case IIncrementOrDecrementOperation:
                case IArgumentOperation:
                    return parent;
                case IInvocationOperation call:
                    return call.Instance == at ? call : null;
                case IMemberReferenceOperation member when member.Instance == at:
                    if (Written(member) is { } write) return write;
                    if (member is IMethodReferenceOperation) return member;
                    if (!HostHandRule.IsHand(member.Type)) return null;
                    continue;
                default:
                    return null;
            }
        return null;
    }

    /// <summary>What <c>hand?.Member</c> does with the hand past its null test.</summary>
    private static IOperation? FillsBeyond(IConditionalAccessOperation access) =>
        access.WhenNotNull.DescendantsAndSelf().OfType<IConditionalAccessInstanceOperation>().Take(1)
            .Select(Fills).FirstOrDefault();

    private static IOperation? Written(IMemberReferenceOperation member) => member.Parent switch
    {
        IAssignmentOperation assignment when assignment.Target == member => assignment,
        IIncrementOrDecrementOperation step => step,
        IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => argument,
        _ => null,
    };
}
