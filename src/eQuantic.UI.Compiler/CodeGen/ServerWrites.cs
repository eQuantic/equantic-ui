using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members a component's own code writes on the SERVER, so what the document says of one is what was
/// loaded, and not what the component's parent handed it.
/// <para>
/// That code is its prefetch, any other <c>[ServerOnly]</c> method, and the methods of the component they
/// call, a derived type's override of one included. A member is written by an assignment, by <c>++</c>, through <c>out</c> or <c>ref</c>, by the setter
/// of another property, and by a call made on it for its effect alone (<c>_rows.AddRange(loaded);</c>).
/// </para>
/// <para>
/// Code that hands the component itself to something else (<c>loader.Fill(this)</c>) may write any member,
/// and so may a prefetch declared where the compilation holds no source.
/// </para>
/// </summary>
internal sealed class ServerWrites
{
    private const string Prefetch = "PrefetchAsync";

    private readonly ComponentChain _chain;
    private readonly Compilation _compilation;
    private readonly HashSet<ISymbol> _written = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _read = new(SymbolEqualityComparer.Default);
    private bool _mayWriteAny;

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public ServerWrites(ComponentChain chain, Compilation compilation)
    {
        _chain = chain;
        _compilation = compilation;
        var onTheServer = chain.Types.SelectMany(type => type.GetMembers()).OfType<IMethodSymbol>()
            .Where(method => IsPrefetch(method) || IsServerOnly(method)).ToList();
        foreach (var method in onTheServer) Read(method);
        _mayWriteAny |= !onTheServer.Any(IsPrefetch);
    }

    /// <summary>Whether the code that was read writes <paramref name="member"/>.</summary>
    public bool Writes(ISymbol member) => _written.Contains(member.OriginalDefinition);

    /// <summary>Whether <paramref name="member"/> is written, or may be by code that was not read.</summary>
    public bool MayWrite(ISymbol member) => _mayWriteAny || Writes(member);

    private static bool IsPrefetch(IMethodSymbol method) =>
        method.Name == Prefetch || method.ExplicitInterfaceImplementations.Any(contract => contract.Name == Prefetch);

    private static bool IsServerOnly(IMethodSymbol method) =>
        method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "ServerOnlyAttribute");

    private void Read(IMethodSymbol method)
    {
        if (!_read.Add(method.OriginalDefinition)) return;
        // A base's prefetch that calls `LoadAsync()` runs the one the component overrides it with.
        foreach (var other in _chain.Types.SelectMany(type => type.GetMembers()).OfType<IMethodSymbol>())
            if (SymbolEqualityComparer.Default.Equals(other.OverriddenMethod?.OriginalDefinition, method.OriginalDefinition)) Read(other);

        foreach (var reference in method.OriginalDefinition.ReadDeclarations())
        {
            var declaration = reference.GetSyntax();
            if (!_compilation.ContainsSyntaxTree(declaration.SyntaxTree))
            {
                _mayWriteAny = true;
                continue;
            }

            var model = _compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var node in declaration.DescendantNodes()) Read(node, model);
        }
    }

    private void Read(SyntaxNode node, SemanticModel model)
    {
        switch (node)
        {
            case AssignmentExpressionSyntax assignment:
                Write(assignment.Left, model);
                break;
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression } counted:
                Write(counted.Operand, model);
                break;
            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression } counted:
                Write(counted.Operand, model);
                break;
            case ArgumentSyntax argument when argument.RefKindKeyword.Kind() is SyntaxKind.OutKeyword or SyntaxKind.RefKeyword:
                Write(argument.Expression, model);
                break;
            // `this.Name` reads or writes one member, and `this` anywhere else is the component handed on.
            case ThisExpressionSyntax { Parent: not MemberAccessExpressionSyntax }:
                _mayWriteAny = true;
                break;
            case InvocationExpressionSyntax call:
                Read(call, model);
                break;
        }
    }

    private void Read(InvocationExpressionSyntax call, SemanticModel model)
    {
        if (model.GetOperation(call) is IInvocationOperation { TargetMethod: var target } made)
        {
            if (made.Instance is IInstanceReferenceOperation && _chain.IndexOf(target.ContainingType) >= 0)
            {
                Read(target);
                return;
            }

            // An extension of the component takes it whole: `this.Fill(rows)`.
            if (call.Expression is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } && !IsInherited(target))
                _mayWriteAny = true;
        }

        // The whole statement, through an `await` and a `?.`: a call whose answer something reads was made for the answer.
        var whole = call.AncestorsAndSelf().TakeWhile(outer => outer is ExpressionSyntax).Last();
        if (whole is not AssignmentExpressionSyntax && whole.Parent is ExpressionStatementSyntax or ArrowExpressionClauseSyntax)
            _written.UnionWith(Reached(whole, model).Where(ComponentChain.CanBeFilled));
    }

    /// <summary>Whether the component has <paramref name="method"/> from its own type or a base, the framework's included.</summary>
    private bool IsInherited(IMethodSymbol method)
    {
        for (var type = _chain.Types[0]; type is not null; type = type.BaseType)
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, method.ContainingType.OriginalDefinition)) return true;
        return false;
    }

    private void Write(ExpressionSyntax target, SemanticModel model)
    {
        foreach (var member in Reached(target, model))
        {
            _written.Add(member);
            if (member is IPropertySymbol { SetMethod: { } setter }) Read(setter);
        }
    }

    /// <summary>The members a write to <paramref name="target"/> reaches, a captured primary-constructor parameter among them.</summary>
    private List<ISymbol> Reached(SyntaxNode target, SemanticModel model) =>
    [
        .. _chain.MembersReachedBy(target, model),
        .. target.DescendantNodesAndSelf(node => node is not BaseArgumentListSyntax).OfType<IdentifierNameSyntax>()
            .Select(name => model.GetSymbolInfo(name).Symbol)
            .OfType<IParameterSymbol>()
            .Where(parameter => parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.Constructor })
            .Select(parameter => parameter.OriginalDefinition),
    ];
}
