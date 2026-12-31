using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// What generic code hands the members and the parameters of the app's source, wherever it does (#3365). Code that knows the type tells a
/// value its text as it hands it over, so what is left to ask is what the rest, which holds the value as a <c>T</c>, hands on.
/// </summary>
internal static class HandedByGenericCode
{
    /// <summary>The key of a call that names nothing: <c>new(…)</c>, <c>base(…)</c>, and the <c>Add</c> of an initializer.</summary>
    private const string Unnamed = "";

    private static readonly SourceAnswers<string, ILookup<string, SyntaxNode>> Written = new();

    private static readonly SourceAnswers<string, ILookup<string, SyntaxNode>> Called = new();

    /// <summary>Everything the source gives a field or a property, or what its getter answers. Code that knows its type tells it where it gives
    /// it, and other generic code gives what it was handed.</summary>
    internal static IEnumerable<IOperation> ToTheMember(ISymbol member, Compilation compilation) =>
        member is IPropertySymbol { GetMethod: { } getter } && ToldValues.AnsweredBy(getter, compilation).ToList() is { Count: > 0 } answers ? answers : Assigned(member, compilation);

    /// <summary>What generic code hands <paramref name="parameter"/>, by each call of its method and each making of its type, or null where it
    /// hands the method itself on, for others to call with what nobody here sees.</summary>
    internal static IReadOnlyList<IOperation>? ToTheParameter(IParameterSymbol parameter, Compilation compilation)
    {
        if (parameter.ContainingSymbol is not IMethodSymbol { OriginalDefinition: var taker }) return null;
        if (taker is { MethodKind: MethodKind.PropertySet, AssociatedSymbol: { } property } && parameter.Ordinal == taker.Parameters.Length - 1)
            return [.. Assigned(property.OriginalDefinition, compilation)];
        var called = Called.Of("", compilation, CalledIn);
        var name = taker.MethodKind == MethodKind.Constructor ? taker.ContainingType.Name : (taker.ExplicitInterfaceImplementations.FirstOrDefault() ?? taker).Name;
        var models = new Dictionary<SyntaxTree, SemanticModel?>();
        var handed = new List<IOperation>();
        foreach (var operation in called[name].Concat(called[Unnamed]).Select(use => ModelOf(use.SyntaxTree, models, compilation)?.GetOperation(use)))
            switch (operation)
            {
                case IMethodReferenceOperation { Method: var group } when Reaches(group, taker): return null;
                case IInvocationOperation call when Reaches(call.TargetMethod, taker): Take(call.Arguments); break;
                case IObjectCreationOperation made:
                    if (made.Constructor is { } constructor && Same(constructor.OriginalDefinition, taker)) Take(made.Arguments);
                    foreach (var added in (made.Initializer?.Initializers ?? []).OfType<IInvocationOperation>().Where(call => Reaches(call.TargetMethod, taker))) Take(added.Arguments);
                    break;
            }
        return handed;

        void Take(IEnumerable<IArgumentOperation> arguments) =>
            handed.AddRange(arguments.Where(argument => argument.Parameter?.Ordinal == parameter.Ordinal).Select(argument => argument.Value));
    }

