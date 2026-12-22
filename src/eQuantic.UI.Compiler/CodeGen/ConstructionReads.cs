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
    /// <summary>What answers another value on every read, whoever asks.</summary>
    private static readonly HashSet<string> Clocks = new(StringComparer.Ordinal)
    {
        "System.DateTime.Now", "System.DateTime.UtcNow", "System.DateTime.Today",
        "System.DateTimeOffset.Now", "System.DateTimeOffset.UtcNow",
        "System.Guid.NewGuid", "System.Guid.CreateVersion7", "System.Random.Shared", "System.TimeProvider.System",
        "System.Environment.TickCount", "System.Environment.TickCount64",
        "System.Diagnostics.Stopwatch.GetTimestamp", "System.Diagnostics.Stopwatch.StartNew",
    };

    private readonly ComponentChain _chain;
    private readonly Compilation _compilation;
    /// <summary>What a construction that is not followed writes through the methods it calls.</summary>
    private readonly MemberWrites _handedOn;
    private readonly HashSet<ISymbol> _fed = new(SymbolEqualityComparer.Default);
    /// <summary>Those of them an argument of a constructor settles, and no clock with it.</summary>
    private readonly HashSet<ISymbol> _settled = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _startsAnew = new(SymbolEqualityComparer.Default);
    private int _unreadFrom;

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public ConstructionReads(ComponentChain chain, Compilation compilation)
    {
        _chain = chain;
        _compilation = compilation;
        _handedOn = new MemberWrites(chain, compilation);
        _unreadFrom = chain.Types.Count;
        (int, int, int, int) known;
        do
        {
            known = Known();
            for (var at = 0; at < chain.Types.Count; at++)
                if (!Read(chain.Types[at])) _unreadFrom = Math.Min(_unreadFrom, at);
        }
        while (known != Known());

        (int, int, int, int) Known() => (_fed.Count, _settled.Count, _startsAnew.Count, _unreadFrom);
    }

    /// <summary>Whether construction gives <paramref name="member"/> a value made from an argument, or may.</summary>
    public bool IsFed(ISymbol member) => IsUnread(member) || _fed.Contains(member.OriginalDefinition);

    /// <summary>
    /// Whether <paramref name="member"/> starts from a value made on each build (<c>DateTime.UtcNow</c>,
    /// <c>Guid.NewGuid()</c>), so two instances handed the same differ in it. One made from an argument
    /// (<c>symbol.ToUpper()</c>) does not, unless a clock is read with it (<c>DateTime.UtcNow.AddDays(days)</c>),
    /// and neither does one that a method a constructor calls may fill.
    /// </summary>
    public bool StartsAnew(ISymbol member) =>
        _startsAnew.Contains(member.OriginalDefinition)
        && !_settled.Contains(member.OriginalDefinition)
        && !(IsUnread(member) && _handedOn.MayWrite(member));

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
                if (Body(setter?.Body, setter?.ExpressionBody) is not { } sets
                    || !(HandedMembers.IsSetFromOutside(declared) || _fed.Contains(declared))) return true;
                // What the property starts from is what its setter hands on.
                if (_startsAnew.Contains(declared))
                    foreach (var write in sets.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                        _startsAnew.UnionWith(_chain.MembersReachedBy(write.Left, model));
                return Follow(sets, model, conditional: true, settles: _settled.Contains(declared));
            case ConstructorDeclarationSyntax constructor when !constructor.Modifiers.Any(SyntaxKind.StaticKeyword):
                if (Body(constructor.Body, constructor.ExpressionBody) is not { } builds) return true;
                foreach (var write in builds.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                    if (IsMadeAnew(write.Right, model)) _startsAnew.UnionWith(_chain.MembersReachedBy(write.Left, model));
                return constructor.ParameterList.Parameters.Count == 0 || Follow(builds, model, conditional: false, settles: true);
            default:
                return true;
        }
    }

    private static SyntaxNode? Body(BlockSyntax? block, ArrowExpressionClauseSyntax? arrow) => (SyntaxNode?)block ?? arrow;

    /// <summary>What a member's initializer says of it.</summary>
    private void Starts(ISymbol? member, ExpressionSyntax? initial, SemanticModel model)
    {
        if (member is null || initial is null) return;
        if (ReadsWhatWasHanded(initial, model)) Feed([member], initial, model, settles: true);
        if (IsMadeAnew(initial, model)) _startsAnew.Add(member);
    }

    private static bool IsMadeAnew(SyntaxNode value, SemanticModel model) =>
        value.DescendantNodesAndSelf().Any(node => node is InvocationExpressionSyntax
            || (node is IdentifierNameSyntax && model.GetSymbolInfo(node).Symbol is IPropertySymbol { IsStatic: true }));

    private static bool ReadsAClock(SyntaxNode value, SemanticModel model) =>
        value.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(name =>
            model.GetSymbolInfo(name).Symbol is { IsStatic: true, ContainingType: { } type } read
            && Clocks.Contains($"{type.ToDisplayString()}.{read.Name}"));

    private void Feed(IEnumerable<ISymbol> members, SyntaxNode by, SemanticModel model, bool settles)
    {
        var fed = members.ToList();
        _fed.UnionWith(fed);
        if (settles && !ReadsAClock(by, model)) _settled.UnionWith(fed);
    }

    /// <summary>
    /// Takes the members <paramref name="body"/> gives a value made from what it was handed, and answers
    /// false when it hands its work to code that is not read here. In a statement of its own a value made
    /// from nothing handed is the component's own; under a condition, or once the body can return early, it
    /// may depend on an argument. <paramref name="settles"/> says that what it was handed is an argument of a
    /// constructor, and not what other code may set later, which says nothing of how a member starts.
    /// </summary>
    private bool Follow(SyntaxNode body, SemanticModel model, bool conditional, bool settles)
    {
        var isFollowed = true;
        conditional |= body.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ReturnStatementSyntax>().Any();
        foreach (var node in body.DescendantNodes())
        {
            switch (node)
            {
                case ThisExpressionSyntax { Parent: ArgumentSyntax }:
                    isFollowed = false;
                    _handedOn.MayWriteAny |= settles;
                    break;
                case InvocationExpressionSyntax call:
                    if (model.GetOperation(call) is IInvocationOperation { Instance: IInstanceReferenceOperation } made)
                    {
                        isFollowed = false;
                        if (settles) _handedOn.Read(made.TargetMethod);
                        break;
                    }

                    // `_tags?.Add(tag)`: the receiver stands outside the call.
                    var whole = call.Ancestors().TakeWhile(outer => outer is ExpressionSyntax)
                        .OfType<ConditionalAccessExpressionSyntax>().LastOrDefault() ?? (SyntaxNode)call;
                    if (ReadsWhatWasHanded(whole, model))
                        Feed(_chain.MembersIn(whole, model).Where(ComponentChain.CanBeFilled), whole, model, settles);
                    break;
                default:
                    if (ComponentChain.TargetOf(node) is { } target && (node is ArgumentSyntax || conditional
                        || !IsAStatementOf(body, node) || ReadsWhatWasHanded((node as AssignmentExpressionSyntax)?.Right, model)
                        // `_flags[at] = true`: which one it writes is the argument's to say.
                        || target.DescendantNodes().OfType<BaseArgumentListSyntax>().Any(index => ReadsWhatWasHanded(index, model))))
                        Feed(_chain.MembersReachedBy(target, model), node, model, settles);
                    break;
            }
        }
        return isFollowed;
    }

    private static bool IsAStatementOf(SyntaxNode body, SyntaxNode expression) =>
        expression.Parent == body || (expression.Parent is ExpressionStatementSyntax statement && statement.Parent == body);

    /// <summary>
    /// Whether <paramref name="value"/> is made from a parameter of a constructor or a setter, from a local,
    /// which may be, or from a member that holds an argument. A property that computes may read one.
    /// </summary>
    private bool ReadsWhatWasHanded(SyntaxNode? value, SemanticModel model) => value is not null
        && (value.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(name => model.GetSymbolInfo(name).Symbol is ILocalSymbol
                or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.PropertySet } })
        || _chain.MembersIn(value, model).Any(member => IsFed(member) || member is IPropertySymbol property && HandedMembers.StoreOf(property) is null));
}
