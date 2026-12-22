using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What the construction of a component puts in its members: which ones hold a value made from what its
/// parent handed it, and which ones start from another value on every build until the server loads theirs.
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
/// compilation does not hold.
/// </para>
/// </summary>
internal sealed class ConstructionReads
{
    private readonly IReadOnlyList<INamedTypeSymbol> _chain;
    private readonly Compilation _compilation;
    private readonly HashSet<ISymbol> _fed = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _startsAnew = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _loaded = new(SymbolEqualityComparer.Default);
    private int _unreadFrom;

    /// <param name="chain">The component's definition first, and each app-declared base after it.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public ConstructionReads(IReadOnlyList<INamedTypeSymbol> chain, Compilation compilation)
    {
        _chain = chain;
        _compilation = compilation;
        _unreadFrom = chain.Count;
        (int Fed, int UnreadFrom) known;
        do
        {
            known = (_fed.Count, _unreadFrom);
            for (var at = 0; at < _unreadFrom; at++)
                if (!Read(chain[at])) _unreadFrom = at;
        }
        while (known != (_fed.Count, _unreadFrom));
    }

    /// <summary>Whether construction gives <paramref name="member"/> a value made from an argument, or may.</summary>
    public bool IsFed(ISymbol member) => IsUnread(member) || _fed.Contains(member.OriginalDefinition);

    /// <summary>
    /// Whether a member other code can set is the component's own all the same: it starts from a value made
    /// on each build (<c>DateTime.UtcNow</c>, <c>Guid.NewGuid()</c>), and the server's code assigns it. A
    /// fresh instance's value for it would be taken for a new argument, and refuse what the server loaded.
    /// </summary>
    public bool IsLoadedOverAStart(ISymbol member) =>
        _startsAnew.Contains(member.OriginalDefinition) && _loaded.Contains(member.OriginalDefinition);

    private bool IsUnread(ISymbol member) => IndexOf(member.ContainingType) >= _unreadFrom;

    private int IndexOf(INamedTypeSymbol? type)
    {
        for (var at = 0; type is not null && at < _chain.Count; at++)
            if (SymbolEqualityComparer.Default.Equals(_chain[at], type.OriginalDefinition)) return at;
        return -1;
    }

    /// <summary>Reads one type's declarations, and answers false for one that cannot be followed.</summary>
    private bool Read(INamedTypeSymbol type)
    {
        foreach (var reference in type.ReadDeclarations())
        {
            if (reference.GetSyntax() is not TypeDeclarationSyntax declaration) continue;
            if (!_compilation.ContainsSyntaxTree(declaration.SyntaxTree)) return false;
            var model = _compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var member in declaration.Members)
                if (!Read(member, model)) return false;
        }
        return true;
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
                    || Follow(sets, model, conditional: true);
            case ConstructorDeclarationSyntax { ParameterList.Parameters.Count: > 0 } constructor
                when !constructor.Modifiers.Any(SyntaxKind.StaticKeyword):
                return Body(constructor.Body, constructor.ExpressionBody) is not { } builds
                    || Follow(builds, model, conditional: false);
            case MethodDeclarationSyntax method when RunsOnTheServer(method, model):
                foreach (var assignment in method.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                    _loaded.UnionWith(MembersIn(assignment.Left, model));
                return true;
            default:
                return true;
        }
    }

    private static SyntaxNode? Body(BlockSyntax? block, ArrowExpressionClauseSyntax? arrow) => (SyntaxNode?)block ?? arrow;

    private static bool RunsOnTheServer(MethodDeclarationSyntax method, SemanticModel model) =>
        method.Identifier.ValueText == "PrefetchAsync"
        || model.GetDeclaredSymbol(method)?.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "ServerOnlyAttribute") == true;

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
    /// Adds the members <paramref name="body"/> gives a value made from what it was handed, and answers
    /// false when it hands its work to code that is not read here. In a statement of its own a value made
    /// from nothing handed is the component's own; under a condition, or once the body can return early, it
    /// may depend on an argument.
    /// </summary>
    private bool Follow(SyntaxNode body, SemanticModel model, bool conditional)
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
                    if (ReadsWhatWasHanded(whole, model)) _fed.UnionWith(MembersIn(whole, model).Where(CanBeFilled));
                    break;
                case ArgumentSyntax argument when argument.RefKindKeyword.Kind() is SyntaxKind.OutKeyword or SyntaxKind.RefKeyword:
                    _fed.UnionWith(MembersIn(argument.Expression, model));
                    break;
                case AssignmentExpressionSyntax assignment:
                    if (conditional || !IsAStatementOf(body, assignment) || ReadsWhatWasHanded(assignment.Right, model))
                        _fed.UnionWith(MembersIn(assignment.Left, model));
                    break;
            }
        }
        return true;
    }

    private static bool IsAStatementOf(SyntaxNode body, ExpressionSyntax expression) =>
        expression.Parent == body || (expression.Parent is ExpressionStatementSyntax statement && statement.Parent == body);

    /// <summary>Whether a call can change what the member holds, which it cannot of a value or a string.</summary>
    private static bool CanBeFilled(ISymbol member) =>
        (member as IFieldSymbol)?.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String }
        || (member as IPropertySymbol)?.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String };

    /// <summary>The instance members of the component's chain that <paramref name="node"/> names.</summary>
    private IEnumerable<ISymbol> MembersIn(SyntaxNode node, SemanticModel model) =>
        node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Select(name => model.GetSymbolInfo(name).Symbol)
            .Where(symbol => symbol is IFieldSymbol { IsStatic: false } or IPropertySymbol { IsStatic: false }
                && IndexOf(symbol.ContainingType) >= 0)
            .Select(symbol => symbol!.OriginalDefinition);

    /// <summary>
    /// Whether <paramref name="value"/> is made from a parameter of a constructor or a setter, from a local,
    /// which may be, or from a member that holds an argument. A property that computes may read one.
    /// </summary>
    private bool ReadsWhatWasHanded(SyntaxNode value, SemanticModel model) =>
        value.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(name => model.GetSymbolInfo(name).Symbol is ILocalSymbol
                or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.PropertySet } })
        || MembersIn(value, model).Any(member => IsFed(member) || member is IPropertySymbol property && HandedMembers.StoreOf(property) is null);
}
