using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members of a component that some of its methods write, through the methods of the component they
/// call, a derived type's override of one included.
/// <para>
/// A member is written by an assignment, by <c>++</c>, through <c>out</c> or <c>ref</c>, by the setter of
/// another property, and by a call made on it for its effect alone (<c>_rows.AddRange(loaded);</c>). Code
/// that hands the component itself to something else (<c>loader.Fill(this)</c>) may write any member.
/// </para>
/// </summary>
internal sealed class MemberWrites
{
    private readonly ComponentChain _chain;
    private readonly Compilation _compilation;
    private readonly HashSet<ISymbol> _written = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _read = new(SymbolEqualityComparer.Default);

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public MemberWrites(ComponentChain chain, Compilation compilation)
    {
        _chain = chain;
        _compilation = compilation;
    }

    /// <summary>Whether something that was read hands the work to code that is not.</summary>
    public bool MayWriteAny { get; set; }

    /// <summary>Whether the code that was read writes <paramref name="member"/>.</summary>
    public bool Writes(ISymbol member) => _written.Contains(member.OriginalDefinition);

    /// <summary>Whether <paramref name="member"/> is written, or may be by code that was not read.</summary>
    public bool MayWrite(ISymbol member) => MayWriteAny || Writes(member);

    /// <summary>Reads <paramref name="method"/>, and each method of the component it calls.</summary>
    public void Read(IMethodSymbol method)
    {
        if (!_read.Add(method.OriginalDefinition)) return;
        // A base's prefetch that calls `LoadAsync()` runs the one the component overrides it with.
        foreach (var other in _chain.OverridesOf(method).OfType<IMethodSymbol>()) Read(other);

        foreach (var reference in method.OriginalDefinition.ReadDeclarations())
        {
            var declaration = reference.GetSyntax();
            if (!_compilation.ContainsSyntaxTree(declaration.SyntaxTree))
            {
                MayWriteAny = true;
                continue;
            }

            var model = _compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var node in declaration.DescendantNodes()) Read(node, model);
        }
    }

    private void Read(SyntaxNode node, SemanticModel model)
    {
        if (ComponentChain.TargetOf(node) is { } target) Write(target, model);
        switch (node)
        {
            // `this.Name` reads or writes one member, and `this` anywhere else is the component handed on.
            case ThisExpressionSyntax { Parent: not MemberAccessExpressionSyntax }:
                MayWriteAny = true;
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
                MayWriteAny = true;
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