    /// <summary>Whether a call of <paramref name="called"/> may run <paramref name="method"/>: it, one it overrides, or one it answers an interface by.</summary>
    private static bool Reaches(IMethodSymbol called, IMethodSymbol method)
    {
        called = (called.ReducedFrom ?? called).OriginalDefinition;
        for (IMethodSymbol? at = method; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
            if (Same(at, called)) return true;
        return called.ContainingType is { TypeKind: TypeKind.Interface } contract && method.ContainingType is { TypeKind: not TypeKind.Interface } type
            && type.AllInterfaces.Where(face => Same(face.OriginalDefinition, contract.OriginalDefinition)).SelectMany(face => face.GetMembers(called.Name))
                .Any(member => Same(member.OriginalDefinition, called) && Same(type.FindImplementationForInterfaceMember(member), method));
    }

    private static bool Same(ISymbol? one, ISymbol? other) => SymbolEqualityComparer.Default.Equals(one, other);

    private static IEnumerable<IOperation> Assigned(ISymbol member, Compilation compilation)
    {
        var inItsType = member.ContainingType.ReadDeclarations().Select(reference => reference.GetSyntax())
            .SelectMany(type => type.DescendantNodes().Where(node => node is AssignmentExpressionSyntax or EqualsValueClauseSyntax));
        var models = new Dictionary<SyntaxTree, SemanticModel?>();
        return (IsGivenByItsTypeAlone(member) ? inItsType : inItsType.Concat(Written.Of("", compilation, WrittenIn)[member.Name]).Distinct())
            .Select(node => ModelOf(node.SyntaxTree, models, compilation)?.GetOperation(node))
            .Select(operation => operation switch
            {
                ISimpleAssignmentOperation { Target: IMemberReferenceOperation { Member: var target } } write when IsTheMember(target) => write.Value,
                ICoalesceAssignmentOperation { Target: IMemberReferenceOperation { Member: var target } } write when IsTheMember(target) => write.Value,
                IFieldInitializerOperation initializer when initializer.InitializedFields.Any(IsTheMember) => initializer.Value,
                IPropertyInitializerOperation initializer when initializer.InitializedProperties.Any(IsTheMember) => initializer.Value,
                _ => null,
            }).OfType<IOperation>();

        bool IsTheMember(ISymbol other) => Same(other.OriginalDefinition, member);
    }

    private static bool IsGivenByItsTypeAlone(ISymbol member) => member switch
    {
        IFieldSymbol field => field.IsReadOnly || field.DeclaredAccessibility == Accessibility.Private,
        IPropertySymbol { SetMethod: var setter } => setter is null || setter.DeclaredAccessibility == Accessibility.Private,
        _ => true,
    };

    private static SemanticModel? ModelOf(SyntaxTree tree, Dictionary<SyntaxTree, SemanticModel?> models, Compilation compilation) =>
        models.TryGetValue(tree, out var known) ? known : models[tree] = compilation.ModelOf(tree);

    /// <summary>Each assignment to a member that generic code makes, by the member's name, anywhere in the build.</summary>
    private static ILookup<string, SyntaxNode> WrittenIn(string all, Compilation compilation) =>
        NodesOf(compilation).OfType<AssignmentExpressionSyntax>().Select(write => (Name: NameOf(write.Left), Write: (SyntaxNode)write))
            .Where(write => write.Name is not null).ToLookup(write => write.Name!, write => write.Write);

    private static string? NameOf(ExpressionSyntax target) => target switch
    {
        MemberAccessExpressionSyntax { Name: var name } => name.Identifier.ValueText,
        SimpleNameSyntax name => name.Identifier.ValueText,
        _ => null,
    };

    /// <summary>Each use of a name in generic code, anywhere in the build, by the name: the call of a method, the making of a type, or the
    /// name itself.</summary>
    private static ILookup<string, SyntaxNode> CalledIn(string all, Compilation compilation) =>
        NodesOf(compilation).SelectMany<SyntaxNode, (string Name, SyntaxNode Use)>(node => node switch
        {
            ImplicitObjectCreationExpressionSyntax or ObjectCreationExpressionSyntax { Initializer: not null } or ConstructorInitializerSyntax => [(Unnamed, node)],
            SimpleNameSyntax name => [(name.Identifier.ValueText, UseOf(name))],
            _ => [],
        }).ToLookup(use => use.Name, use => use.Use);

    private static SyntaxNode UseOf(SimpleNameSyntax name)
    {
        SyntaxNode at = name;
        while (at.Parent is MemberAccessExpressionSyntax { Name: var last } && last == at || at.Parent is QualifiedNameSyntax { Right: var right } && right == at
               || at.Parent is MemberBindingExpressionSyntax or AliasQualifiedNameSyntax) at = at.Parent!;
        return at.Parent is InvocationExpressionSyntax { Expression: var called } && called == at || at.Parent is ObjectCreationExpressionSyntax { Type: var made } && made == at
            || at.Parent is PrimaryConstructorBaseTypeSyntax ? at.Parent! : at;
    }

    /// <summary>The nodes of the build's generic code: the types and the methods that declare a type parameter.</summary>
    private static IEnumerable<SyntaxNode> NodesOf(Compilation compilation) =>
        compilation.ReferencedCompilations().Prepend(compilation).SelectMany(each => each.SyntaxTrees).SelectMany(tree =>
        {
            // One more in any of them is another answer.
            SourceReads.Note(tree);
            return tree.GetRoot().DescendantNodes(node => !IsGeneric(node)).Where(IsGeneric).SelectMany(declaration => declaration.DescendantNodes());
        });

    private static bool IsGeneric(SyntaxNode node) => node is TypeDeclarationSyntax { TypeParameterList: not null } or MethodDeclarationSyntax { TypeParameterList: not null }
        or LocalFunctionStatementSyntax { TypeParameterList: not null };
}
