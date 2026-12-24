using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI;

/// <summary>
/// A component's type and the app-declared bases it stands on, the component's own first: the types whose
/// members its twin holds, and whose code says what fills them.
/// </summary>
internal sealed class ComponentChain
{
    private readonly Func<ISymbol, IEnumerable<SyntaxReference>> _declarationsOf;

    /// <param name="component">The component. A base with no source to read ends the chain.</param>
    /// <param name="declarationsOf">How the assembly this is linked into reads the source of a symbol: eqc reads a referenced
    /// project's as it reads the app's, and notes each file (<c>SymbolSources</c>, #1281), and the generator reads its own
    /// compilation's alone, since a build hands it the other projects with no source.</param>
    public ComponentChain(INamedTypeSymbol component, Func<ISymbol, IEnumerable<SyntaxReference>> declarationsOf)
    {
        _declarationsOf = declarationsOf;
        var types = new List<INamedTypeSymbol>();
        for (var type = component; type is not null && declarationsOf(type.OriginalDefinition).Any(); type = type.BaseType)
            types.Add(type.OriginalDefinition);
        Types = types;
    }

    /// <summary>Their definitions, the component's own type first and each base after it.</summary>
    public IReadOnlyList<INamedTypeSymbol> Types { get; }

    /// <summary>The declarations of <paramref name="symbol"/>.</summary>
    public IEnumerable<SyntaxReference> DeclarationsOf(ISymbol symbol) => _declarationsOf(symbol);

    /// <summary>
    /// The slot the twin keeps an auto-property's value in, or null for a property that keeps none: the
    /// property's name, or its store's where its accessors read it through <c>field</c>, which is what
    /// the hydration manifest says of one (<c>HydratedMemberKind.BackingField</c>).
    /// </summary>
    public string? StoreOf(IPropertySymbol property)
    {
        if (!KeepsAStore(property)) return null;
        return IsReadThroughField(DeclarationsOf(property)) ? TwinName.BackingSlot(property.Name) : TwinName.Of(property.Name);
    }

    /// <summary>Whether the compiler declares a field that keeps <paramref name="property"/>'s value.</summary>
    public static bool KeepsAStore(IPropertySymbol property) =>
        property.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(field =>
            field.IsImplicitlyDeclared && SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property));

    /// <summary>Whether a property that keeps a store, declared in <paramref name="declarations"/>, has accessors of its own,
    /// which read or write it through C#'s <c>field</c>.</summary>
    public static bool IsReadThroughField(IEnumerable<SyntaxReference> declarations) =>
        declarations.Select(reference => reference.GetSyntax())
            .OfType<PropertyDeclarationSyntax>()
            .Any(declaration => declaration.ExpressionBody is not null
                || declaration.AccessorList?.Accessors.Any(a => a.Body is not null || a.ExpressionBody is not null) == true);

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
