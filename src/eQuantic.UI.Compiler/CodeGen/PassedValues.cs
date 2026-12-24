using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Parser;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>What becomes of a value a component's constructor is handed.</summary>
internal static class PassedValues
{
    /// <summary>
    /// Whether code that crosses reads what <paramref name="parameter"/> brings, itself or through a private member the
    /// constructor or an initializer keeps it in. A value that is only kept, and read by a <c>[ServerOnly]</c> method or a
    /// Server Action's body, is the server's: <c>class Post(IPosts posts) : HtmlElement, IServerPrefetch</c>, whose prefetch
    /// alone reads <c>posts</c>.
    /// </summary>
    public static bool CrossingCodeReads(IParameterSymbol parameter, Func<SyntaxTree, SemanticModel?> modelOf)
    {
        var held = new HashSet<ISymbol>(SymbolEqualityComparer.Default) { parameter };
        for (var before = 0; before < held.Count;)
        {
            before = held.Count;
            foreach (var declaration in parameter.ContainingType.ReadDeclarations().Select(reference => reference.GetSyntax()))
            {
                if (modelOf(declaration.SyntaxTree) is not { } model) return true;
                foreach (var name in declaration.DescendantNodes(node => Crosses(node, model)).OfType<IdentifierNameSyntax>())
                {
                    if (model.GetSymbolInfo(name).Symbol is not { } read || !held.Contains(read)) continue;
                    if (IsWritten(name)) continue;
                    if (KeptIn(name, model) is not { DeclaredAccessibility: Accessibility.Private } kept) return true;
                    held.Add(kept);
                }
            }
        }
        return false;
    }

    private static bool Crosses(SyntaxNode node, SemanticModel model) =>
        node is not AttributeListSyntax
        && !ComponentParser.StaysOnTheServer(node, inAComponent: true, model)
        && !(node is InvocationExpressionSyntax invocation && invocation.IsNameOf(model));

    /// <summary>
    /// The field, or the property of the compiler's own accessors, that <paramref name="name"/>'s value is kept in and
    /// nothing more is done with, or null where it is read for anything else. A guard is a read:
    /// <c>_posts = posts ?? throw new ArgumentNullException(…)</c> crosses with the constructor, and the browser's page, handed
    /// nothing, threw there.
    /// </summary>
    private static ISymbol? KeptIn(IdentifierNameSyntax name, SemanticModel model)
    {
        var value = Whole(name);
        while (value.Parent is ParenthesizedExpressionSyntax
               or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
            value = (ExpressionSyntax)value.Parent;
        var kept = value.Parent switch
        {
            AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Parent: ExpressionStatementSyntax or ArrowExpressionClauseSyntax } assignment
                when assignment.Right == value => model.GetSymbolInfo(assignment.Left).Symbol,
            EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } field } => model.GetDeclaredSymbol(field),
            EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax property } => model.GetDeclaredSymbol(property),
            _ => null,
        };
        return kept switch
        {
            IFieldSymbol => kept,
            IPropertySymbol property when IsAutomatic(property) => kept,
            _ => null,
        };
    }

    /// <summary>Whether the compiler writes every accessor of <paramref name="property"/>. A backing field alone does not say
    /// so: <c>set { field = value; _length = value.First().Length; }</c> has one, and reads what it keeps.</summary>
    private static bool IsAutomatic(IPropertySymbol property) =>
        property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is PropertyDeclarationSyntax { ExpressionBody: null, AccessorList.Accessors: var accessors }
        && accessors.All(accessor => accessor is { Body: null, ExpressionBody: null });

    private static bool IsWritten(IdentifierNameSyntax name) =>
        Whole(name) is var whole
        && whole.Parent is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment && assignment.Left == whole;

    /// <summary><c>this._posts</c> for its <c>_posts</c>, and any other name as it is.</summary>
    private static ExpressionSyntax Whole(IdentifierNameSyntax name) =>
        name.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access && access.Name == name ? access : name;
}
