using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A component's type and the app-declared bases it stands on, the component's own first: the types whose
/// members its twin holds, and whose code says what fills them.
/// </summary>
internal sealed class ComponentChain
{
    /// <param name="component">The component. A base the compilation does not hold in source ends the chain.</param>
    public ComponentChain(INamedTypeSymbol component)
    {
        var types = new List<INamedTypeSymbol>();
        for (var type = component; type is not null && type.Locations.Any(at => at.IsInSource); type = type.BaseType)
            types.Add(type.OriginalDefinition);
        Types = types;
    }

    /// <summary>Their definitions, the component's own type first and each base after it.</summary>
    public IReadOnlyList<INamedTypeSymbol> Types { get; }

    /// <summary>Where <paramref name="type"/> stands in the chain, or -1.</summary>
    public int IndexOf(INamedTypeSymbol? type)
    {
        for (var at = 0; type is not null && at < Types.Count; at++)
            if (SymbolEqualityComparer.Default.Equals(Types[at], type.OriginalDefinition)) return at;
        return -1;
    }

    /// <summary>The instance members of the chain that <paramref name="node"/> names.</summary>
    public IEnumerable<ISymbol> MembersIn(SyntaxNode node, SemanticModel model) =>
        MembersNamedBy(node.DescendantNodesAndSelf(), model);

    /// <summary>
    /// The instance members a write to <paramref name="target"/>, or a call on it, reaches: <c>Rows</c> of
    /// <c>Rows[Symbol].Price</c>, whose <c>Symbol</c> is only read.
    /// </summary>
    public IEnumerable<ISymbol> MembersReachedBy(SyntaxNode target, SemanticModel model) =>
        MembersNamedBy(target.DescendantNodesAndSelf(node => node is not BaseArgumentListSyntax), model);

    /// <summary>What <paramref name="node"/> writes: the left of an assignment, what <c>++</c> counts, and what goes by <c>out</c> or <c>ref</c>.</summary>
    public static ExpressionSyntax? TargetOf(SyntaxNode node) => node switch
    {
        AssignmentExpressionSyntax assignment => assignment.Left,
        PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression } counted => counted.Operand,
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression } counted => counted.Operand,
        ArgumentSyntax argument when argument.RefKindKeyword.Kind() is SyntaxKind.OutKeyword or SyntaxKind.RefKeyword => argument.Expression,
        _ => null,
    };

    /// <summary>The members of the chain that override <paramref name="member"/>, however far below it.</summary>
    public IEnumerable<ISymbol> OverridesOf(ISymbol member) =>
        Types.SelectMany(type => type.GetMembers()).Where(candidate =>
        {
            for (var below = Overridden(candidate); below is not null; below = Overridden(below))
                if (SymbolEqualityComparer.Default.Equals(below, member.OriginalDefinition)) return true;
            return false;
        });

    private static ISymbol? Overridden(ISymbol member) => member switch
    {
        IPropertySymbol property => property.OverriddenProperty?.OriginalDefinition,
        IMethodSymbol method => method.OverriddenMethod?.OriginalDefinition,
        _ => null,
    };

    /// <summary>Whether a call can change what the member holds, which it cannot of a value or a string.</summary>
    public static bool CanBeFilled(ISymbol member) =>
        (member as IFieldSymbol)?.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String }
        || (member as IPropertySymbol)?.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String }
        || (member as IParameterSymbol)?.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String };

    private IEnumerable<ISymbol> MembersNamedBy(IEnumerable<SyntaxNode> nodes, SemanticModel model) =>
        nodes.OfType<IdentifierNameSyntax>()
            .Select(name => model.GetSymbolInfo(name).Symbol)
            .Where(symbol => symbol is IFieldSymbol { IsStatic: false } or IPropertySymbol { IsStatic: false }
                && IndexOf(symbol.ContainingType) >= 0)
            .Select(symbol => symbol!.OriginalDefinition)
            // A base that names its abstract `Price` names the one the component implements it with.
            .SelectMany(member => OverridesOf(member).Prepend(member));
}
