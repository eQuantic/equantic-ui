using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI;

/// <summary>
/// The members of a component that some of its methods write, through the methods of the component they
/// call, a derived type's override of one included.
/// <para>
/// A member is written by an assignment, by <c>++</c>, through <c>out</c> or <c>ref</c>, by the setter of
/// another property, and by a call made on it for its effect alone (<c>_rows.AddRange(loaded);</c>). Code
/// that hands the component itself to something else (<c>loader.Fill(this)</c>) may write any member.
/// </para>
/// <para>What it does to an object a member holds is eqc's to ask, and its half of this class says it.</para>
/// </summary>
internal sealed partial class MemberWrites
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

    /// <summary>Each node of a method, as it is read.</summary>
    partial void Reading(SyntaxNode node, IMethodSymbol method, SemanticModel model);

    /// <summary>Reads <paramref name="method"/>, and each method of the component it calls.</summary>
    public void Read(IMethodSymbol method)
    {
        if (!_read.Add(method.OriginalDefinition)) return;
        // `this` in another class's code is that class's object, and never the component.
        var isOwn = _chain.IndexOf(method.ContainingType) >= 0;
        // A base's prefetch that calls `LoadAsync()` runs the one the component overrides it with.
        foreach (var other in _chain.OverridesOf(method).OfType<IMethodSymbol>()) Read(other);

        foreach (var reference in _chain.DeclarationsOf(method.OriginalDefinition))
        {
            var declaration = reference.GetSyntax();
            if (_chain.ModelOf(declaration.SyntaxTree, _compilation) is not { } model)
            {
                MayWriteAny = true;
                continue;
            }

            foreach (var node in declaration.DescendantNodes())
            {
                Reading(node, method, model);
                Read(node, isOwn, model);
            }
        }
    }

    private void Read(SyntaxNode node, bool isOwn, SemanticModel model)
    {
        if (ComponentChain.TargetOf(node) is { } target) Write(target, model);
        switch (node)
        {
            // A method named and not called is handed on to be: `Task.Run(Load)`.
            case SimpleNameSyntax name when IsHandedOn(name) && model.GetSymbolInfo(name).Symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } named
                && _chain.IndexOf(named.ContainingType) >= 0:
                Read(named);
                break;
            // `this.Name` reads or writes one member, and `this` anywhere else is the component handed on.
            case ThisExpressionSyntax { Parent: not MemberAccessExpressionSyntax } when isOwn:
                MayWriteAny = true;
                break;
            case InvocationExpressionSyntax call:
                Read(call, isOwn, model);
                break;
        }
    }

    private void Read(InvocationExpressionSyntax call, bool isOwn, SemanticModel model)
    {
        if (model.GetOperation(call) is IInvocationOperation { TargetMethod: var target } made)
        {
            // The component's own, a static helper and a local function included, which have no instance.
            if (made.Instance is null or IInstanceReferenceOperation && _chain.IndexOf(target.ContainingType) >= 0)
            {
                Read(target);
                return;
            }

            // An extension of the component takes it whole: `this.Fill(rows)`.
            var isHandedOn = isOwn && call.Expression is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } && !IsInherited(target);
            if (isHandedOn) MayWriteAny = true;
            // Code the build has the source of says what it does to the component it is handed.
            if (isHandedOn || isOwn && call.ArgumentList.Arguments.Any(argument => argument.Expression is ThisExpressionSyntax))
                Read(target.ReducedFrom ?? target);
        }

        // The whole statement, through an `await` and a `?.`: a call whose answer something reads was made for the answer.
        if (IsForItsEffect(call)) _written.UnionWith(Reached(Whole(call), model).Where(ComponentChain.CanBeFilled));
    }

    /// <summary>Whether a name stands for the method it names, and not for a call of it.</summary>
    private static bool IsHandedOn(SimpleNameSyntax name)
    {
        ExpressionSyntax whole = name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access : name;
        return whole.Parent is not (ConditionalAccessExpressionSyntax or InvocationExpressionSyntax);
    }

    /// <summary>Whether nothing reads what <paramref name="call"/> answers, through an <c>await</c> and a <c>?.</c>.</summary>
    private static bool IsForItsEffect(InvocationExpressionSyntax call)
    {
        var whole = Whole(call);
        return whole is not AssignmentExpressionSyntax && whole.Parent is ExpressionStatementSyntax or ArrowExpressionClauseSyntax;
    }

    private static SyntaxNode Whole(InvocationExpressionSyntax call) =>
        call.AncestorsAndSelf().TakeWhile(outer => outer is ExpressionSyntax).Last();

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
