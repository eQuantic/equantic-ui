using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What the construction of a component puts in its members: which ones hold a value made from what its
/// parent handed it, and which ones start from another value on every build.
/// <para>
/// The component and its app-declared bases are read together, and again until nothing new is found: a
/// derived constructor assigns a member of its base, and a member made from another one that holds an
/// argument holds one too. A constructor, or the setter of a property other code sets, is followed through
/// its assignments, the calls that hand an argument to a member (<c>_tags.AddRange(tags)</c>) and what it
/// passes by <c>out</c> or <c>ref</c>.
/// </para>
/// <para>
/// One that calls a method of the component, or hands the component itself away, is not followed: from its
/// type down the bases, every member counts as handed (<see cref="IsUnread"/>), as in a source the
/// compilation does not hold. What its members start from is read all the same.
/// </para>
/// </summary>
internal sealed class ConstructionReads
{
    private readonly ComponentChain _chain;
    private readonly Compilation _compilation;
    private readonly HashSet<ISymbol> _fed = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _set = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _startsAnew = new(SymbolEqualityComparer.Default);
    private int _unreadFrom;

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public ConstructionReads(ComponentChain chain, Compilation compilation)
    {
        _chain = chain;
        _compilation = compilation;
        _unreadFrom = chain.Types.Count;
        (int Fed, int Set, int UnreadFrom) known;
        do
        {
            known = (_fed.Count, _set.Count, _unreadFrom);
            for (var at = 0; at < chain.Types.Count; at++)
                if (!Read(chain.Types[at])) _unreadFrom = Math.Min(_unreadFrom, at);
        }
        while (known != (_fed.Count, _set.Count, _unreadFrom));
    }

    /// <summary>Whether construction gives <paramref name="member"/> a value made from an argument, or may.</summary>
    public bool IsFed(ISymbol member) =>
        IsUnread(member) || _fed.Contains(member.OriginalDefinition) || _set.Contains(member.OriginalDefinition);

    /// <summary>
    /// Whether <paramref name="member"/> starts from a value made on each build (<c>DateTime.UtcNow</c>,
    /// <c>Guid.NewGuid()</c>), so two instances handed the same differ in it. One that a constructor or its
    /// own initializer makes from an argument (<c>symbol.ToUpper()</c>) does not: it starts from the argument.
    /// </summary>
    public bool StartsAnew(ISymbol member) =>
        _startsAnew.Contains(member.OriginalDefinition) && !_fed.Contains(member.OriginalDefinition);

    private bool IsUnread(ISymbol member) => _chain.IndexOf(member.ContainingType) >= _unreadFrom;

    /// <summary>Reads every declaration of one type, and answers false where one of them cannot be followed.</summary>
    private bool Read(INamedTypeSymbol type)
    {
        var isFollowed = true;
        foreach (var reference in type.ReadDeclarations())
        {
            if (reference.GetSyntax() is not TypeDeclarationSyntax declaration) continue;
            if (!_compilation.ContainsSyntaxTree(declaration.SyntaxTree)) return false;
            var model = _compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var member in declaration.Members)
                isFollowed &= Read(member, model);
        }
        return isFollowed;
    }

    private bool Read(MemberDeclarationSyntax member, SemanticModel model)
    {
        switch (member)
        {
            case FieldDeclarationSyntax fields:
                foreach (var variable in fields.Declaration.Variables)
                    Starts(model.GetDeclaredSymbol(variable), variable.Initializer?.Value, model);
                return true;
            case PropertyDeclarationSyntax property when model.GetDeclaredSymbol(property) is { } declared:
                Starts(declared, property.Initializer?.Value, model);
                var setter = property.AccessorList?.Accessors.FirstOrDefault(accessor =>
                    accessor.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration);
                return Body(setter?.Body, setter?.ExpressionBody) is not { } sets
                    || !(HandedMembers.IsSetFromOutside(declared) || _fed.Contains(declared))
                    || Follow(sets, model, conditional: true, _set);
            case ConstructorDeclarationSyntax { ParameterList.Parameters.Count: > 0 } constructor
                when !constructor.Modifiers.Any(SyntaxKind.StaticKeyword):
                return Body(constructor.Body, constructor.ExpressionBody) is not { } builds
                    || Follow(builds, model, conditional: false, _fed);
            default:
                return true;
        }
    }

    private static SyntaxNode? Body(BlockSyntax? block, ArrowExpressionClauseSyntax? arrow) => (SyntaxNode?)block ?? arrow;

    /// <summary>What a member's initializer says of it.</summary>
    private void Starts(ISymbol? member, ExpressionSyntax? initial, SemanticModel model)
    {
        if (member is null || initial is null) return;
        if (ReadsWhatWasHanded(initial, model)) _fed.Add(member);
        if (initial.DescendantNodesAndSelf().Any(node => node is InvocationExpressionSyntax
                || (node is IdentifierNameSyntax && model.GetSymbolInfo(node).Symbol is IPropertySymbol { IsStatic: true })))
            _startsAnew.Add(member);
    }

    /// <summary>
    /// Adds to <paramref name="fed"/> the members <paramref name="body"/> gives a value made from what it was handed, and answers
    /// false when it hands its work to code that is not read here. In a statement of its own a value made
    /// from nothing handed is the component's own; under a condition, or once the body can return early, it
    /// may depend on an argument.
    /// </summary>
    private bool Follow(SyntaxNode body, SemanticModel model, bool conditional, HashSet<ISymbol> fed)
    {
        conditional |= body.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ReturnStatementSyntax>().Any();
        foreach (var node in body.DescendantNodes())
        {
            switch (node)
            {
                case ThisExpressionSyntax { Parent: ArgumentSyntax }:
                    return false;
                case InvocationExpressionSyntax call:
                    if (model.GetOperation(call) is IInvocationOperation { Instance: IInstanceReferenceOperation }) return false;
                    // `_tags?.Add(tag)`: the receiver stands outside the call.
                    var whole = call.Ancestors().TakeWhile(outer => outer is ExpressionSyntax)
                        .OfType<ConditionalAccessExpressionSyntax>().LastOrDefault() ?? (SyntaxNode)call;
                    if (ReadsWhatWasHanded(whole, model)) fed.UnionWith(_chain.MembersIn(whole, model).Where(ComponentChain.CanBeFilled));
                    break;
                case ArgumentSyntax argument when argument.RefKindKeyword.Kind() is SyntaxKind.OutKeyword or SyntaxKind.RefKeyword:
                    fed.UnionWith(_chain.MembersReachedBy(argument.Expression, model));
                    break;
                case AssignmentExpressionSyntax assignment:
                    if (conditional || !IsAStatementOf(body, assignment) || ReadsWhatWasHanded(assignment.Right, model))
                        fed.UnionWith(_chain.MembersReachedBy(assignment.Left, model));
                    break;
            }
        }
        return true;
    }

    private static bool IsAStatementOf(SyntaxNode body, ExpressionSyntax expression) =>
        expression.Parent == body || (expression.Parent is ExpressionStatementSyntax statement && statement.Parent == body);

    /// <summary>
    /// Whether <paramref name="value"/> is made from a parameter of a constructor or a setter, from a local,
    /// which may be, or from a member that holds an argument. A property that computes may read one.
    /// </summary>
    private bool ReadsWhatWasHanded(SyntaxNode value, SemanticModel model) =>
        value.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(name => model.GetSymbolInfo(name).Symbol is ILocalSymbol
                or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.PropertySet } })
        || _chain.MembersIn(value, model).Any(member => IsFed(member) || member is IPropertySymbol property && HandedMembers.StoreOf(property) is null);
}
